// FlowerTourTests.cs
// NeuroCompanion — Flower Activity: EditMode tests for the four-flower tour
//
// Uses a fake Carl and a fake host, so no GameObject is created and the open scene
// is not touched.

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower.Tests
{
    public class FlowerTourDataTests
    {
        // Flower centres in the garden (from the scene).
        private static readonly Vector3[] FlowerCentres =
        {
            new Vector3(3.50f, 0f, -14.00f),
            new Vector3(16.10f, 0f, -8.80f),
            new Vector3(25.50f, 0f, -8.00f),
            new Vector3(20.20f, 0f, 11.20f)
        };

        [Test]
        public void TourVisitsRoseLavenderDaisyMarigoldInOrder()
        {
            FlowerTourStop[] tour = FlowerTour.Create();

            CollectionAssert.AreEqual(new[] { "pink_rose", "lavender", "daisy", "marigold" },
                System.Array.ConvertAll(tour, t => t.flower.id));
        }

        [Test]
        public void EveryLegIsValidAndWaitsAtItsFlower()
        {
            WalkRoute rose = WalkRoute.CreateBlushRose();
            foreach (FlowerTourStop stop in FlowerTour.Create())
            {
                Assert.IsTrue(stop.route.IsValid(out string reason), reason);
                Assert.IsTrue(stop.route.holdAtFlower);
                Assert.AreEqual(rose.homePosition, stop.route.homePosition);
                Assert.AreEqual(rose.homeYaw, stop.route.homeYaw);
            }
        }

        [Test]
        public void FirstLegIsTheTestedRoseRoute()
        {
            WalkRoute first = FlowerTour.Create()[0].route;
            WalkRoute rose = WalkRoute.CreateBlushRose();

            Assert.AreEqual(rose.stopPosition, first.stopPosition);
            Assert.AreEqual(rose.flowerYaw, first.flowerYaw);
            Assert.IsEmpty(first.waypoints);
        }

        [Test]
        public void CarlStopsBesideAndFacesEachFlower()
        {
            FlowerTourStop[] tour = FlowerTour.Create();
            for (int i = 0; i < tour.Length; i++)
            {
                WalkRoute r = tour[i].route;
                float distance = WalkRoute.HorizontalDistance(r.stopPosition, FlowerCentres[i]);
                Assert.That(distance, Is.InRange(1.6f, 2.4f), tour[i].flower.id);
                float facing = WalkRoute.YawTowards(r.stopPosition, FlowerCentres[i]);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(facing, r.flowerYaw)), 3f, tour[i].flower.id);
            }
        }

        [Test]
        public void CameraLooksTowardEachFlower()
        {
            FlowerTourStop[] tour = FlowerTour.Create();
            for (int i = 0; i < tour.Length; i++)
            {
                Vector3 look = tour[i].cameraTarget - tour[i].cameraPosition;
                Vector3 toFlower = FlowerCentres[i] + Vector3.up * 0.25f - tour[i].cameraPosition;
                // The camera aims between Carl and the flower; the flower must stay
                // inside half the 52-degree vertical field of view.
                Assert.Less(Vector3.Angle(look, toFlower), 26f, tour[i].flower.id);
                Assert.That(tour[i].cameraPosition.y, Is.InRange(1f, 2f));
            }
        }
    }

    public class TourFlowerAnswerTests
    {
        [TestCase("lavender", "lavender")]
        [TestCase("lavender", "It's lavender, Carl")]
        [TestCase("lavender", "purple lavender")]
        [TestCase("daisy", "a white daisy")]
        [TestCase("daisy", "daisies")]
        [TestCase("marigold", "marigold")]
        [TestCase("marigold", "I think it's an orange marigold")]
        [TestCase("marigold", "golden marigolds")]
        public void CorrectAnswers(string id, string text)
        {
            Assert.AreEqual(AnswerOutcome.Correct, AnswerEvaluator.Evaluate(text, Find(id)));
        }

        [TestCase("lavender", "a rose")]
        [TestCase("lavender", "daisy")]
        [TestCase("daisy", "marigold")]
        [TestCase("marigold", "lavender")]
        [TestCase("marigold", "a sunflower")]
        public void IncorrectAnswers(string id, string text)
        {
            Assert.AreEqual(AnswerOutcome.Incorrect, AnswerEvaluator.Evaluate(text, Find(id)));
        }

        [TestCase("lavender", "lilac")]
        [TestCase("lavender", "is it heather")]
        [TestCase("daisy", "chamomile")]
        [TestCase("daisy", "an aster")]
        [TestCase("marigold", "calendula")]
        [TestCase("marigold", "a chrysanthemum")]
        [TestCase("marigold", "not a marigold")]
        public void LookalikesAndNegationsAreUnclear(string id, string text)
        {
            Assert.AreEqual(AnswerOutcome.Unclear, AnswerEvaluator.Evaluate(text, Find(id)));
        }

        [Test]
        public void CluesNeverSayTheName()
        {
            foreach (FlowerTourStop stop in FlowerTour.Create())
            {
                FlowerDefinition f = stop.flower;
                string spoken = AnswerEvaluator.Normalize(f.questionLine + " " + f.guessAcknowledgementLine + " " +
                                                          f.hintLine + " " + f.clarifyLine);
                foreach (string answer in f.acceptedAnswers)
                {
                    foreach (string word in AnswerEvaluator.Normalize(answer).Split(' '))
                    {
                        if (word == "pink" || word == "white" || word == "purple" || word == "orange" ||
                            word == "yellow" || word == "golden") continue;
                        StringAssert.DoesNotContain(" " + word + " ", " " + spoken + " ", f.id);
                    }
                }
            }
        }

        [Test]
        public void TourLinesAvoidExistingRecordedClipPhrases()
        {
            string[] triggers =
            {
                "doing just fine", "how are you feeling", "hello there", "good to see you",
                "nurturing", "planting station", "coming along", "cherry blossoms"
            };

            foreach (string line in ActivityLines.All(VoiceClipTests.TourFlowers()))
                foreach (string trigger in triggers)
                    StringAssert.DoesNotContain(trigger, line.ToLowerInvariant());
        }

        private static FlowerDefinition Find(string id)
        {
            foreach (FlowerTourStop stop in FlowerTour.Create())
                if (stop.flower.id == id) return stop.flower;
            throw new KeyNotFoundException(id);
        }
    }

    public class TourSessionTests
    {
        private const string Request = "Carl, let's start an activity.";

        private FakeHost _host;
        private FlowerDefinition[] _flowers;
        private FlowerActivitySession _session;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            _flowers = VoiceClipTests.TourFlowers();
            _session = new FlowerActivitySession(_host, _flowers);
        }

        private void Arrive()
        {
            _host.Speaking = false;
            _host.Arrived = true;
            _session.Update();
            _host.Speaking = false;
            Assert.AreEqual(ActivityPhase.Asking, _session.Phase);
        }

        private void Start()
        {
            _session.HandleTranscript(Request);
            _host.Speaking = false;
            _session.Update();
            Arrive();
        }

        private void FinishFeedback()
        {
            _host.Speaking = false;
            _session.Update();
        }

        [Test]
        public void CorrectAnswersVisitAllFourFlowersThenGoHome()
        {
            Start();
            string[] answers = { "pink rose", "lavender", "daisy", "marigold" };

            for (int i = 0; i < answers.Length; i++)
            {
                Assert.AreEqual(i, _session.FlowerIndex);
                Assert.AreEqual(i, _host.FramedIndex);
                Assert.AreEqual(_flowers[i].questionLine, _host.Last);

                _session.HandleTranscript(answers[i]);
                Assert.AreEqual(_flowers[i].correctLine, _host.Last);
                FinishFeedback();

                if (i < answers.Length - 1)
                {
                    Assert.AreEqual(ActivityLines.NextFlower, _host.Last);
                    Assert.AreEqual(i + 1, _host.WalkTargets[_host.WalkTargets.Count - 1]);
                    Assert.AreEqual(ActivityPhase.Walking, _session.Phase);
                    Assert.IsFalse(_host.ReturnRequested);
                    Arrive();
                }
            }

            Assert.AreEqual(ActivityLines.Finished, _host.Last);
            Assert.IsTrue(_host.ReturnRequested);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, _host.WalkTargets);
        }

        [Test]
        public void EachFlowerGetsClueThenFirstSoundThenRevealThenMovesOn()
        {
            Start();

            _session.HandleTranscript("tulip");
            Assert.AreEqual(_flowers[0].guessAcknowledgementLine + " " + _flowers[0].hintLine, _host.Last);
            _session.HandleTranscript("daisy");
            Assert.AreEqual(_flowers[0].guessAcknowledgementLine + " " + _flowers[0].eitherOrLine, _host.Last);
            _session.HandleTranscript("lavender");
            Assert.AreEqual(_flowers[0].guessAcknowledgementLine + " " + _flowers[0].firstSoundLine, _host.Last);
            _session.HandleTranscript("lily");
            Assert.AreEqual(_flowers[0].revealLine, _host.Last);
            FinishFeedback();
            Assert.AreEqual(ActivityLines.NextFlower, _host.Last);
            Arrive();

            // Attempts start again at the next flower.
            Assert.AreEqual(0, _session.IncorrectAttempts);
            _session.HandleTranscript("rose");
            Assert.AreEqual(_flowers[1].guessAcknowledgementLine + " " + _flowers[1].hintLine, _host.Last);
            Assert.AreEqual(1, _session.IncorrectAttempts);
        }

        [Test]
        public void AskingForTheAnswerStillMovesOn()
        {
            Start();
            _session.HandleTranscript("Tell me the answer");
            Assert.AreEqual(_flowers[0].revealLine, _host.Last);
            FinishFeedback();

            Assert.AreEqual(1, _session.FlowerIndex);
            Assert.AreEqual(ActivityLines.NextFlower, _host.Last);
        }

        [Test]
        public void SkipMovesToTheNextFlowerAndOnlyGoesHomeAfterTheLast()
        {
            Start();
            for (int i = 0; i < 3; i++)
            {
                _session.HandleTranscript("Skip this one");
                Assert.AreEqual(ActivityLines.SkipToNext, _host.Last);
                Assert.IsFalse(_host.ReturnRequested);
                Arrive();
            }

            _session.HandleTranscript("Skip this one");
            Assert.AreEqual(ActivityLines.Skip, _host.Last);
            Assert.IsTrue(_host.ReturnRequested);
        }

        [Test]
        public void StopBetweenFlowersGoesHome()
        {
            Start();
            _session.HandleTranscript("rose");
            FinishFeedback();
            Assert.AreEqual(ActivityPhase.Walking, _session.Phase);

            _session.HandleTranscript("That's enough");

            Assert.AreEqual(ActivityLines.Stop, _host.Last);
            Assert.IsTrue(_host.ReturnRequested);
            Assert.IsFalse(_session.OwnsConversation);
        }

        [Test]
        public void SpeechWhileWalkingToTheNextFlowerIsNotAnAnswer()
        {
            Start();
            _session.HandleTranscript("rose");
            FinishFeedback();

            int said = _host.Said.Count;
            _session.HandleTranscript("lavender");

            Assert.AreEqual(said, _host.Said.Count, "Carl stays quiet while walking.");
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [Test]
        public void ANewTourStartsAgainAtTheRose()
        {
            Start();
            _session.HandleTranscript("rose");
            FinishFeedback();
            _session.HandleTranscript("stop");
            _host.Walking = false;
            _host.Speaking = false;
            _session.Update();
            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);

            _host.WalkTargets.Clear();
            Start();
            Assert.AreEqual(0, _session.FlowerIndex);
            CollectionAssert.AreEqual(new[] { 0 }, _host.WalkTargets);
        }
    }

    public class TourWalkTests
    {
        private const float Step = 0.05f;

        private FakeCarl _carl;
        private CarlWalkSession _walk;
        private FlowerTourStop[] _tour;
        private Vector3 _home;
        private Quaternion _homeRotation;
        private readonly List<Vector3> _visited = new List<Vector3>();

        [SetUp]
        public void SetUp()
        {
            _carl = new FakeCarl();
            _walk = new CarlWalkSession();
            _tour = FlowerTour.Create();
            _home = _carl.Position;
            _homeRotation = _carl.Rotation;
            _visited.Clear();
            Assert.IsTrue(_walk.TryStart(_carl, _tour[0].route, out string reason), reason);
        }

        private void TickUntil(WalkPhase phase, int limit = 20000)
        {
            for (int i = 0; i < limit && _walk.IsActive && _walk.Phase != phase; i++)
            {
                Vector3 before = _carl.Position;
                _walk.Tick(Step);
                Assert.LessOrEqual(WalkRoute.HorizontalDistance(before, _carl.Position), 1.2f * Step + 0.001f);
                _visited.Add(_carl.Position);
            }
            Assert.AreEqual(phase, _walk.Phase);
        }

        private void TickToEnd()
        {
            for (int i = 0; i < 40000 && _walk.IsActive; i++)
            {
                _walk.Tick(Step);
                _visited.Add(_carl.Position);
            }
            Assert.IsFalse(_walk.IsActive);
        }

        private void AssertVisited(Vector3 point)
        {
            Assert.IsTrue(_visited.Exists(p => WalkRoute.HorizontalDistance(p, point) < 0.001f), "Did not pass " + point);
        }

        private void AssertHomeRestored()
        {
            Assert.IsTrue(_walk.PoseRestored, _walk.EndReason);
            Assert.AreEqual(_home, _carl.Position);
            Assert.AreEqual(_homeRotation, _carl.Rotation);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }

        [Test]
        public void WalksTheWholeTourThroughEveryWaypoint()
        {
            TickUntil(WalkPhase.WaitingAtFlower);
            Assert.AreEqual(_tour[0].route.stopPosition, _carl.Position);

            for (int i = 1; i < _tour.Length; i++)
            {
                Assert.IsTrue(_walk.ContinueTo(_tour[i].route));
                TickUntil(WalkPhase.WaitingAtFlower);

                WalkRoute leg = _tour[i].route;
                foreach (Vector3 point in leg.waypoints) AssertVisited(point);
                Assert.AreEqual(leg.stopPosition, _carl.Position);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, leg.flowerYaw, 0f), _carl.Rotation), 0.2f);
            }
        }

        [Test]
        public void ReturnsFromTheLastFlowerByItsOwnPath()
        {
            TickUntil(WalkPhase.WaitingAtFlower);
            for (int i = 1; i < _tour.Length; i++)
            {
                _walk.ContinueTo(_tour[i].route);
                TickUntil(WalkPhase.WaitingAtFlower);
            }
            _visited.Clear();

            _walk.RequestReturn();
            TickToEnd();

            foreach (Vector3 point in _tour[_tour.Length - 1].route.homeWaypoints) AssertVisited(point);
            AssertVisited(_home);
            AssertHomeRestored();
        }

        [Test]
        public void ReturningMidWayRetracesTheLegThenUsesThePreviousStopsPath()
        {
            TickUntil(WalkPhase.WaitingAtFlower);
            _walk.ContinueTo(_tour[1].route);
            TickUntil(WalkPhase.WaitingAtFlower);
            _walk.ContinueTo(_tour[2].route);   // daisy leg, via waypoints

            // Walk past the first three waypoints, then ask to go home.
            WalkRoute daisy = _tour[2].route;
            for (int i = 0; i < 20000 && !_visited.Exists(p => WalkRoute.HorizontalDistance(p, daisy.waypoints[2]) < 0.001f); i++)
            {
                _walk.Tick(Step);
                _visited.Add(_carl.Position);
            }
            for (int i = 0; i < 10; i++) _walk.Tick(Step);
            _visited.Clear();

            Assert.IsTrue(_walk.RequestReturn());
            TickToEnd();

            AssertVisited(daisy.waypoints[2]);
            AssertVisited(daisy.waypoints[0]);
            AssertVisited(_tour[1].route.stopPosition); // lavender stop
            AssertHomeRestored();
        }

        [Test]
        public void ContinueIsOnlyAllowedWhileWaitingAtAFlower()
        {
            Assert.IsFalse(_walk.ContinueTo(_tour[1].route), "Not before reaching the rose.");
            TickUntil(WalkPhase.WaitingAtFlower);
            Assert.IsTrue(_walk.ContinueTo(_tour[1].route));
            Assert.IsFalse(_walk.ContinueTo(_tour[2].route), "Not while walking.");
        }

        [Test]
        public void PatientModeExitMidTourNeverMovesCarlBack()
        {
            TickUntil(WalkPhase.WaitingAtFlower);
            _walk.ContinueTo(_tour[1].route);
            for (int i = 0; i < 50; i++) _walk.Tick(Step);
            var reset = new Vector3(14.5f, 0.05f, -7f);
            _carl.Idle = false;
            _carl.MoveExternally(reset, 206f);

            _walk.Tick(Step);

            Assert.IsFalse(_walk.IsActive);
            Assert.IsFalse(_walk.PoseRestored);
            Assert.AreEqual(reset, _carl.Position);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }
    }

    public class ActivityResultRecordingTests
    {
        private FakeHost _host;
        private FlowerActivitySession _session;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            _session = new FlowerActivitySession(_host, VoiceClipTests.TourFlowers());
            _session.HandleTranscript("Carl, let's start an activity.");
            _host.Speaking = false;
            _session.Update();
            _host.Arrived = true;
            _session.Update();
            _host.Speaking = false;
        }

        [Test]
        public void CorrectFirstTimeIsRecorded()
        {
            _session.HandleTranscript("a rose");
            CollectionAssert.AreEqual(new[] { "pink_rose:correct:0:nohint" }, _host.Results);
        }

        [Test]
        public void CorrectAfterAClueOrHintIsRecordedAsSuch()
        {
            _session.HandleTranscript("give me a hint");
            _session.HandleTranscript("tulip");
            _session.HandleTranscript("rose");
            CollectionAssert.AreEqual(new[] { "pink_rose:correct:1:hint" }, _host.Results);
        }

        [Test]
        public void RevealIsRecorded()
        {
            _session.HandleTranscript("tulip");
            _session.HandleTranscript("daisy");
            _session.HandleTranscript("lily");
            _session.HandleTranscript("orchid");
            CollectionAssert.AreEqual(new[] { "pink_rose:revealed:4:nohint" }, _host.Results);
        }

        [Test]
        public void EverySubjectHasAFirstSoundThatDoesNotSayTheName()
        {
            foreach (FlowerTourStop stop in FlowerTour.Create())
                AssertFirstSound(stop.flower);
            foreach (FlowerTourStop stop in BirdTour.Create())
                AssertFirstSound(stop.flower);
        }

        private static void AssertFirstSound(FlowerDefinition f)
        {
            Assert.IsNotEmpty(f.firstSoundLine, f.id);
            StringAssert.StartsWith("Here's a little help. It starts with", f.firstSoundLine);
            string spoken = " " + AnswerEvaluator.Normalize(f.firstSoundLine) + " ";
            foreach (string answer in f.acceptedAnswers)
                if (!answer.Contains(" "))
                    StringAssert.DoesNotContain(" " + AnswerEvaluator.Normalize(answer) + " ", spoken, f.id);
        }

        [Test]
        public void SkipIsRecordedAndNothingElseIs()
        {
            _session.HandleTranscript("uh");
            _session.HandleTranscript("say that again");
            _session.HandleTranscript("skip this one");
            CollectionAssert.AreEqual(new[] { "pink_rose:skipped:0:nohint" }, _host.Results);
        }

        [Test]
        public void StoppingMidQuestionRecordsNothing()
        {
            _session.HandleTranscript("tulip");
            _session.HandleTranscript("stop");
            Assert.IsEmpty(_host.Results);
        }

        [Test]
        public void EachFlowerIsRecordedOnce()
        {
            _session.HandleTranscript("rose");
            _host.Speaking = false;
            _session.Update();               // walks to lavender
            _host.Speaking = false;
            _host.Arrived = true;
            _session.Update();
            _host.Speaking = false;
            _session.HandleTranscript("lavender");

            CollectionAssert.AreEqual(new[] { "pink_rose:correct:0:nohint", "lavender:correct:0:nohint" }, _host.Results);
        }
    }
}
