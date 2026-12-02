// AnswerEvaluator.cs
// NeuroCompanion — Flower Activity, Step 1: deterministic local answer evaluation
//
// Conservative by design: an utterance is only judged Correct or Incorrect when it
// is plainly a single flower guess. Anything else is Unclear and never counts
// against the patient.

using System;
using System.Collections.Generic;
using System.Text;

namespace NeuroCompanion.Activities.Flower
{
    public enum AnswerOutcome
    {
        /// <summary>Silence or empty text.</summary>
        NoInput,
        /// <summary>A single, plain guess naming this flower.</summary>
        Correct,
        /// <summary>A single, plain guess naming a different known flower.</summary>
        Incorrect,
        /// <summary>Negated, ambiguous, off-topic or unrecognised speech.</summary>
        Unclear
    }

    public static class AnswerEvaluator
    {
        // Flower names recognised as a definite guess. A name missing from this list
        // is treated as Unclear, which is the safe direction.
        private static readonly string[] KnownFlowerNames =
        {
            "rose", "roses", "tulip", "tulips", "lily", "lilies", "sunflower", "sunflowers",
            "lavender", "marigold", "marigolds", "orchid", "orchids", "daffodil", "daffodils",
            "poppy", "poppies", "carnation", "carnations", "violet", "violets", "iris", "irises",
            "pansy", "pansies", "peony", "peonies", "dahlia", "dahlias", "jasmine", "hibiscus",
            "petunia", "petunias", "geranium", "geraniums", "chrysanthemum", "chrysanthemums",
            "buttercup", "buttercups", "bluebell", "bluebells", "zinnia", "zinnias",
            "camellia", "camellias", "lotus", "magnolia", "magnolias", "hydrangea", "hydrangeas",
            "snowdrop", "snowdrops", "primrose", "primroses", "dandelion", "dandelions",
            "daisy", "daisies", "cherry blossom", "cherry blossoms", "sun flower", "sun flowers",
            "lavenders", "lilac", "lilacs", "hyacinth", "hyacinths", "heather", "lupin", "lupins",
            "lupine", "lupines", "salvia", "salvias", "wisteria", "aster", "asters", "chamomile",
            "cosmos", "calendula", "calendulas",
            // Birds
            "parrot", "parrots", "budgie", "budgies", "budgerigar", "budgerigars", "parakeet", "parakeets",
            "macaw", "macaws", "cockatoo", "cockatoos", "cockatiel", "cockatiels", "lovebird", "lovebirds",
            "toucan", "toucans", "peacock", "peacocks", "peahen", "peahens", "peafowl", "pea cock",
            "turkey", "turkeys", "pheasant", "pheasants", "goose", "geese", "duck", "ducks", "swan", "swans",
            "sparrow", "sparrows", "robin", "robins", "pigeon", "pigeons", "dove", "doves", "crow", "crows",
            "eagle", "eagles", "owl", "owls", "hen", "hens", "chicken", "chickens", "flamingo", "flamingos"
        };

        // Words that may surround a flower name in a plain guess. Any other word
        // (for example "not", "or", "and", "grew", "love") makes the answer Unclear.
        private static readonly HashSet<string> FillerWords = new HashSet<string>
        {
            "i", "think", "believe", "guess", "would", "say", "it", "its", "is", "that", "thats",
            "this", "theyre", "a", "an", "the", "some", "flower", "flowers", "bird", "birds", "one", "maybe",
            "perhaps", "probably", "possibly", "could", "be", "might", "yes", "yeah", "oh", "ah",
            "um", "umm", "uh", "er", "erm", "hmm", "well", "so", "of", "course", "my", "friend",
            "carl", "lovely", "beautiful", "pretty", "nice", "little", "white", "yellow", "pink",
            "red", "purple", "orange", "blue", "golden", "bright", "im", "sure", "definitely",
            "certainly", "called"
        };

        // Multi-word phrases that are filler only as a whole. "like" and "are" are
        // not filler on their own ("I like roses" is conversation, not a guess).
        private static readonly string[] FillerPhrases =
        {
            "looks like", "look like", "they are", "these are", "those are"
        };

        private static readonly HashSet<string> NegationWords = new HashSet<string>
        {
            "no", "not", "never", "nor", "neither", "dont", "doesnt", "didnt", "isnt", "arent",
            "wasnt", "aint", "cant", "cannot", "wont", "wouldnt", "couldnt", "shouldnt", "dunno"
        };

        /// <summary>
        /// Lower-cases, removes apostrophes, turns other punctuation into spaces and
        /// collapses whitespace.
        /// </summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var builder = new StringBuilder(text.Length);
            bool pendingSpace = false;

            foreach (char raw in text)
            {
                if (raw == '\'' || raw == '’' || raw == '‘') continue;

                if (char.IsLetterOrDigit(raw))
                {
                    if (pendingSpace && builder.Length > 0) builder.Append(' ');
                    pendingSpace = false;
                    builder.Append(char.ToLowerInvariant(raw));
                }
                else
                {
                    pendingSpace = true;
                }
            }

            return builder.ToString();
        }

        /// <summary>True when any word of the normalized text expresses negation.</summary>
        public static bool ContainsNegation(string normalizedText)
        {
            if (string.IsNullOrEmpty(normalizedText)) return false;

            foreach (string word in normalizedText.Split(' '))
            {
                if (NegationWords.Contains(word)) return true;
            }
            return false;
        }

        private static readonly HashSet<string> SoundWords = new HashSet<string>
        {
            "uh", "um", "umm", "uhm", "er", "erm", "hmm", "hm", "mm", "mmm", "ah", "oh", "eh", "huh", "ha", "aha"
        };

        /// <summary>True when the text has at least one word that is not just a sound like "uh" or "hmm".</summary>
        public static bool HasRealWords(string transcript)
        {
            string text = Normalize(transcript);
            if (text.Length == 0) return false;
            foreach (string word in text.Split(' '))
                if (!SoundWords.Contains(word)) return true;
            return false;
        }

        /// <summary>True when the text names any flower: this one, a look-alike, or another known flower.</summary>
        public static bool MentionsFlower(string transcript, FlowerDefinition flower)
        {
            string padded = " " + Normalize(transcript) + " ";
            if (padded.Trim().Length == 0) return false;

            var names = new List<string>(KnownFlowerNames);
            if (flower != null)
            {
                names.AddRange(flower.acceptedAnswers ?? new string[0]);
                names.AddRange(flower.lookalikeNames ?? new string[0]);
            }

            foreach (string name in names)
            {
                string normalized = Normalize(name);
                if (normalized.Length > 0 && padded.Contains(" " + normalized + " ")) return true;
            }
            return false;
        }

        public static AnswerOutcome Evaluate(string transcript, FlowerDefinition flower)
        {
            if (flower == null) throw new ArgumentNullException(nameof(flower));

            string text = Normalize(transcript);
            if (text.Length == 0) return AnswerOutcome.NoInput;
            if (ContainsNegation(text)) return AnswerOutcome.Unclear;

            var accepted = new HashSet<string>();
            foreach (string answer in flower.acceptedAnswers ?? new string[0])
            {
                string normalized = Normalize(answer);
                if (normalized.Length > 0) accepted.Add(normalized);
            }

            var lookalikes = new HashSet<string>();
            foreach (string name in flower.lookalikeNames ?? new string[0])
            {
                lookalikes.Add(Normalize(name));
            }

            // Longest names first, so "white daisy" and "cherry blossom" match whole.
            var names = new List<string>(accepted);
            foreach (string name in KnownFlowerNames)
            {
                if (!accepted.Contains(name)) names.Add(name);
            }
            names.Sort((a, b) => b.Length.CompareTo(a.Length));

            string remaining = " " + text + " ";
            bool namedAccepted = false;
            var otherNames = new HashSet<string>();

            foreach (string name in names)
            {
                if (!RemovePhrase(ref remaining, name)) continue;

                if (accepted.Contains(name)) namedAccepted = true;
                else otherNames.Add(name);
            }

            if (!namedAccepted && otherNames.Count == 0) return AnswerOutcome.Unclear;
            if (namedAccepted && otherNames.Count > 0) return AnswerOutcome.Unclear;
            if (otherNames.Count > 1) return AnswerOutcome.Unclear;
            if (otherNames.Overlaps(lookalikes)) return AnswerOutcome.Unclear;

            foreach (string phrase in FillerPhrases)
            {
                RemovePhrase(ref remaining, phrase);
            }

            foreach (string word in remaining.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!FillerWords.Contains(word)) return AnswerOutcome.Unclear;
            }

            return namedAccepted ? AnswerOutcome.Correct : AnswerOutcome.Incorrect;
        }

        // Removes every whole-word occurrence of phrase from a space-padded string.
        private static bool RemovePhrase(ref string padded, string phrase)
        {
            string target = " " + phrase + " ";
            bool found = false;
            int index;

            while ((index = padded.IndexOf(target, StringComparison.Ordinal)) >= 0)
            {
                padded = padded.Substring(0, index) + " " + padded.Substring(index + target.Length);
                found = true;
            }
            return found;
        }
    }
}
