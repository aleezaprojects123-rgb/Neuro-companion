// ActivityStateMachine.cs
// NeuroCompanion — Flower Activity, Step 1: one flower question
//
// Tracks attempts for a single flower and decides what should happen next.
// It has no timer. Only a clear incorrect guess increases the attempt count.

using System;

namespace NeuroCompanion.Activities.Flower
{
    public enum QuestionState
    {
        AwaitingAnswer,
        AnsweredCorrectly,
        Revealed
    }

    public enum ResponseType
    {
        /// <summary>Say nothing and keep waiting.</summary>
        None,
        Question,
        Correct,
        Hint,
        Reveal,
        Clarify
    }

    public readonly struct ActivityResponse
    {
        public ResponseType Type { get; }

        /// <summary>Text to say. Empty when Type is None.</summary>
        public string Line { get; }

        public ActivityResponse(ResponseType type, string line)
        {
            Type = type;
            Line = line ?? string.Empty;
        }
    }

    public class ActivityStateMachine
    {
        /// <summary>The flower is revealed on this incorrect attempt.</summary>
        public const int MaxIncorrectAttempts = 2;

        private readonly FlowerDefinition _flower;

        public QuestionState State { get; private set; } = QuestionState.AwaitingAnswer;

        public int IncorrectAttempts { get; private set; }

        public bool IsFinished => State != QuestionState.AwaitingAnswer;

        public ActivityStateMachine(FlowerDefinition flower)
        {
            _flower = flower ?? throw new ArgumentNullException(nameof(flower));
        }

        /// <summary>Handles what the patient said.</summary>
        public ActivityResponse SubmitAnswer(string transcript)
        {
            if (IsFinished) return Nothing();

            switch (AnswerEvaluator.Evaluate(transcript, _flower))
            {
                case AnswerOutcome.Correct:
                    State = QuestionState.AnsweredCorrectly;
                    return new ActivityResponse(ResponseType.Correct, _flower.correctLine);

                case AnswerOutcome.Incorrect:
                    IncorrectAttempts++;
                    if (IncorrectAttempts >= MaxIncorrectAttempts) return Reveal();
                    return new ActivityResponse(
                        ResponseType.Hint,
                        _flower.guessAcknowledgementLine + " " + _flower.hintLine);

                case AnswerOutcome.Unclear:
                    return new ActivityResponse(ResponseType.Clarify, _flower.clarifyLine);

                default:
                    // Silence: never prompt or count.
                    return Nothing();
            }
        }

        /// <summary>A speech-recognition or API failure. Never counts and says nothing.</summary>
        public ActivityResponse ReportRecognitionError()
        {
            return Nothing();
        }

        public ActivityResponse RequestHint()
        {
            return IsFinished ? Nothing() : new ActivityResponse(ResponseType.Hint, _flower.hintLine);
        }

        public ActivityResponse RequestAnswer()
        {
            return IsFinished ? Nothing() : Reveal();
        }

        public ActivityResponse RepeatQuestion()
        {
            return IsFinished ? Nothing() : new ActivityResponse(ResponseType.Question, _flower.questionLine);
        }

        private ActivityResponse Reveal()
        {
            State = QuestionState.Revealed;
            return new ActivityResponse(ResponseType.Reveal, _flower.revealLine);
        }

        private static ActivityResponse Nothing()
        {
            return new ActivityResponse(ResponseType.None, string.Empty);
        }
    }
}
