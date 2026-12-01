// IntentMatcher.cs
// NeuroCompanion — Flower Activity, Step 1: local activity-request matching
//
// Matches the whole utterance against a small set of request shapes, so that a
// passing mention of a game or of flowers in conversation does not start anything.

using System.Text.RegularExpressions;

namespace NeuroCompanion.Activities.Flower
{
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
                // "start an activity", "play a flower game"
                @"(?:start|begin|do|try|play) " + Article + @"(?:flower )?(?:activity|activities|game|games)" +
                @"|" +
                // "look at the flowers"
                @"(?:look at|see|explore|visit) (?:(?:the|some) )?flowers" +
            @")";

        // Optional words after the request.
        private const string Closing =
            @"(?: (?:with me|with you|together|please|now|today|carl|karl|in the garden))*";

        private static readonly Regex ActivityRequest = new Regex(
            "^" + Opening + @"(?:(?:" + AskingForUs + "|" + AskingOther + @") )?(?:please )?" +
            Request + Closing + "$",
            RegexOptions.CultureInvariant);

        // "I want to do something", "let's do something together". A way of asking is
        // required, and nothing may follow except the closing words.
        private static readonly Regex DoSomethingRequest = new Regex(
            "^" + Opening + @"(?:" + AskingForUs + @") (?:please )?do something(?: fun)?" + Closing + "$",
            RegexOptions.CultureInvariant);

        /// <summary>True only when the utterance is a request to start the activity.</summary>
        public static bool IsActivityRequest(string transcript)
        {
            string text = AnswerEvaluator.Normalize(transcript);
            if (text.Length == 0) return false;
            if (AnswerEvaluator.ContainsNegation(text)) return false;

            return ActivityRequest.IsMatch(text) || DoSomethingRequest.IsMatch(text);
        }
    }
}
