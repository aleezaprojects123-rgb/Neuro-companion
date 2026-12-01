// FlowerDefinition.cs
// NeuroCompanion — Flower Activity, Step 1: local activity data
//
// The identity of a flower and everything Carl may say about it come from this
// data only. No AI service decides which flower this is or what counts as correct.

using System;

namespace NeuroCompanion.Activities.Flower
{
    /// <summary>
    /// Data for one flower in the identification activity.
    /// </summary>
    [Serializable]
    public class FlowerDefinition
    {
        /// <summary>Stable identifier, used by later steps to refer to this flower.</summary>
        public string id;

        /// <summary>Name shown to the patient.</summary>
        public string displayName;

        /// <summary>Flower names accepted as correct. Include plural forms.</summary>
        public string[] acceptedAnswers;

        /// <summary>Question asked when the patient reaches the flower.</summary>
        public string questionLine;

        /// <summary>Said before the hint when the hint follows a guess.</summary>
        public string guessAcknowledgementLine;

        /// <summary>Clue. Must never contain the flower's name.</summary>
        public string hintLine;

        /// <summary>Said when the patient answers correctly.</summary>
        public string correctLine;

        /// <summary>Gently tells the patient the flower's name.</summary>
        public string revealLine;

        /// <summary>Said when an answer could not be understood as one flower.</summary>
        public string clarifyLine;

        /// <summary>
        /// Other flowers that could reasonably be mistaken for this one. Naming one
        /// is treated as unclear, never as an incorrect attempt.
        /// </summary>
        public string[] lookalikeNames;

        /// <summary>Returns a new copy of the pink rose beside the garden pathway.</summary>
        public static FlowerDefinition CreatePinkRose()
        {
            return new FlowerDefinition
            {
                id = "pink_rose",
                displayName = "Pink Rose",
                acceptedAnswers = new[]
                {
                    "rose", "roses",
                    "pink rose", "pink roses",
                    "blush rose", "blush roses",
                    "blush pink rose", "blush pink roses"
                },
                // The garden artwork is a simple layered pink bloom.
                lookalikeNames = new[]
                {
                    "camellia", "camellias", "peony", "peonies", "carnation", "carnations"
                },
                questionLine = "Can you tell me what this flower is?",
                guessAcknowledgementLine = "That's a lovely guess.",
                hintLine = "Let's look at it together. It has soft pink petals, layered one inside another. People often give these flowers to someone they love. Can you remember its name?",
                correctLine = "Yes, that's right! It's a pink rose. Well done! Look at those lovely soft petals.",
                revealLine = "That's alright! This flower is called a pink rose. It has soft pink petals, layered one inside another. We can enjoy looking at it together.",
                clarifyLine = "Take all the time you need. Which flower do you think this is?"
            };
        }

        /// <summary>Returns a new copy of the daisy definition.</summary>
        public static FlowerDefinition CreateDaisy()
        {
            return new FlowerDefinition
            {
                id = "daisy",
                displayName = "Daisy",
                acceptedAnswers = new[]
                {
                    "daisy", "daisies",
                    "white daisy", "white daisies",
                    "common daisy", "common daisies",
                    "shasta daisy", "shasta daisies"
                },
                questionLine = "Can you tell me what this flower is?",
                guessAcknowledgementLine = "That's a lovely guess.",
                hintLine = "Let's look at it together. It has white petals and a yellow center. Can you remember its name?",
                correctLine = "Yes, that's right! It's a daisy. Well done! Look at those lovely petals.",
                revealLine = "That's alright! This flower is called a daisy. Daisies have lovely white petals and a yellow center. We can enjoy looking at it together.",
                clarifyLine = "Take all the time you need. Which flower do you think this is?"
            };
        }
    }
}
