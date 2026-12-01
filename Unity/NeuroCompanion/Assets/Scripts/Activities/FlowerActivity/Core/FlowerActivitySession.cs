// FlowerActivitySession.cs
// NeuroCompanion — Flower Activity: conversation and phase rules
//
// Decides what happens when the patient speaks and as Carl walks. It reaches Carl,
// the camera and the voice only through IFlowerActivityHost, so it can be tested
// without a scene. It never uses an AI service to judge anything.

using System.Collections.Generic;

namespace NeuroCompanion.Activities.Flower
{
    /// <summary>Fixed lines that do not depend on which flower is shown.</summary>
    public static class ActivityLines
    {
        public const string Start = "That sounds lovely. Let's go and look at a flower together.";
        public const string AlmostThere = "Just a moment, we're nearly there.";
        public const string Pause = "Of course. We'll wait. Just say continue when you're ready.";
        public const string ResumeWalking = "Lovely. Let's carry on.";
        public const string ResumeAsking = "Lovely. Let's carry on. Can you tell me what this flower is?";
        public const string Skip = "Of course. We can leave this one for another time. Let's head back.";
        public const string Stop = "Of course. Thank you for spending this time with me. Let's head back.";
        public const string Finished = "Thank you for looking at the flower with me. Let's walk back together.";

        public static IEnumerable<string> All(FlowerDefinition flower)
        {
            yield return Start;
            yield return AlmostThere;
            yield return Pause;
            yield return ResumeWalking;
            yield return ResumeAsking;
            yield return Skip;
            yield return Stop;
            yield return Finished;
            yield return flower.questionLine;
            yield return flower.hintLine;
            yield return flower.guessAcknowledgementLine + " " + flower.hintLine;
            yield return flower.correctLine;
            yield return flower.revealLine;
            yield return flower.clarifyLine;
        }
    }

    /// <summary>What the activity needs from the running game.</summary>
    public interface IFlowerActivityHost
    {
        /// <summary>True only after Carl's welcome, in Patient Mode, with Carl available.</summary>
        bool IsPatientReady { get; }

        /// <summary>True if an activity walk could begin now.</summary>
        bool CanBegin { get; }

        bool IsSpeaking { get; }
        bool IsWalking { get; }
        bool HasArrived { get; }
        bool IsCameraReturning { get; }

        void Say(string line);
        bool StartWalk();
        void SetWalkPaused(bool paused);
        void ReturnHome();
        void CameraFollowCarl();
        void CameraFrameFlower();
        void CameraRestore();

        /// <summary>Exit or failure: release everything at once without moving Carl.</summary>
        void CancelImmediately();
    }

    public enum ActivityPhase
    {
        Inactive,
        Announcing,
        Walking,
        Asking,
        Feedback,
        Returning
    }

    public class FlowerActivitySession
    {
        private readonly IFlowerActivityHost _host;
        private readonly FlowerDefinition _flower;
        private ActivityStateMachine _question;

        public ActivityPhase Phase { get; private set; } = ActivityPhase.Inactive;
        public bool IsPaused { get; private set; }

        /// <summary>Clear incorrect attempts for the current question.</summary>
        public int IncorrectAttempts => _question?.IncorrectAttempts ?? 0;

        /// <summary>True while the activity, not free conversation, handles speech.</summary>
        public bool OwnsConversation =>
            Phase != ActivityPhase.Inactive && Phase != ActivityPhase.Returning;

        public FlowerActivitySession(IFlowerActivityHost host, FlowerDefinition flower)
        {
            _host = host;
            _flower = flower;
        }

        /// <summary>
        /// Handles a transcription. Returns true if the activity used it, or false to
        /// let Carl's normal conversation reply.
        /// </summary>
        public bool HandleTranscript(string transcript)
        {
            if (Phase != ActivityPhase.Inactive && !_host.IsPatientReady) Abort();

            if (Phase == ActivityPhase.Inactive)
            {
                if (!IntentMatcher.IsActivityRequest(transcript)) return false;
                if (!_host.IsPatientReady || !_host.CanBegin) return false;

                Begin();
                return true;
            }

            // Walking home: normal conversation is already restored.
            if (Phase == ActivityPhase.Returning) return false;

            // Silence is never answered or counted.
            if (AnswerEvaluator.Normalize(transcript).Length == 0) return true;

            ActivityCommand command = CommandMatcher.Match(transcript);

            if (command == ActivityCommand.Stop)
            {
                Leave(ActivityLines.Stop);
                return true;
            }

            if (IsPaused)
            {
                // While paused only resume and stop are processed.
                if (command == ActivityCommand.Resume) Resume();
                return true;
            }

            if (command == ActivityCommand.Pause)
            {
                IsPaused = true;
                _host.SetWalkPaused(true);
                _host.Say(ActivityLines.Pause);
                return true;
            }

            if (Phase == ActivityPhase.Feedback) return true;

            if (command == ActivityCommand.Skip)
            {
                Leave(ActivityLines.Skip);
                return true;
            }

            if (Phase != ActivityPhase.Asking)
            {
                _host.Say(ActivityLines.AlmostThere);
                return true;
            }

            switch (command)
            {
                case ActivityCommand.Hint:
                    Respond(_question.RequestHint());
                    break;
                case ActivityCommand.Answer:
                    Respond(_question.RequestAnswer());
                    break;
                case ActivityCommand.Repeat:
                case ActivityCommand.Resume:
                    Respond(_question.RepeatQuestion());
                    break;
                default:
                    Respond(_question.SubmitAnswer(transcript));
                    break;
            }
            return true;
        }

        /// <summary>Advances the activity. Nothing here waits on or times the patient.</summary>
        public void Update()
        {
            if (Phase == ActivityPhase.Inactive) return;

            if (!_host.IsPatientReady)
            {
                Abort();
                return;
            }

            if (IsPaused) return;

            switch (Phase)
            {
                case ActivityPhase.Announcing:
                    if (_host.IsSpeaking) return;
                    if (!_host.StartWalk())
                    {
                        Abort();
                        return;
                    }
                    Phase = ActivityPhase.Walking;
                    _host.CameraFollowCarl();
                    break;

                case ActivityPhase.Walking:
                    if (!_host.IsWalking)
                    {
                        Abort();
                    }
                    else if (_host.HasArrived)
                    {
                        _host.CameraFrameFlower();
                        if (_host.IsSpeaking) return;

                        _question = new ActivityStateMachine(_flower);
                        Phase = ActivityPhase.Asking;
                        _host.Say(_flower.questionLine);
                    }
                    break;

                case ActivityPhase.Asking:
                    if (!_host.IsWalking) Abort();
                    break;

                case ActivityPhase.Feedback:
                    if (!_host.IsWalking) Abort();
                    else if (!_host.IsSpeaking) Leave(ActivityLines.Finished);
                    break;

                case ActivityPhase.Returning:
                    if (!_host.IsWalking && !_host.IsCameraReturning) Reset();
                    break;
            }
        }

        /// <summary>Ends at once, for exit from Patient Mode or a lost walk.</summary>
        public void Abort()
        {
            if (Phase == ActivityPhase.Inactive) return;

            Reset();
            _host.CancelImmediately();
        }

        private void Begin()
        {
            Reset();
            Phase = ActivityPhase.Announcing;
            _host.Say(ActivityLines.Start);
        }

        private void Resume()
        {
            IsPaused = false;
            _host.SetWalkPaused(false);
            _host.Say(Phase == ActivityPhase.Asking ? ActivityLines.ResumeAsking : ActivityLines.ResumeWalking);
        }

        private void Respond(ActivityResponse response)
        {
            if (response.Type == ResponseType.None) return;

            if (_question.IsFinished) Phase = ActivityPhase.Feedback;
            _host.Say(response.Line);
        }

        private void Leave(string line)
        {
            IsPaused = false;
            Phase = ActivityPhase.Returning;
            _host.Say(line);
            _host.ReturnHome(); // also releases a paused walk
            _host.CameraRestore();
        }

        private void Reset()
        {
            Phase = ActivityPhase.Inactive;
            IsPaused = false;
            _question = null;
        }
    }
}
