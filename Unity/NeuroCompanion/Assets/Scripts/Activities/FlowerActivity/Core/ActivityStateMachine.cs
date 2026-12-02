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
        EitherOr,
        FirstSound,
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
        /// <summary>
        /// On this incorrect attempt Carl says the name together with the patient. Before
        /// that, each wrong answer gives the next help: the clue, an either/or question,
        /// then the first sound of the name.
        /// </summary>
        public const int MaxIncorrectAttempts = 4;

        // 0 = no help yet, 1 = clue, 2 = either/or, 3 = first sound.
        private int _helpLevel;

        public int HelpLevel => _helpLevel;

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
                    ActivityResponse help = NextHelp();
                    return new ActivityResponse(help.Type, _flower.guessAcknowledgementLine + " " + help.Line);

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

        /// <summary>The clue the first time, then the first sound of the name.</summary>
        public ActivityResponse RequestHint()
        {
            return IsFinished ? Nothing() : NextHelp();
        }

        private ActivityResponse NextHelp()
        {
            if (_helpLevel == 0)
            {
                _helpLevel = 1;
                return new ActivityResponse(ResponseType.Hint, _flower.hintLine);
            }
            if (_helpLevel == 1 && !string.IsNullOrEmpty(_flower.eitherOrLine))
            {
                _helpLevel = 2;
                return new ActivityResponse(ResponseType.EitherOr, _flower.eitherOrLine);
            }
            if (!string.IsNullOrEmpty(_flower.firstSoundLine))
            {
                _helpLevel = 3;
                return new ActivityResponse(ResponseType.FirstSound, _flower.firstSoundLine);
            }
            return new ActivityResponse(ResponseType.Hint, _flower.hintLine);
        }

        /// <summary>Jumps straight to the either/or question (assistance strategy AS02).</summary>
        public ActivityResponse RequestEitherOr()
        {
            if (IsFinished) return Nothing();
            if (string.IsNullOrEmpty(_flower.eitherOrLine)) return NextHelp();
            _helpLevel = Math.Max(_helpLevel, 2);
            return new ActivityResponse(ResponseType.EitherOr, _flower.eitherOrLine);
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
