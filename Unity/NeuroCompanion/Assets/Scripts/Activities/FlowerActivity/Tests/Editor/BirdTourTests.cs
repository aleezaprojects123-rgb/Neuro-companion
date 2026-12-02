// BirdTourTests.cs
// NeuroCompanion — EditMode tests for the bird tour and the flowers-or-birds choice.
// Uses a fake host, so no GameObject is created and the open scene is not touched.

using NUnit.Framework;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower.Tests
{
    public class ChoiceTests
    {
        private FakeHost _host;
        private FlowerActivitySession _session;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            _session = new FlowerActivitySession(_host, VoiceClipTests.TourFlowers(), VoiceClipTests.TourBirds());
        }

        private void AskToStart()
        {
            Assert.IsTrue(_session.HandleTranscript("Carl, let's start an activity."));
            Assert.AreEqual(ActivityLines.Choose, _host.Last);
            Assert.AreEqual(ActivityPhase.Choosing, _session.Phase);
            Assert.AreEqual(0, _host.Walks);
        }

        [TestCase("Birds")]
        [TestCase("The birds, please")]
        [TestCase("I'd like to see the parrot")]
        public void ChoosingBirdsStartsTheBirdTour(string answer)
        {
            AskToStart();
            _session.HandleTranscript(answer);

            Assert.AreEqual(TourLines.Birds.Start, _host.Last);
            CollectionAssert.AreEqual(new[] { TourKind.Birds }, _host.Tours);
            Assert.AreEqual(TourKind.Birds, _session.Tour);
        }

        [TestCase("Flowers")]
        [TestCase("Let's look at the flowers")]
        [TestCase("I don't mind")]
        [TestCase("You choose")]
        public void ChoosingFlowersOrLeavingItToCarlStartsTheFlowerTour(string answer)
        {
            AskToStart();
            _session.HandleTranscript(answer);

            Assert.AreEqual(ActivityLines.Start, _host.Last);
            CollectionAssert.AreEqual(new[] { TourKind.Flowers }, _host.Tours);
        }

        [Test]
        public void NamingBothAsksAgain()
        {
            AskToStart();
            _session.HandleTranscript("flowers or birds, hmm");

            Assert.AreEqual(ActivityLines.ChooseAgain, _host.Last);
            Assert.AreEqual(ActivityPhase.Choosing, _session.Phase);
        }

        [TestCase("No thanks")]
        [TestCase("Not now")]
        [TestCase("I don't want to")]
        [TestCase("Stop")]
        public void DecliningEndsPolitelyWithoutWalking(string answer)
        {
            AskToStart();
            _session.HandleTranscript(answer);

            Assert.AreEqual(ActivityLines.ChoiceDeclined, _host.Last);
            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
            Assert.AreEqual(0, _host.Walks);
        }

        [Test]
        public void NoiseWhileChoosingIsIgnored()
        {
            AskToStart();
            int said = _host.Said.Count;

            Assert.IsTrue(_session.HandleTranscript("uh"));

            Assert.AreEqual(said, _host.Said.Count);
            Assert.AreEqual(ActivityPhase.Choosing, _session.Phase);
        }

        [Test]
        public void ChangingTheSubjectReturnsToNormalConversation()
        {
            AskToStart();

            Assert.IsFalse(_session.HandleTranscript("What did you have for breakfast today"));
            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
        }

        [TestCase("Let's look at the birds", TourKind.Birds)]
        [TestCase("Can we see the birds together?", TourKind.Birds)]
        [TestCase("Can we do a bird activity?", TourKind.Birds)]
        [TestCase("Let's look at the flowers", TourKind.Flowers)]
        public void NamingATourStartsItDirectly(string request, TourKind expected)
        {
            _session.HandleTranscript(request);

            CollectionAssert.AreEqual(new[] { expected }, _host.Tours);
            Assert.AreEqual(ActivityPhase.Announcing, _session.Phase);
        }

        [Test]
        public void BirdTourVisitsAllThreeBirdsThenGoesHome()
        {
            _session.HandleTranscript("Let's look at the birds");
            FlowerDefinition[] birds = VoiceClipTests.TourBirds();
            _host.Speaking = false;
            _session.Update();
            string[] answers = { "a goose", "peacock", "a parrot" };

            for (int i = 0; i < 3; i++)
            {
                _host.Speaking = false;
                _host.Arrived = true;
                _session.Update();
                _host.Speaking = false;
                Assert.AreEqual(birds[i].questionLine, _host.Last);

                _session.HandleTranscript(answers[i]);
                Assert.AreEqual(birds[i].correctLine, _host.Last);
                _host.Speaking = false;
                _session.Update();
            }

            Assert.AreEqual(TourLines.Birds.Finished, _host.Last);
            Assert.IsTrue(_host.ReturnRequested);
            CollectionAssert.AreEqual(new[] { "goose:correct:0:nohint", "peacock:correct:0:nohint", "parrot:correct:0:nohint" }, _host.Results);
        }

        [Test]
        public void BirdTourUsesBirdLinesForNextAndSkip()
        {
            _session.HandleTranscript("Let's look at the birds");
            _host.Speaking = false;
            _session.Update();
            _host.Arrived = true;
            _session.Update();
            _host.Speaking = false;

            _session.HandleTranscript("skip this one");
            Assert.AreEqual(TourLines.Birds.SkipToNext, _host.Last);
        }
    }

    public class BirdAnswerTests
    {
        private static AnswerOutcome Evaluate(FlowerDefinition bird, string text) => AnswerEvaluator.Evaluate(text, bird);

        [TestCase("a goose")]
        [TestCase("geese")]
        [TestCase("it's a white goose")]
        public void GooseCorrect(string text) => Assert.AreEqual(AnswerOutcome.Correct, Evaluate(FlowerDefinition.CreateGoose(), text));

        [TestCase("peacock")]
        [TestCase("a beautiful peacock")]
        [TestCase("pea cock")]
        public void PeacockCorrect(string text) => Assert.AreEqual(AnswerOutcome.Correct, Evaluate(FlowerDefinition.CreatePeacock(), text));

        [TestCase("a parrot")]
        [TestCase("budgie")]
        [TestCase("a little blue parakeet")]
        public void ParrotCorrect(string text) => Assert.AreEqual(AnswerOutcome.Correct, Evaluate(FlowerDefinition.CreateParrot(), text));

        [Test]
        public void WrongBirdsAreIncorrect()
        {
            Assert.AreEqual(AnswerOutcome.Incorrect, Evaluate(FlowerDefinition.CreateGoose(), "a peacock"));
            Assert.AreEqual(AnswerOutcome.Incorrect, Evaluate(FlowerDefinition.CreateParrot(), "sparrow"));
            Assert.AreEqual(AnswerOutcome.Incorrect, Evaluate(FlowerDefinition.CreatePeacock(), "an eagle"));
        }

        [Test]
        public void LookalikesAreUnclear()
        {
            Assert.AreEqual(AnswerOutcome.Unclear, Evaluate(FlowerDefinition.CreateGoose(), "a duck"));
            Assert.AreEqual(AnswerOutcome.Unclear, Evaluate(FlowerDefinition.CreatePeacock(), "a turkey"));
            Assert.AreEqual(AnswerOutcome.Unclear, Evaluate(FlowerDefinition.CreateParrot(), "a cockatoo"));
        }

        [Test]
        public void CluesNeverSayTheBirdsName()
        {
            foreach (FlowerTourStop stop in BirdTour.Create())
            {
                FlowerDefinition b = stop.flower;
                string spoken = " " + AnswerEvaluator.Normalize(b.questionLine + " " + b.hintLine + " " + b.clarifyLine) + " ";
                foreach (string answer in b.acceptedAnswers)
                    foreach (string word in AnswerEvaluator.Normalize(answer).Split(' '))
                    {
                        if (word == "blue" || word == "white" || word == "little" || word == "grey" || word == "gray" ||
                            word == "farm" || word == "indian") continue;
                        StringAssert.DoesNotContain(" " + word + " ", spoken, b.id);
                    }
            }
        }
    }

    public class BirdTourDataTests
    {
        [Test]
        public void ThreeValidLegsThatWaitAtEachBird()
        {
            FlowerTourStop[] tour = BirdTour.Create();
            CollectionAssert.AreEqual(new[] { "goose", "peacock", "parrot" }, System.Array.ConvertAll(tour, t => t.flower.id));
            foreach (FlowerTourStop stop in tour)
            {
                Assert.IsTrue(stop.route.IsValid(out string reason), reason);
                Assert.IsTrue(stop.route.holdAtFlower);
            }
        }

        [Test]
        public void CarlStopsBesideAndFacesEachBird()
        {
            Vector3[] birds = { new Vector3(9.2f, 0f, -19.2f), BirdTour.PeacockPosition, BirdTour.ParrotPosition };
            FlowerTourStop[] tour = BirdTour.Create();
            for (int i = 0; i < tour.Length; i++)
            {
                WalkRoute r = tour[i].route;
                Assert.That(WalkRoute.HorizontalDistance(r.stopPosition, birds[i]), Is.InRange(1.8f, 2.8f), tour[i].flower.id);
                float facing = WalkRoute.YawTowards(r.stopPosition, birds[i]);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(facing, r.flowerYaw)), 3f, tour[i].flower.id);
            }
        }

        [Test]
        public void ParrotHasOnlyTheProfessorHassanGreeting()
        {
            Assert.IsNotNull(Resources.Load<AudioClip>("Birds/Voice/parrot_hello_professor_hassan"));
            Assert.IsNull(Resources.Load<AudioClip>("Birds/Voice/parrot_hello_fatima"));
            Assert.IsNull(Resources.Load<AudioClip>("Birds/Voice/parrot_hello_aleeza"));

            var prefab = Resources.Load<GameObject>("Birds/Parrot");
            var parrot = prefab.GetComponent<NeuroCompanion.Activities.Birds.ParrotBehaviour>();
            Assert.IsNotNull(parrot.greeting);
            Assert.AreEqual("parrot_hello_professor_hassan", parrot.greeting.name);
        }

        [Test]
        public void MisheardWordsAreAskedAgainThenGetTheClue()
        {
            var host = new FakeHost();
            var session = new FlowerActivitySession(host, VoiceClipTests.TourFlowers(), VoiceClipTests.TourBirds());
            session.HandleTranscript("Let's look at the birds");
            host.Speaking = false;
            session.Update();
            host.Arrived = true;
            session.Update();
            host.Speaking = false;
            FlowerDefinition goose = FlowerDefinition.CreateGoose();

            session.HandleTranscript("it's a ghost");          // a misheard "goose"
            Assert.AreEqual(goose.clarifyLine, host.Last);
            session.HandleTranscript("it goes");
            Assert.AreEqual(goose.hintLine, host.Last);
            Assert.AreEqual(0, session.IncorrectAttempts);

            session.HandleTranscript("a goose");
            Assert.AreEqual(goose.correctLine, host.Last);
            CollectionAssert.AreEqual(new[] { "goose:correct:0:hint" }, host.Results);
        }

        [Test]
        public void CarlWaitsForTheViewToSettleBeforeAsking()
        {
            var host = new FakeHost();
            var session = new FlowerActivitySession(host, VoiceClipTests.TourFlowers(), VoiceClipTests.TourBirds());
            session.HandleTranscript("Let's look at the birds");
            host.Speaking = false;
            session.Update();
            int said = host.Said.Count;

            host.Arrived = true;
            host.CameraSettling = true;
            session.Update();
            Assert.AreEqual(said, host.Said.Count, "No question while the view is still moving.");

            host.CameraSettling = false;
            session.Update();
            Assert.AreEqual(FlowerDefinition.CreateGoose().questionLine, host.Last);
        }

        [Test]
        public void EveryLineOfBothToursHasAClip()
        {
            ActivityVoiceLibrary library = ActivityVoiceLibrary.Load();
            foreach (string line in ActivityLines.All(VoiceClipTests.TourFlowers(), VoiceClipTests.TourBirds()))
                Assert.IsNotNull(library.Find(line), "No clip for: " + line);
        }
    }
}
