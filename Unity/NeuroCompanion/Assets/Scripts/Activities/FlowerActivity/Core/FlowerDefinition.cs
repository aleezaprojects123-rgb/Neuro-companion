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

        /// <summary>Easier question: the name and one other, e.g. "Is it a tulip... or a rose?".</summary>
        public string eitherOrLine;

        /// <summary>Stronger help: the first sound of the name, e.g. "It starts with Ro... Ro...".</summary>
        public string firstSoundLine;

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
                eitherOrLine = "Let me make it easier. Is it a tulip... or a rose?",
                firstSoundLine = "Here's a little help. It starts with Ro... Ro...",
                correctLine = "Yes, that's right! It's a pink rose. Well done! Look at those lovely soft petals.",
                revealLine = "That's alright. Let's say it together... Rose! Lovely. A pink rose, with soft petals layered one inside another.",
                clarifyLine = "Take all the time you need. Which flower do you think this is?"
            };
        }

        /// <summary>Returns a new copy of the lavender under the right-hand cherry tree.</summary>
        public static FlowerDefinition CreateLavender()
        {
            return new FlowerDefinition
            {
                id = "lavender",
                displayName = "Lavender",
                acceptedAnswers = new[]
                {
                    "lavender", "lavenders", "purple lavender",
                    "english lavender", "french lavender"
                },
                lookalikeNames = new[]
                {
                    "lilac", "lilacs", "hyacinth", "hyacinths", "heather", "lupin", "lupins",
                    "lupine", "lupines", "salvia", "salvias", "wisteria"
                },
                questionLine = "Can you tell me what this flower is?",
                guessAcknowledgementLine = "That's a lovely guess.",
                hintLine = "Let's look at it together. It has tall stems covered in tiny purple flowers, and it has a soft, calming scent. People often keep it in little bags to help them sleep. Can you remember its name?",
                eitherOrLine = "Let me make it easier. Is it lavender... or a sunflower?",
                firstSoundLine = "Here's a little help. It starts with La... La...",
                correctLine = "Yes, that's right! It's lavender. Well done! Look at all those tiny purple flowers.",
                revealLine = "That's alright. Let's say it together... Lavender! Lovely. Tiny purple flowers with a soft, calming scent.",
                clarifyLine = "Take all the time you need. Which flower do you think this is?"
            };
        }

        /// <summary>Returns a new copy of the marigold under the far cherry tree.</summary>
        public static FlowerDefinition CreateMarigold()
        {
            return new FlowerDefinition
            {
                id = "marigold",
                displayName = "Marigold",
                acceptedAnswers = new[]
                {
                    "marigold", "marigolds", "golden marigold", "golden marigolds",
                    "orange marigold", "orange marigolds", "yellow marigold", "yellow marigolds",
                    "french marigold", "french marigolds", "african marigold", "african marigolds",
                    "pot marigold", "pot marigolds"
                },
                lookalikeNames = new[]
                {
                    "calendula", "calendulas", "chrysanthemum", "chrysanthemums",
                    "dahlia", "dahlias", "zinnia", "zinnias", "carnation", "carnations"
                },
                questionLine = "Can you tell me what this flower is?",
                guessAcknowledgementLine = "That's a lovely guess.",
                hintLine = "Let's look at it together. It has bright orange and golden yellow petals, ruffled like a little pompom. Gardeners often plant it to keep pests away. Can you remember its name?",
                eitherOrLine = "Let me make it easier. Is it a marigold... or a tulip?",
                firstSoundLine = "Here's a little help. It starts with Ma... Ma...",
                correctLine = "Yes, that's right! It's a marigold. Well done! Look at that bright orange colour.",
                revealLine = "That's alright. Let's say it together... Marigold! Lovely. Bright orange and golden yellow petals.",
                clarifyLine = "Take all the time you need. Which flower do you think this is?"
            };
        }

        // ---- Birds (the same rules apply; the class name is historical) ----

        private const string BirdQuestion = "Can you tell me what this bird is?";
        private const string BirdClarify = "Take all the time you need. Which bird do you think this is?";

        /// <summary>The goose sitting on the lawn beside the path.</summary>
        public static FlowerDefinition CreateGoose()
        {
            return new FlowerDefinition
            {
                id = "goose",
                displayName = "Goose",
                acceptedAnswers = new[] { "goose", "geese", "white goose", "grey goose", "gray goose", "farm goose" },
                lookalikeNames = new[] { "duck", "ducks", "swan", "swans" },
                questionLine = BirdQuestion,
                guessAcknowledgementLine = "That's a lovely guess.",
                hintLine = "Let's look at it together. It has a long neck, webbed feet, and it often honks loudly near ponds and farms. Can you remember its name?",
                eitherOrLine = "Let me make it easier. Is it a goose... or a robin?",
                firstSoundLine = "Here's a little help. It starts with Goo... Goo...",
                correctLine = "Yes, that's right! It's a goose. Well done! Look how calmly it's resting on the grass.",
                revealLine = "That's alright. Let's say it together... Goose! Lovely. A long neck, webbed feet, and a loud honk.",
                clarifyLine = BirdClarify
            };
        }

        /// <summary>The peacock on the lawn, which opens its tail like a fan.</summary>
        public static FlowerDefinition CreatePeacock()
        {
            return new FlowerDefinition
            {
                id = "peacock",
                displayName = "Peacock",
                acceptedAnswers = new[] { "peacock", "peacocks", "pea cock", "peafowl", "indian peacock", "blue peacock" },
                lookalikeNames = new[] { "peahen", "peahens", "turkey", "turkeys", "pheasant", "pheasants" },
                questionLine = BirdQuestion,
                guessAcknowledgementLine = "That's a lovely guess.",
                hintLine = "Let's look at it together. It has a shining blue neck, and a long tail with eye-shaped patterns that it opens up like a big fan. Can you remember its name?",
                eitherOrLine = "Let me make it easier. Is it a pigeon... or a peacock?",
                firstSoundLine = "Here's a little help. It starts with Pea... Pea...",
                correctLine = "Yes, that's right! It's a peacock. Well done! Watch for when it opens its beautiful tail.",
                revealLine = "That's alright. Let's say it together... Peacock! Lovely. A shining blue neck, and a tail that opens like a fan.",
                clarifyLine = BirdClarify
            };
        }

        /// <summary>The small blue parrot (a budgie) standing on the bench.</summary>
        public static FlowerDefinition CreateParrot()
        {
            return new FlowerDefinition
            {
                id = "parrot",
                displayName = "Parrot",
                acceptedAnswers = new[]
                {
                    "parrot", "parrots", "blue parrot", "little parrot", "budgie", "budgies",
                    "budgerigar", "budgerigars", "parakeet", "parakeets", "lovebird", "lovebirds"
                },
                lookalikeNames = new[] { "cockatiel", "cockatiels", "cockatoo", "cockatoos", "macaw", "macaws" },
                questionLine = BirdQuestion,
                guessAcknowledgementLine = "That's a lovely guess.",
                hintLine = "Let's look at it together. It has bright blue and white feathers and a curved little beak, and some of these birds can even copy words people say. Can you remember its name?",
                eitherOrLine = "Let me make it easier. Is it a parrot... or a crow?",
                firstSoundLine = "Here's a little help. It starts with Pa... Pa...",
                correctLine = "Yes, that's right! It's a parrot. Well done! Maybe it will say hello to us.",
                revealLine = "That's alright. Let's say it together... Parrot! Lovely. Bright feathers, and it can copy words people say.",
                clarifyLine = BirdClarify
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
                    "shasta daisy", "shasta daisies",
                    "oxeye daisy", "oxeye daisies"
                },
                lookalikeNames = new[]
                {
                    "chamomile", "aster", "asters", "chrysanthemum", "chrysanthemums", "cosmos"
                },
                questionLine = "Can you tell me what this flower is?",
                guessAcknowledgementLine = "That's a lovely guess.",
                hintLine = "Let's look at it together. It has white petals and a yellow center. Can you remember its name?",
                eitherOrLine = "Let me make it easier. Is it a lily... or a daisy?",
                firstSoundLine = "Here's a little help. It starts with Day... Day...",
                correctLine = "Yes, that's right! It's a daisy. Well done! Look at those lovely petals.",
                revealLine = "That's alright. Let's say it together... Daisy! Lovely. White petals around a sunny yellow center.",
                clarifyLine = "Take all the time you need. Which flower do you think this is?"
            };
        }
    }
}
