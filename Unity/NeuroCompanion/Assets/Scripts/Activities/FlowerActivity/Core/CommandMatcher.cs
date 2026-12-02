// CommandMatcher.cs
// NeuroCompanion — Flower Activity: spoken commands
//
// A command must be the whole utterance (apart from politeness), so that
// "don't stop" or a story containing "wait" is not taken as a command.

using System.Text.RegularExpressions;

namespace NeuroCompanion.Activities.Flower
{
    public enum ActivityCommand
    {
        None,
        Hint,
        Repeat,
        Answer,
        Skip,
        Pause,
        Resume,
        Stop
    }

    public static class CommandMatcher
    {
        private const string Opening =
            @"(?:(?:hey|ok|okay|yes|no|well|oh|so|um|umm|uh|er|erm|carl|karl|please|sorry) )*?";

        private const string Closing =
            @"(?: (?:please|carl|karl|now|thank you|thanks|for me|again))*";

        private static readonly Regex Hint = Build(
            @"(?:(?:can|could|may) (?:i|you) (?:please )?(?:have|give me) )?(?:a |another )?(?:hint|clue)|" +
            @"(?:give me|i need|i want|id like) (?:a |another )?(?:hint|clue)|" +
            @"help|help me|(?:can|could) you help(?: me)?|i need help|" +
            @"i dont know|i do not know|dont know|not sure|im not sure|i am not sure|" +
            @"i cant remember|i cannot remember|i dont remember|i forget|i forgot");

        private static readonly Regex Repeat = Build(
            @"(?:(?:can|could|would) you (?:please )?)?(?:repeat|say) (?:the question|the question again|that|that again|it again)|" +
            @"repeat|ask me again|pardon|pardon me|sorry|what was the question|what did you say|say again");

        private static readonly Regex Answer = Build(
            @"(?:(?:can|could|would) you (?:please )?)?tell me(?: the answer| what it is| its name)?|" +
            @"give me the answer|what is the answer|whats the answer|the answer|" +
            @"what (?:flower|bird) is (?:it|this|that)|what is (?:it|this|that)(?: flower| bird)?|whats (?:it|this|that)(?: flower| bird)?(?: called)?|" +
            @"what is (?:it|this|that) called|i give up|you tell me");

        private static readonly Regex Skip = Build(
            @"(?:(?:lets|can we|i want to) )?skip(?: it| this| that| this one| that one| this flower| the flower| this bird| the bird| the question)?|" +
            @"next one|next flower");

        private static readonly Regex Pause = Build(
            @"(?:(?:lets|can we) )?pause(?: it| the activity)?|" +
            @"wait|wait a (?:moment|minute|second|bit)|just a (?:moment|minute|second)|one (?:moment|minute|second)|" +
            @"hold on|give me a (?:moment|minute|second)");

        private static readonly Regex Resume = Build(
            @"(?:(?:lets|you can|we can|please) )?(?:continue|resume|carry on|go on)|" +
            @"(?:im|i am) ready(?: to (?:continue|carry on))?|ready");

        private static readonly Regex Stop = Build(
            @"(?:(?:lets|can we|please|i want to|i would like to|id like to) )?(?:stop|finish|end)(?: it| now| the activity| the game| this)?|" +
            @"stop stop|thats enough|that is enough|enough|no more|" +
            @"(?:im|i am) (?:done|finished)|" +
            @"i (?:dont|do not) want to (?:play|do this|do this anymore|play anymore|continue|carry on)(?: anymore)?");

        public static ActivityCommand Match(string transcript)
        {
            string text = AnswerEvaluator.Normalize(transcript);
            if (text.Length == 0) return ActivityCommand.None;

            // Stop first: the patient's wish to stop always wins.
            if (Stop.IsMatch(text)) return ActivityCommand.Stop;
            if (Pause.IsMatch(text)) return ActivityCommand.Pause;
            if (Resume.IsMatch(text)) return ActivityCommand.Resume;
            if (Skip.IsMatch(text)) return ActivityCommand.Skip;
            if (Repeat.IsMatch(text)) return ActivityCommand.Repeat;
            if (Hint.IsMatch(text)) return ActivityCommand.Hint;
            if (Answer.IsMatch(text)) return ActivityCommand.Answer;
            return ActivityCommand.None;
        }

        private static Regex Build(string body)
        {
            return new Regex("^" + Opening + "(?:" + body + ")" + Closing + "$", RegexOptions.CultureInvariant);
        }
    }
}
