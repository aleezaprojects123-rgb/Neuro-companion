// FlowerActivitySession.cs
// NeuroCompanion — Flower Activity: conversation and phase rules
//
// Decides what happens when the patient speaks and as Carl walks, for the flower
// tour and the bird tour. It reaches Carl,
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
        public const string Finished = "That was our last flower. Thank you for looking at the flowers with me. Let's walk back together.";
        public const string NextFlower = "Lovely. Let's go and look at another flower.";
        public const string SkipToNext = "Of course. Let's go and look at another flower instead.";

        // Asking which tour the patient would like.
        public const string Choose = "That sounds lovely. Would you like to look at some flowers, or some birds?";
        public const string ChooseAgain = "Would you like to see the flowers, or the birds?";
        public const string ChoiceDeclined = "Of course. We can do it another time.";

        // Slow, calm repeat after a long silence (assistance strategies AS01 and AS06).
        public const string SlowRepeatFlower = "There's no hurry... Take your time... Can you tell me... what this flower is?";
        public const string SlowRepeatBird = "There's no hurry... Take your time... Can you tell me... what this bird is?";

        // Said when the assistance runtime approves an optional break (AS08).
        public const string OfferRest = "Would you like a little rest? Just say pause, or carry on whenever you're ready.";

        public static IEnumerable<string> All(FlowerDefinition flower)
        {
            return All(new[] { flower });
        }

        /// <summary>Every line the activity can say, across all tours.</summary>
        public static IEnumerable<string> All(IEnumerable<FlowerDefinition> flowers, IEnumerable<FlowerDefinition> birds)
        {
            foreach (string line in All(flowers)) yield return line;
            yield return Choose;
            yield return ChooseAgain;
            yield return ChoiceDeclined;
            yield return SlowRepeatBird;
            foreach (string line in TourLines.Birds.AllLines()) yield return line;
            foreach (FlowerDefinition bird in birds)
            {
                foreach (string line in FlowerLines(bird)) yield return line;
            }
        }

        /// <summary>Every line the activity can say on a tour of these flowers.</summary>
        public static IEnumerable<string> All(IEnumerable<FlowerDefinition> flowers)
        {
            yield return Start;
            yield return AlmostThere;
            yield return Pause;
            yield return ResumeWalking;
            yield return ResumeAsking;
            yield return Skip;
            yield return Stop;
            yield return Finished;
            yield return NextFlower;
            yield return SkipToNext;
            yield return OfferRest;
            yield return SlowRepeatFlower;
            foreach (FlowerDefinition flower in flowers)
            {
                foreach (string line in FlowerLines(flower)) yield return line;
            }
        }

        private static IEnumerable<string> FlowerLines(FlowerDefinition flower)
        {
            yield return flower.questionLine;
            yield return flower.hintLine;
            yield return flower.guessAcknowledgementLine + " " + flower.hintLine;
            if (!string.IsNullOrEmpty(flower.eitherOrLine))
            {
                yield return flower.eitherOrLine;
                yield return flower.guessAcknowledgementLine + " " + flower.eitherOrLine;
            }
            if (!string.IsNullOrEmpty(flower.firstSoundLine))
            {
                yield return flower.firstSoundLine;
                yield return flower.guessAcknowledgementLine + " " + flower.firstSoundLine;
            }
            yield return flower.correctLine;
            yield return flower.revealLine;
            yield return flower.clarifyLine;
        }
    }

    /// <summary>What led to an assistance evaluation.</summary>
    public enum AssistanceTrigger
    {
        HelpRequested,
        RepeatRequested,
        PauseRequested,
        Hesitation
    }

    /// <summary>Counts sent to the assistance runtime. Never includes what the patient said.</summary>
    public struct AssistanceReport
    {
        public AssistanceTrigger Trigger;
        public TourKind Tour;
        public string SubjectId;
        public int Step;
        public int TotalSteps;
        public int StepErrors;
        public int ConsecutiveErrors;
        public int SessionErrors;
        public int QuestionId;
    }

    public enum TourKind
    {
        Flowers = 0,
        Birds = 1
    }

    /// <summary>The lines that change between the flower tour and the bird tour.</summary>
    public class TourLines
    {
        public string Start;
        public string ResumeAsking;
        public string Next;
        public string SkipToNext;
        public string SkipLast;
        public string Finished;

        public static readonly TourLines Flowers = new TourLines
        {
            Start = ActivityLines.Start,
            ResumeAsking = ActivityLines.ResumeAsking,
            Next = ActivityLines.NextFlower,
            SkipToNext = ActivityLines.SkipToNext,
            SkipLast = ActivityLines.Skip,
            Finished = ActivityLines.Finished
        };

        public static readonly TourLines Birds = new TourLines
        {
            Start = "Lovely. Let's go and see some of the birds in our garden.",
            ResumeAsking = "Lovely. Let's carry on. Can you tell me what this bird is?",
            Next = "Lovely. Let's go and see another bird.",
            SkipToNext = "Of course. Let's go and see another bird instead.",
            SkipLast = ActivityLines.Skip,
            Finished = "That was our last bird. Thank you for looking at the birds with me. Let's walk back together."
        };

        public IEnumerable<string> AllLines()
        {
            yield return Start;
            yield return ResumeAsking;
            yield return Next;
            yield return SkipToNext;
            yield return SkipLast;
            yield return Finished;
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

        /// <summary>True while the camera is still moving to the view of the current stop.</summary>
        bool IsCameraSettling { get; }

        void Say(string line);

        /// <summary>Chooses which tour the following walk and camera calls refer to.</summary>
        void SelectTour(TourKind tour);

        /// <summary>Walks to flower <paramref name="index"/>: from home for 0, otherwise from the previous flower.</summary>
        bool WalkToFlower(int index);
        void SetWalkPaused(bool paused);
        void ReturnHome();
        void CameraFollowCarl();
        void CameraFrameFlower(int index);
        void CameraRestore();

        /// <summary>
        /// Records how the patient did at one flower: outcome is "correct", "revealed"
        /// or "skipped". Never includes what the patient said.
        /// </summary>
        void RecordResult(FlowerDefinition flower, string outcome, int incorrectAttempts, bool hintRequested);

        /// <summary>Asks the assistance runtime about something the patient asked for.</summary>
        void ReportAssistance(AssistanceReport report);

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
        Returning,
        Choosing
    }

    public class FlowerActivitySession
    {
        private readonly IFlowerActivityHost _host;
        private readonly FlowerDefinition[][] _tours;
        private FlowerDefinition[] _flowers;
        private TourLines _lines = TourLines.Flowers;
        private int _index;
        private ActivityStateMachine _question;
        private bool _hintRequested;
        private int _unclearInARow;
        private int _sessionErrors;
        private int _consecutiveErrors;

        /// <summary>Changes every time Carl asks a new question, so late decisions can be ignored.</summary>
        public int QuestionId { get; private set; }

        /// <summary>True while a question is waiting for the patient's answer.</summary>
        public bool AwaitingAnswer => Phase == ActivityPhase.Asking && !IsPaused && _question != null && !_question.IsFinished;

        /// <summary>After this many unclear replies in a row, Carl offers the clue instead of asking again.</summary>
        public const int UnclearRepliesBeforeClue = 2;

        private FlowerDefinition Flower => _flowers[_index];

        /// <summary>Position in the tour of the flower being visited (0 for the first).</summary>
        public int FlowerIndex => _index;

        public ActivityPhase Phase { get; private set; } = ActivityPhase.Inactive;
        public bool IsPaused { get; private set; }

        /// <summary>Clear incorrect attempts for the current question.</summary>
        public int IncorrectAttempts => _question?.IncorrectAttempts ?? 0;

        /// <summary>True while the activity, not free conversation, handles speech.</summary>
        public bool OwnsConversation =>
            Phase != ActivityPhase.Inactive && Phase != ActivityPhase.Returning;

        public FlowerActivitySession(IFlowerActivityHost host, FlowerDefinition flower)
            : this(host, new[] { flower })
        {
        }

        /// <summary>A tour: Carl visits the flowers in this order.</summary>
        public FlowerActivitySession(IFlowerActivityHost host, IList<FlowerDefinition> flowers)
            : this(host, flowers, null)
        {
        }

        /// <summary>
        /// Flower and bird tours. When birds are given, a general request makes Carl ask
        /// which the patient would like; a request naming flowers or birds starts that tour.
        /// </summary>
        public FlowerActivitySession(IFlowerActivityHost host, IList<FlowerDefinition> flowers, IList<FlowerDefinition> birds)
        {
            _host = host;
            _tours = new FlowerDefinition[2][];
            _tours[0] = Copy(flowers);
            _tours[1] = birds != null && birds.Count > 0 ? Copy(birds) : null;
            _flowers = _tours[0];
        }

        /// <summary>The tour in progress, or the last one.</summary>
        public TourKind Tour { get; private set; } = TourKind.Flowers;

        private static FlowerDefinition[] Copy(IList<FlowerDefinition> list)
        {
            var copy = new FlowerDefinition[list.Count];
            list.CopyTo(copy, 0);
            return copy;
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
                ActivityRequest request = IntentMatcher.Classify(transcript);
                if (request == ActivityRequest.None) return false;
                if (!_host.IsPatientReady || !_host.CanBegin) return false;

                if (_tours[1] == null || request == ActivityRequest.Flowers) Begin(TourKind.Flowers);
                else if (request == ActivityRequest.Birds) Begin(TourKind.Birds);
                else
                {
                    Reset();
                    Phase = ActivityPhase.Choosing;
                    _host.Say(ActivityLines.Choose);
                }
                return true;
            }

            if (Phase == ActivityPhase.Choosing) return HandleChoice(transcript);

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
                _host.ReportAssistance(BuildReport(AssistanceTrigger.PauseRequested));
                IsPaused = true;
                _host.SetWalkPaused(true);
                _host.Say(ActivityLines.Pause);
                return true;
            }

            if (Phase == ActivityPhase.Feedback) return true;

            if (command == ActivityCommand.Skip)
            {
                if (Phase == ActivityPhase.Asking)
                    _host.RecordResult(Flower, "skipped", _question.IncorrectAttempts, _hintRequested);
                if (HasNextFlower) GoToNextFlower(_lines.SkipToNext);
                else Leave(_lines.SkipLast);
                return true;
            }

            // While Carl walks, only the commands above act. Anything else, including
            // noise picked up by the microphone, gets no reply.
            if (Phase != ActivityPhase.Asking) return true;

            switch (command)
            {
                case ActivityCommand.Hint:
                    _hintRequested = true;
                    _host.ReportAssistance(BuildReport(AssistanceTrigger.HelpRequested));
                    Respond(_question.RequestHint());
                    break;
                case ActivityCommand.Answer:
                    Respond(_question.RequestAnswer());
                    break;
                case ActivityCommand.Repeat:
                    _host.ReportAssistance(BuildReport(AssistanceTrigger.RepeatRequested));
                    Respond(_question.RepeatQuestion());
                    break;
                case ActivityCommand.Resume:
                    Respond(_question.RepeatQuestion());
                    break;
                default:
                    if (AnswerEvaluator.Evaluate(transcript, Flower) == AnswerOutcome.Unclear)
                    {
                        // Only sounds like "uh" or "hmm": stay quiet, as for noise.
                        if (!AnswerEvaluator.HasRealWords(transcript)) break;

                        // Real words Carl could not use (possibly a misheard name): ask again,
                        // and after a couple of tries offer the clue. Never counts as wrong.
                        _unclearInARow++;
                        if (_unclearInARow >= UnclearRepliesBeforeClue)
                        {
                            _unclearInARow = 0;
                            _hintRequested = true;
                            Respond(_question.RequestHint());
                        }
                        else
                        {
                            Respond(_question.SubmitAnswer(transcript));
                        }
                        break;
                    }
                    _unclearInARow = 0;
                    int before = _question.IncorrectAttempts;
                    Respond(_question.SubmitAnswer(transcript));
                    if (_question.IncorrectAttempts > before) { _sessionErrors++; _consecutiveErrors++; }
                    else if (_question.State == QuestionState.AnsweredCorrectly) _consecutiveErrors = 0;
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
                    if (!_host.WalkToFlower(0))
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
                        _host.CameraFrameFlower(_index);
                        // Ask once the view has settled and nothing else is speaking
                        // (for example the parrot greeting the patient).
                        if (_host.IsSpeaking || _host.IsCameraSettling) return;

                        _question = new ActivityStateMachine(Flower);
                        _hintRequested = false;
                        _unclearInARow = 0;
                        QuestionId++;
                        Phase = ActivityPhase.Asking;
                        _host.Say(Flower.questionLine);
                    }
                    break;

                case ActivityPhase.Asking:
                    if (!_host.IsWalking) Abort();
                    break;

                case ActivityPhase.Feedback:
                    if (!_host.IsWalking) Abort();
                    else if (_host.IsSpeaking) return;
                    else if (HasNextFlower) GoToNextFlower(_lines.Next);
                    else Leave(_lines.Finished);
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

        private bool HasNextFlower => _index + 1 < _flowers.Length;

        private void GoToNextFlower(string line)
        {
            _index++;
            _question = null;
            if (!_host.WalkToFlower(_index))
            {
                Abort();
                return;
            }
            Phase = ActivityPhase.Walking;
            _host.Say(line);
            _host.CameraFollowCarl();
        }

        /// <summary>Counts for the assistance runtime about the current question.</summary>
        public AssistanceReport BuildReport(AssistanceTrigger trigger)
        {
            return new AssistanceReport
            {
                Trigger = trigger,
                Tour = Tour,
                SubjectId = _flowers != null && _index < _flowers.Length ? Flower.id : "",
                Step = _index + 1,
                TotalSteps = _flowers?.Length ?? 1,
                StepErrors = _question?.IncorrectAttempts ?? 0,
                ConsecutiveErrors = _consecutiveErrors,
                SessionErrors = _sessionErrors,
                QuestionId = QuestionId
            };
        }

        /// <summary>
        /// Carries out a strategy the assistance runtime approved, using lines Carl already
        /// has. Ignored if the question has moved on. Returns what Carl did, or null.
        /// Assistance never counts as a wrong answer.
        /// </summary>
        public string ApplyAssistance(string strategyId, int questionId)
        {
            if (!AwaitingAnswer || questionId != QuestionId || string.IsNullOrEmpty(strategyId)) return null;

            if (strategyId.StartsWith("AS01") || strategyId.StartsWith("AS06"))
            {
                _host.Say(Tour == TourKind.Birds ? ActivityLines.SlowRepeatBird : ActivityLines.SlowRepeatFlower);
                return "repeated the question slowly and calmly";
            }
            if (strategyId.StartsWith("AS02"))
            {
                Respond(_question.RequestEitherOr());          // "Is it a tulip... or a rose?"
                return "asked an easier either/or question";
            }
            if (strategyId.StartsWith("AS03") || strategyId.StartsWith("AS04") ||
                strategyId.StartsWith("AS05") || strategyId.StartsWith("AS09"))
            {
                _hintRequested = true;
                Respond(_question.RequestHint());
                return "gave the clue";
            }
            if (strategyId.StartsWith("AS08"))
            {
                _host.Say(ActivityLines.OfferRest);            // an offer only; nothing is paused
                return "offered a rest";
            }
            return null;                                       // AS07 extra time, AS10 independent
        }

        private void Begin(TourKind tour)
        {
            Reset();
            _sessionErrors = 0;
            _consecutiveErrors = 0;
            Tour = tour;
            _flowers = _tours[(int)tour];
            _lines = tour == TourKind.Birds ? TourLines.Birds : TourLines.Flowers;
            _host.SelectTour(tour);
            Phase = ActivityPhase.Announcing;
            _host.Say(_lines.Start);
        }

        // The patient is answering "flowers or birds?".
        private bool HandleChoice(string transcript)
        {
            string text = AnswerEvaluator.Normalize(transcript);
            if (text.Length == 0) return true;

            if (CommandMatcher.Match(transcript) == ActivityCommand.Stop || IntentMatcher.IsDecline(transcript))
            {
                Reset();
                _host.Say(ActivityLines.ChoiceDeclined);
                return true;
            }

            switch (IntentMatcher.ClassifyChoice(transcript))
            {
                case ActivityRequest.Flowers:
                    Begin(TourKind.Flowers);
                    return true;
                case ActivityRequest.Birds:
                    Begin(TourKind.Birds);
                    return true;
                case ActivityRequest.Any:
                    _host.Say(ActivityLines.ChooseAgain);
                    return true;
            }

            // Something else entirely: the patient has moved on, so let Carl chat normally.
            // Short sounds are treated as noise and ignored.
            if (text.Split(' ').Length >= 3)
            {
                Reset();
                return false;
            }
            return true;
        }

        private void Resume()
        {
            IsPaused = false;
            _host.SetWalkPaused(false);
            _host.Say(Phase == ActivityPhase.Asking ? _lines.ResumeAsking : ActivityLines.ResumeWalking);
        }

        private void Respond(ActivityResponse response)
        {
            if (response.Type == ResponseType.None) return;

            if (_question.IsFinished)
            {
                Phase = ActivityPhase.Feedback;
                string outcome = _question.State == QuestionState.AnsweredCorrectly ? "correct" : "revealed";
                _host.RecordResult(Flower, outcome, _question.IncorrectAttempts, _hintRequested);
            }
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
            _index = 0;
        }
    }
}
