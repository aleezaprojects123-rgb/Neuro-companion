// IntentMatcher.cs
// NeuroCompanion — Flower Activity: local activity-request matching
//
// Matches the whole utterance against a small set of request shapes, so that a
// passing mention of a game, flowers or birds in conversation does not start anything.

using System.Text.RegularExpressions;

namespace NeuroCompanion.Activities.Flower
{
    public enum ActivityRequest
    {
        None,
        /// <summary>A general request; Carl asks whether flowers or birds.</summary>
        Any,
        Flowers,
        Birds
    }

    public static class IntentMatcher
    {
        // Optional greetings, hesitations and politeness before the request.
        // "karl" covers a common transcription of Carl's name.
        private const string Opening =
            @"(?:(?:hey|hi|hello|ok|okay|yes|well|oh|so|um|umm|uh|er|erm|good morning|good afternoon|" +
            @"good evening|carl|karl|please) )*";

        // Ways of asking.
        private const string AskingForUs =
            @"lets|let us|can we|could we|shall we|may we|i want to|i wanna|i would like to|id like to|we should";

        private const string AskingOther = @"can i|could i|may i|can you|could you";

        private const string Article = @"(?:(?:a|an|the|another|some) )?";

        private const string Request =
            @"(?:" +
                // "start an activity", "play a flower game", "do a bird activity"
                @"(?:start|begin|do|try|play) " + Article + @"(?:flower |bird )?(?:activity|activities|game|games)" +
                @"|" +
                // "look at the flowers", "see the birds"
                @"(?:look at|see|explore|visit|watch) (?:(?:the|some) )?(?:flowers|birds)" +
            @")";

        // Optional words after the request.
        private const string Closing =
            @"(?: (?:with me|with you|together|please|now|today|carl|karl|in the garden))*";

        private static readonly Regex RequestPattern = new Regex(
            "^" + Opening + @"(?:(?:" + AskingForUs + "|" + AskingOther + @") )?(?:please )?" +
            Request + Closing + "$",
            RegexOptions.CultureInvariant);

        // "I want to do something", "let's do something together". A way of asking is
        // required, and nothing may follow except the closing words.
        private static readonly Regex DoSomethingRequest = new Regex(
            "^" + Opening + @"(?:" + AskingForUs + @") (?:please )?do something(?: fun)?" + Closing + "$",
            RegexOptions.CultureInvariant);

        private static readonly Regex FlowerWords = new Regex(@"\b(?:flower|flowers|rose|roses|daisy|daisies|lavender|marigold|marigolds)\b",
            RegexOptions.CultureInvariant);

        private static readonly Regex BirdWords = new Regex(@"\b(?:bird|birds|parrot|parrots|peacock|peacocks|goose|geese)\b",
            RegexOptions.CultureInvariant);

        // Answers to "flowers or birds?" that leave the choice to Carl.
        private static readonly Regex EitherWords = new Regex(
            @"\b(?:either|any|anything|whichever|both|you choose|you pick|you decide|surprise me|i dont mind|i do not mind|doesnt matter|up to you)\b",
            RegexOptions.CultureInvariant);

        private static readonly Regex DeclineWords = new Regex(
            @"^(?:(?:no|nope|not now|not today|maybe later|later|no thank you|no thanks|neither)\b.*|.*\b(?:dont want|do not want|not in the mood)\b.*)$",
            RegexOptions.CultureInvariant);

        /// <summary>True only when the utterance is a request to start an activity.</summary>
        public static bool IsActivityRequest(string transcript)
        {
            return Classify(transcript) != ActivityRequest.None;
        }

        /// <summary>Whether this is an activity request, and for which tour.</summary>
        public static ActivityRequest Classify(string transcript)
        {
            string text = AnswerEvaluator.Normalize(transcript);
            if (text.Length == 0) return ActivityRequest.None;
            if (AnswerEvaluator.ContainsNegation(text)) return ActivityRequest.None;
            if (!RequestPattern.IsMatch(text) && !DoSomethingRequest.IsMatch(text)) return ActivityRequest.None;

            bool flowers = FlowerWords.IsMatch(text);
            bool birds = BirdWords.IsMatch(text);
            if (flowers && !birds) return ActivityRequest.Flowers;
            if (birds && !flowers) return ActivityRequest.Birds;
            return ActivityRequest.Any;
        }

        /// <summary>
        /// The answer to "flowers or birds?": Flowers, Birds, Any when the patient named both,
        /// or None when they named neither. Leaving the choice to Carl picks the flowers.
        /// </summary>
        public static ActivityRequest ClassifyChoice(string transcript)
        {
            string text = AnswerEvaluator.Normalize(transcript);
            if (text.Length == 0) return ActivityRequest.None;

            bool flowers = FlowerWords.IsMatch(text);
            bool birds = BirdWords.IsMatch(text);
            if (flowers && birds) return ActivityRequest.Any;
            // "not the birds": unclear which they want, so ask again.
            if ((flowers || birds) && AnswerEvaluator.ContainsNegation(text)) return ActivityRequest.Any;
            if (flowers) return ActivityRequest.Flowers;
            if (birds) return ActivityRequest.Birds;
            return EitherWords.IsMatch(text) ? ActivityRequest.Flowers : ActivityRequest.None;
        }

        /// <summary>True when the patient says they would rather not do an activity now.</summary>
        public static bool IsDecline(string transcript)
        {
            string text = AnswerEvaluator.Normalize(transcript);
            return text.Length > 0 && DeclineWords.IsMatch(text) && !FlowerWords.IsMatch(text) && !BirdWords.IsMatch(text);
        }
    }
}
