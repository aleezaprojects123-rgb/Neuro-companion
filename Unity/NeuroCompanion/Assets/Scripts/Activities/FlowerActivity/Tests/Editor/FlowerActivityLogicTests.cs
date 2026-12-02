// FlowerActivityLogicTests.cs
// NeuroCompanion — Flower Activity, Step 1: EditMode unit tests.
//
// Lives in an "Editor" folder so it compiles into Assembly-CSharp-Editor, which
// already references NUnit. No assembly definition is required.

using NUnit.Framework;

namespace NeuroCompanion.Activities.Flower.Tests
{
    public class AnswerEvaluatorTests
    {
        private static AnswerOutcome Evaluate(string text)
        {
            return AnswerEvaluator.Evaluate(text, FlowerDefinition.CreateDaisy());
        }

        [TestCase("daisy")]
        [TestCase("Daisy")]
        [TestCase("  DAISY!  ")]
        [TestCase("daisies")]
        [TestCase("white daisy")]
        [TestCase("White    Daisies.")]
        [TestCase("shasta daisy")]
        [TestCase("A daisy?")]
        [TestCase("It's a daisy.")]
        [TestCase("It’s a daisy")]
        [TestCase("I think it is a daisy")]
        [TestCase("Um, maybe a daisy?")]
        [TestCase("That looks like a daisy")]
        [TestCase("They are daisies")]
        [TestCase("Oh, yes, a lovely little daisy, Carl")]
        [TestCase("daisy, daisy")]
        public void CorrectAnswersAndSynonyms(string text)
        {
            Assert.AreEqual(AnswerOutcome.Correct, Evaluate(text));
        }

        [TestCase("rose")]
        [TestCase("A tulip.")]
        [TestCase("I think it's a sunflower")]
        [TestCase("sun flower")]
        [TestCase("a white rose")]
        [TestCase("They are marigolds")]
        [TestCase("Cherry blossom?")]
        public void IncorrectAnswers(string text)
        {
            Assert.AreEqual(AnswerOutcome.Incorrect, Evaluate(text));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("    ")]
        [TestCase("...?!")]
        public void EmptyInputIsNoInput(string text)
        {
            Assert.AreEqual(AnswerOutcome.NoInput, Evaluate(text));
        }

        [TestCase("hmm")]
        [TestCase("(Voice detected)")]
        [TestCase("I don't know")]
        [TestCase("what a lovely day")]
        [TestCase("it has white petals")]
        [TestCase("a flower")]
        [TestCase("I used to grow roses")]
        [TestCase("I like roses")]
        [TestCase("My daughter is called Daisy")]
        [TestCase("daisychain")]
        [TestCase("what's the answer")]
        public void UnclearAnswers(string text)
        {
            Assert.AreEqual(AnswerOutcome.Unclear, Evaluate(text));
        }

        [TestCase("not a daisy")]
        [TestCase("It isn't a daisy")]
        [TestCase("I don't think it's a daisy")]
        [TestCase("No, a daisy")]
        [TestCase("it's not a rose")]
        [TestCase("never seen a tulip")]
        public void NegatedAnswersAreUnclear(string text)
        {
            Assert.AreEqual(AnswerOutcome.Unclear, Evaluate(text));
        }

        [TestCase("a rose or a daisy")]
        [TestCase("daisy and tulip")]
        [TestCase("rose, tulip")]
        [TestCase("daisy or something")]
        [TestCase("is it a daisy or not")]
        public void AmbiguousAnswersAreUnclear(string text)
        {
            Assert.AreEqual(AnswerOutcome.Unclear, Evaluate(text));
        }

        [Test]
        public void NormalizeHandlesCaseSpacingAndPunctuation()
        {
            Assert.AreEqual("its a white daisy", AnswerEvaluator.Normalize("  It's -- a\tWHITE,  daisy!! "));
        }
    }

    public class ActivityStateMachineTests
    {
        private FlowerDefinition _daisy;
        private ActivityStateMachine _machine;

        [SetUp]
        public void SetUp()
        {
            _daisy = FlowerDefinition.CreateDaisy();
            _machine = new ActivityStateMachine(_daisy);
        }

        private void AssertWaiting(int attempts)
        {
            Assert.AreEqual(QuestionState.AwaitingAnswer, _machine.State);
            Assert.AreEqual(attempts, _machine.IncorrectAttempts);
        }

        [Test]
        public void CorrectAnswerFinishes()
        {
            ActivityResponse response = _machine.SubmitAnswer("daisy");

            Assert.AreEqual(ResponseType.Correct, response.Type);
            Assert.AreEqual(_daisy.correctLine, response.Line);
            Assert.AreEqual(QuestionState.AnsweredCorrectly, _machine.State);
            Assert.AreEqual(0, _machine.IncorrectAttempts);
        }

        [Test]
        public void FirstIncorrectAnswerGivesHint()
        {
            ActivityResponse response = _machine.SubmitAnswer("rose");

            Assert.AreEqual(ResponseType.Hint, response.Type);
            Assert.AreEqual(_daisy.guessAcknowledgementLine + " " + _daisy.hintLine, response.Line);
            AssertWaiting(1);
        }

        [Test]
        public void SecondIncorrectAnswerAsksEitherOr()
        {
            _machine.SubmitAnswer("rose");
            ActivityResponse response = _machine.SubmitAnswer("tulip");

            Assert.AreEqual(ResponseType.EitherOr, response.Type);
            Assert.AreEqual(_daisy.guessAcknowledgementLine + " " + _daisy.eitherOrLine, response.Line);
            AssertWaiting(2);
        }

        [Test]
        public void ThirdIncorrectAnswerGivesTheFirstSound()
        {
            _machine.SubmitAnswer("rose");
            _machine.SubmitAnswer("tulip");
            ActivityResponse response = _machine.SubmitAnswer("lily");

            Assert.AreEqual(ResponseType.FirstSound, response.Type);
            Assert.AreEqual(_daisy.guessAcknowledgementLine + " " + _daisy.firstSoundLine, response.Line);
            AssertWaiting(3);
        }

        [Test]
        public void FourthIncorrectAnswerSaysItTogether()
        {
            _machine.SubmitAnswer("rose");
            _machine.SubmitAnswer("tulip");
            _machine.SubmitAnswer("lily");
            ActivityResponse response = _machine.SubmitAnswer("orchid");

            Assert.AreEqual(ResponseType.Reveal, response.Type);
            Assert.AreEqual(_daisy.revealLine, response.Line);
            StringAssert.Contains("Let's say it together", response.Line);
            Assert.AreEqual(QuestionState.Revealed, _machine.State);
            Assert.AreEqual(4, _machine.IncorrectAttempts);
        }

        [Test]
        public void CorrectAfterOneIncorrectFinishes()
        {
            _machine.SubmitAnswer("rose");

            Assert.AreEqual(ResponseType.Correct, _machine.SubmitAnswer("daisy").Type);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void SilenceSaysNothingAndDoesNotCount(string text)
        {
            ActivityResponse response = _machine.SubmitAnswer(text);

            Assert.AreEqual(ResponseType.None, response.Type);
            Assert.AreEqual(string.Empty, response.Line);
            AssertWaiting(0);
        }

        [Test]
        public void UnclearAnswersAskAgainAndNeverCount()
        {
            for (int i = 0; i < 5; i++)
            {
                ActivityResponse response = _machine.SubmitAnswer("rose or daisy");
                Assert.AreEqual(ResponseType.Clarify, response.Type);
                Assert.AreEqual(_daisy.clarifyLine, response.Line);
            }
            AssertWaiting(0);
        }

        [Test]
        public void RecognitionErrorsNeverCount()
        {
            _machine.SubmitAnswer("rose");

            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(ResponseType.None, _machine.ReportRecognitionError().Type);
            }
            AssertWaiting(1);
        }

        [Test]
        public void RequestedHintDoesNotCount()
        {
            ActivityResponse response = _machine.RequestHint();
            ActivityResponse second = _machine.RequestHint();
            ActivityResponse third = _machine.RequestHint();

            Assert.AreEqual(ResponseType.Hint, response.Type);
            Assert.AreEqual(_daisy.hintLine, response.Line);
            Assert.AreEqual(ResponseType.EitherOr, second.Type, "Asking again gives the either/or question.");
            Assert.AreEqual(_daisy.eitherOrLine, second.Line);
            Assert.AreEqual(ResponseType.FirstSound, third.Type, "Then the first sound.");
            Assert.AreEqual(_daisy.firstSoundLine, third.Line);
            AssertWaiting(0);
        }

        [Test]
        public void FirstWrongGuessAfterRequestedHintAsksEitherOr()
        {
            _machine.RequestHint();

            Assert.AreEqual(ResponseType.EitherOr, _machine.SubmitAnswer("rose").Type);
            AssertWaiting(1);
        }

        [Test]
        public void RequestedAnswerRevealsWithoutCounting()
        {
            ActivityResponse response = _machine.RequestAnswer();

            Assert.AreEqual(ResponseType.Reveal, response.Type);
            Assert.AreEqual(_daisy.revealLine, response.Line);
            Assert.AreEqual(QuestionState.Revealed, _machine.State);
            Assert.AreEqual(0, _machine.IncorrectAttempts);
        }

        [Test]
        public void RepeatReturnsQuestionWithoutCounting()
        {
            ActivityResponse response = _machine.RepeatQuestion();

            Assert.AreEqual(ResponseType.Question, response.Type);
            Assert.AreEqual(_daisy.questionLine, response.Line);
            AssertWaiting(0);
        }

        [Test]
        public void NothingHappensAfterFinishing()
        {
            _machine.RequestAnswer();

            Assert.AreEqual(ResponseType.None, _machine.SubmitAnswer("rose").Type);
            Assert.AreEqual(ResponseType.None, _machine.RequestHint().Type);
            Assert.AreEqual(ResponseType.None, _machine.RequestAnswer().Type);
            Assert.AreEqual(ResponseType.None, _machine.RepeatQuestion().Type);
            Assert.AreEqual(0, _machine.IncorrectAttempts);
        }
    }

    public class FlowerDefinitionTests
    {
        [Test]
        public void HintAndClarifyLinesDoNotRevealTheName()
        {
            FlowerDefinition daisy = FlowerDefinition.CreateDaisy();
            string spoken = AnswerEvaluator.Normalize(
                daisy.questionLine + " " + daisy.guessAcknowledgementLine + " " +
                daisy.hintLine + " " + daisy.clarifyLine);

            StringAssert.DoesNotContain("daisy", spoken);
            StringAssert.DoesNotContain("daisies", spoken);
        }

        // CarlDialogueController swaps in an old recorded clip when a line without
        // its own audio contains one of these phrases.
        [Test]
        public void LinesAvoidExistingRecordedClipPhrases()
        {
            FlowerDefinition d = FlowerDefinition.CreateDaisy();
            string[] lines =
            {
                d.questionLine, d.guessAcknowledgementLine, d.hintLine,
                d.correctLine, d.revealLine, d.clarifyLine
            };
            string[] triggers =
            {
                "doing just fine", "how are you feeling", "hello there", "good to see you",
                "nurturing", "planting station", "coming along", "cherry blossoms"
            };

            foreach (string line in lines)
            {
                foreach (string trigger in triggers)
                {
                    StringAssert.DoesNotContain(trigger, line.ToLowerInvariant());
                }
            }
        }
    }

    public class IntentMatcherTests
    {
        [TestCase("Let's start an activity.")]
        [TestCase("Lets start an activity")]
        [TestCase("Can we start an activity?")]
        [TestCase("Let's play a flower game.")]
        [TestCase("Can we look at the flowers?")]
        [TestCase("I want to play a game.")]
        [TestCase("Carl, could we do an activity together?")]
        [TestCase("Okay, let us look at some flowers, please")]
        [TestCase("I would like to start an activity now")]
        [TestCase("Start an activity")]
        public void ActivityRequests(string text)
        {
            Assert.IsTrue(IntentMatcher.IsActivityRequest(text));
        }

        [TestCase("I don't want to start an activity.")]
        [TestCase("Let's not play a game.")]
        [TestCase("I do not want to look at the flowers")]
        [TestCase("No, don't start an activity")]
        [TestCase("Can we not play a game?")]
        [TestCase("Never start a game")]
        public void NegatedPhrasesAreNotRequests(string text)
        {
            Assert.IsFalse(IntentMatcher.IsActivityRequest(text));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Hi Carl, how are you?")]
        [TestCase("Tell me about the flowers")]
        [TestCase("I like to look at the flowers")]
        [TestCase("We used to play a game when I was young")]
        [TestCase("Did you start the activity yesterday?")]
        [TestCase("The flowers are lovely")]
        [TestCase("activity")]
        public void OrdinaryConversationIsNotARequest(string text)
        {
            Assert.IsFalse(IntentMatcher.IsActivityRequest(text));
        }
    }
}
