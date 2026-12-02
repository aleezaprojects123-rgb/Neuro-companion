// FlowerActivityVoiceTests.cs
// NeuroCompanion — Flower Activity: EditMode tests for the rose data, spoken
// requests and commands, the activity session, and walk hold/pause.
//
// Uses a fake host, so no GameObject is created and the open scene is not touched.

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower.Tests
{
    public class PinkRoseTests
    {
        private static AnswerOutcome Evaluate(string text)
        {
            return AnswerEvaluator.Evaluate(text, FlowerDefinition.CreatePinkRose());
        }

        [TestCase("rose")]
        [TestCase("A rose.")]
        [TestCase("pink rose")]
        [TestCase("It's a pink rose, Carl")]
        [TestCase("I think they are roses")]
        [TestCase("blush rose")]
        [TestCase("That looks like a lovely pink rose")]
        public void CorrectAnswers(string text)
        {
            Assert.AreEqual(AnswerOutcome.Correct, Evaluate(text));
        }

        [TestCase("daisy")]
        [TestCase("a tulip")]
        [TestCase("I think it's a sunflower")]
        [TestCase("lavender")]
        public void IncorrectAnswers(string text)
        {
            Assert.AreEqual(AnswerOutcome.Incorrect, Evaluate(text));
        }

        [TestCase("a camellia")]
        [TestCase("is it a peony")]
        [TestCase("carnations")]
        [TestCase("not a rose")]
        [TestCase("a rose or a tulip")]
        [TestCase("I rose early this morning")]
        [TestCase("my mother grew roses")]
        [TestCase("it is pink")]
        public void UnclearAnswers(string text)
        {
            Assert.AreEqual(AnswerOutcome.Unclear, Evaluate(text));
        }

        [Test]
        public void CluesDoNotRevealTheName()
        {
            FlowerDefinition rose = FlowerDefinition.CreatePinkRose();
            string spoken = AnswerEvaluator.Normalize(rose.questionLine + " " + rose.guessAcknowledgementLine + " " +
                                                      rose.hintLine + " " + rose.clarifyLine);
            StringAssert.DoesNotContain("rose", spoken);
        }

        [Test]
        public void DescriptionsDoNotMentionDaisyFeatures()
        {
            foreach (string line in ActivityLines.All(FlowerDefinition.CreatePinkRose()))
            {
                string text = line.ToLowerInvariant();
                StringAssert.DoesNotContain("daisy", text);
                StringAssert.DoesNotContain("white petals", text);
                StringAssert.DoesNotContain("yellow cent", text);
            }
        }

        [Test]
        public void LinesAvoidExistingRecordedClipPhrases()
        {
            string[] triggers =
            {
                "doing just fine", "how are you feeling", "hello there", "good to see you",
                "nurturing", "planting station", "coming along", "cherry blossoms"
            };

            foreach (string line in ActivityLines.All(FlowerDefinition.CreatePinkRose()))
                foreach (string trigger in triggers)
                    StringAssert.DoesNotContain(trigger, line.ToLowerInvariant());
        }
    }

    public class VoiceClipTests
    {
        internal static FlowerDefinition[] TourBirds()
        {
            var stops = BirdTour.Create();
            var birds = new FlowerDefinition[stops.Length];
            for (int i = 0; i < stops.Length; i++) birds[i] = stops[i].flower;
            return birds;
        }

        internal static FlowerDefinition[] TourFlowers()
        {
            var stops = FlowerTour.Create();
            var flowers = new FlowerDefinition[stops.Length];
            for (int i = 0; i < stops.Length; i++) flowers[i] = stops[i].flower;
            return flowers;
        }

        [Test]
        public void EveryLineHasAGeneratedClip()
        {
            ActivityVoiceLibrary library = ActivityVoiceLibrary.Load();

            FlowerDefinition[] tour = TourFlowers();
            foreach (string line in ActivityLines.All(tour))
            {
                AudioClip clip = library.Find(line);
                Assert.IsNotNull(clip, "No clip for: " + line);
                Assert.Greater(clip.length, 0.5f, line);
            }
            Assert.IsTrue(library.Covers(tour));
        }

        [Test]
        public void ManifestHasNoDuplicateNamesOrUnusedLines()
        {
            ActivityVoiceLibrary.Manifest manifest = ActivityVoiceLibrary.LoadManifest();
            var used = new HashSet<string>(ActivityLines.All(TourFlowers(), TourBirds()));
            var names = new HashSet<string>();

            foreach (ActivityVoiceLibrary.Line line in manifest.lines)
            {
                Assert.IsTrue(names.Add(line.name), "Duplicate " + line.name);
                Assert.IsTrue(used.Contains(line.text), "Unused " + line.name);
            }
        }
    }

    public class SpokenRequestTests
    {
        [TestCase("Carl, let's start an activity.")]
        [TestCase("Can we do an activity?")]
        [TestCase("Let's play a game.")]
        [TestCase("I want to do something.")]
        [TestCase("Carl, let's do something together.")]
        [TestCase("Karl, let's start an activity.")]
        [TestCase("Um, can we start an activity?")]
        [TestCase("Good morning Carl, can we play a game?")]
        [TestCase("Can we do some activities?")]
        public void StartsAnActivity(string text)
        {
            Assert.IsTrue(IntentMatcher.IsActivityRequest(text));
        }

        [TestCase("I don't want to do something.")]
        [TestCase("I want to do something about my garden")]
        [TestCase("Can you do something for me?")]
        [TestCase("Do something")]
        [TestCase("We used to do things together")]
        [TestCase("Let's talk about my game")]
        public void DoesNotStartAnActivity(string text)
        {
            Assert.IsFalse(IntentMatcher.IsActivityRequest(text));
        }

        [TestCase("Give me a hint.", ActivityCommand.Hint)]
        [TestCase("Help me.", ActivityCommand.Hint)]
        [TestCase("Can I have a clue, please?", ActivityCommand.Hint)]
        [TestCase("I don't know.", ActivityCommand.Hint)]
        [TestCase("Repeat the question.", ActivityCommand.Repeat)]
        [TestCase("Say that again.", ActivityCommand.Repeat)]
        [TestCase("Can you say that again, please?", ActivityCommand.Repeat)]
        [TestCase("Pardon?", ActivityCommand.Repeat)]
        [TestCase("Tell me the answer.", ActivityCommand.Answer)]
        [TestCase("What flower is it?", ActivityCommand.Answer)]
        [TestCase("Skip this.", ActivityCommand.Skip)]
        [TestCase("Skip this one, please", ActivityCommand.Skip)]
        [TestCase("Pause.", ActivityCommand.Pause)]
        [TestCase("Wait.", ActivityCommand.Pause)]
        [TestCase("Carl, wait a moment", ActivityCommand.Pause)]
        [TestCase("Continue.", ActivityCommand.Resume)]
        [TestCase("I'm ready.", ActivityCommand.Resume)]
        [TestCase("Okay, carry on", ActivityCommand.Resume)]
        [TestCase("Stop.", ActivityCommand.Stop)]
        [TestCase("That's enough.", ActivityCommand.Stop)]
        [TestCase("No more, thank you", ActivityCommand.Stop)]
        [TestCase("I don't want to do this anymore", ActivityCommand.Stop)]
        public void RecognisesCommands(string text, ActivityCommand expected)
        {
            Assert.AreEqual(expected, CommandMatcher.Match(text));
        }

        [TestCase("")]
        [TestCase("rose")]
        [TestCase("don't stop")]
        [TestCase("the bus stop near my house")]
        [TestCase("I had to wait for my daughter")]
        [TestCase("it is a lovely day")]
        public void OrdinarySpeechIsNotACommand(string text)
        {
            Assert.AreEqual(ActivityCommand.None, CommandMatcher.Match(text));
        }
    }

    internal sealed class FakeHost : IFlowerActivityHost
    {
        public bool Ready = true;
        public bool Startable = true;
        public bool WalkStarts = true;
        public readonly List<string> Said = new List<string>();
        public bool Speaking;
        public bool Walking;
        public bool Arrived;
        public bool WalkPaused;
        public bool ReturnRequested;
        public bool CameraReturning;
        public bool Framed;
        public int Walks;
        public readonly List<int> WalkTargets = new List<int>();
        public int FramedIndex = -1;
        public int Cancels;
        public int CameraRestores;

        public bool IsPatientReady => Ready;
        public bool CanBegin => Startable;
        public bool IsSpeaking => Speaking;
        public bool IsWalking => Walking;
        public bool HasArrived => Arrived;
        public bool IsCameraReturning => CameraReturning;
        public bool CameraSettling;
        public bool IsCameraSettling => CameraSettling;
        public string Last => Said.Count == 0 ? null : Said[Said.Count - 1];

        public void Say(string line) { Said.Add(line); Speaking = true; }
        public bool WalkToFlower(int index)
        {
            Walks++;
            WalkTargets.Add(index);
            Arrived = false;
            if (index == 0) Walking = WalkStarts;
            return WalkStarts && Walking;
        }
        public void SetWalkPaused(bool paused) { WalkPaused = paused; }
        public void ReturnHome() { ReturnRequested = true; WalkPaused = false; }
        public void CameraFollowCarl() { }
        public void CameraFrameFlower(int index) { Framed = true; FramedIndex = index; }
        public readonly List<TourKind> Tours = new List<TourKind>();
        public readonly List<AssistanceReport> Assistance = new List<AssistanceReport>();
        public void ReportAssistance(AssistanceReport report) { Assistance.Add(report); }
        public void SelectTour(TourKind tour) { Tours.Add(tour); }
        public void CameraRestore() { CameraRestores++; }
        public readonly List<string> Results = new List<string>();
        public void RecordResult(FlowerDefinition flower, string outcome, int incorrectAttempts, bool hintRequested)
        {
            Results.Add($"{flower.id}:{outcome}:{incorrectAttempts}:{(hintRequested ? "hint" : "nohint")}");
        }
        public void CancelImmediately() { Cancels++; Walking = false; }
    }

    public class FlowerActivitySessionTests
    {
        private const string Request = "Carl, let's start an activity.";

        private FakeHost _host;
        private FlowerDefinition _rose;
        private FlowerActivitySession _session;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            _rose = FlowerDefinition.CreatePinkRose();
            _session = new FlowerActivitySession(_host, _rose);
        }

        private void FinishSpeaking()
        {
            _host.Speaking = false;
            _session.Update();
        }

        private void GoToQuestion()
        {
            _session.HandleTranscript(Request);
            FinishSpeaking();          // starts walking
            _host.Arrived = true;
            _session.Update();         // asks
            _host.Speaking = false;
            Assert.AreEqual(ActivityPhase.Asking, _session.Phase);
        }

        private void FinishReturning()
        {
            _host.Walking = false;
            _host.Speaking = false;
            _session.Update();
        }

        [TestCase("Hi Carl, how are you?")]
        [TestCase("Stop.")]
        [TestCase("Give me a hint")]
        [TestCase("rose")]
        [TestCase("")]
        public void IdleSpeechGoesToNormalConversation(string text)
        {
            Assert.IsFalse(_session.HandleTranscript(text));
            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
            Assert.IsEmpty(_host.Said);
        }

        [Test]
        public void RequestBeforeWelcomeFinishesIsNormalConversation()
        {
            _host.Ready = false;
            Assert.IsFalse(_session.HandleTranscript(Request));
            Assert.AreEqual(0, _host.Walks);
        }

        [Test]
        public void RequestThatCannotStartIsNormalConversation()
        {
            _host.Startable = false;
            Assert.IsFalse(_session.HandleTranscript(Request));
        }

        [Test]
        public void CarlRepliesThenWalksThenAsks()
        {
            Assert.IsTrue(_session.HandleTranscript(Request));
            Assert.AreEqual(ActivityLines.Start, _host.Last);

            _session.Update();
            Assert.AreEqual(0, _host.Walks, "Walks only after the reply.");

            FinishSpeaking();
            Assert.AreEqual(1, _host.Walks);
            Assert.AreEqual(ActivityPhase.Walking, _session.Phase);

            _session.Update();
            Assert.AreEqual(1, _host.Said.Count, "No question before arriving.");

            _host.Arrived = true;
            _session.Update();
            Assert.IsTrue(_host.Framed);
            Assert.AreEqual(_rose.questionLine, _host.Last);
        }

        [Test]
        public void CorrectAnswerPraisesThenWalksHome()
        {
            GoToQuestion();

            Assert.IsTrue(_session.HandleTranscript("It's a pink rose"));
            Assert.AreEqual(_rose.correctLine, _host.Last);
            _session.Update();
            Assert.IsFalse(_host.ReturnRequested, "Waits for the praise to finish.");

            FinishSpeaking();
            Assert.AreEqual(ActivityLines.Finished, _host.Last);
            Assert.IsTrue(_host.ReturnRequested);
            Assert.AreEqual(1, _host.CameraRestores);

            FinishReturning();
            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
        }

        [Test]
        public void WrongAnswersClimbTheHelpLadder()
        {
            GoToQuestion();

            _session.HandleTranscript("daisy");
            Assert.AreEqual(_rose.guessAcknowledgementLine + " " + _rose.hintLine, _host.Last);
            Assert.AreEqual(1, _session.IncorrectAttempts);

            _session.HandleTranscript("lavender");
            Assert.AreEqual(_rose.guessAcknowledgementLine + " " + _rose.eitherOrLine, _host.Last);

            _session.HandleTranscript("tulip");
            Assert.AreEqual(_rose.guessAcknowledgementLine + " " + _rose.firstSoundLine, _host.Last);
            Assert.AreEqual(ActivityPhase.Asking, _session.Phase);

            _session.HandleTranscript("lily");
            Assert.AreEqual(_rose.revealLine, _host.Last);
            Assert.AreEqual(ActivityPhase.Feedback, _session.Phase);
        }

        [Test]
        public void CorrectAnswerAfterEitherOrIsPraised()
        {
            GoToQuestion();
            _session.HandleTranscript("daisy");
            _session.HandleTranscript("lavender");
            Assert.AreEqual(_rose.guessAcknowledgementLine + " " + _rose.eitherOrLine, _host.Last);

            _session.HandleTranscript("a rose");
            Assert.AreEqual(_rose.correctLine, _host.Last);
        }

        [TestCase("")]
        [TestCase("what a lovely day")]
        [TestCase("a camellia")]
        [TestCase("not a rose")]
        [TestCase("Give me a hint")]
        [TestCase("Say that again")]
        [TestCase("Help me")]
        public void NothingUnclearEverCounts(string text)
        {
            GoToQuestion();

            for (int i = 0; i < 4; i++) Assert.IsTrue(_session.HandleTranscript(text));

            Assert.AreEqual(0, _session.IncorrectAttempts);
            Assert.AreEqual(ActivityPhase.Asking, _session.Phase);
        }

        [Test]
        public void SilenceAndTimePassingDoNothing()
        {
            GoToQuestion();
            int said = _host.Said.Count;

            _session.HandleTranscript("   ");
            for (int i = 0; i < 10000; i++) _session.Update();

            Assert.AreEqual(said, _host.Said.Count);
            Assert.AreEqual(ActivityPhase.Asking, _session.Phase);
        }

        [Test]
        public void HintRepeatAndAnswerCommands()
        {
            GoToQuestion();

            _session.HandleTranscript("Give me a hint");
            Assert.AreEqual(_rose.hintLine, _host.Last);
            _session.HandleTranscript("Give me another hint");
            Assert.AreEqual(_rose.eitherOrLine, _host.Last);
            _session.HandleTranscript("Give me another hint");
            Assert.AreEqual(_rose.firstSoundLine, _host.Last);
            _session.HandleTranscript("Repeat the question");
            Assert.AreEqual(_rose.questionLine, _host.Last);
            _session.HandleTranscript("Tell me the answer");
            Assert.AreEqual(_rose.revealLine, _host.Last);
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [Test]
        public void PauseOnlyAcceptsResumeAndStop()
        {
            GoToQuestion();
            _session.HandleTranscript("Pause");
            Assert.IsTrue(_session.IsPaused);
            Assert.IsTrue(_host.WalkPaused);
            int said = _host.Said.Count;

            foreach (string text in new[] { "daisy", "tulip", "Give me a hint", "Skip this", "Tell me the answer", "hello" })
                Assert.IsTrue(_session.HandleTranscript(text));

            Assert.AreEqual(said, _host.Said.Count);
            Assert.AreEqual(0, _session.IncorrectAttempts);

            _session.HandleTranscript("Continue");
            Assert.IsFalse(_session.IsPaused);
            Assert.IsFalse(_host.WalkPaused);
            Assert.AreEqual(ActivityLines.ResumeAsking, _host.Last);
        }

        [Test]
        public void PauseBeforeWalkingDelaysTheWalk()
        {
            _session.HandleTranscript(Request);
            _session.HandleTranscript("wait");
            FinishSpeaking();
            Assert.AreEqual(0, _host.Walks);

            _session.HandleTranscript("I'm ready");
            FinishSpeaking();
            Assert.AreEqual(1, _host.Walks);
        }

        [Test]
        public void SpeechWhileWalkingIsNeverAnAnswer()
        {
            _session.HandleTranscript(Request);
            FinishSpeaking();

            int said = _host.Said.Count;
            foreach (string text in new[] { "daisy", "uh", "the bus is late", "Give me a hint" })
                Assert.IsTrue(_session.HandleTranscript(text));

            Assert.AreEqual(said, _host.Said.Count, "Carl stays quiet while walking.");
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [Test]
        public void StopAndPauseStillWorkWhileWalking()
        {
            _session.HandleTranscript(Request);
            FinishSpeaking();

            _session.HandleTranscript("wait");
            Assert.AreEqual(ActivityLines.Pause, _host.Last);
            _session.HandleTranscript("stop");
            Assert.AreEqual(ActivityLines.Stop, _host.Last);
            Assert.IsTrue(_host.ReturnRequested);
        }

        [TestCase("uh")]
        [TestCase("hmm")]
        [TestCase("um uh")]
        public void SoundsWithoutWordsGetNoReply(string text)
        {
            GoToQuestion();
            int said = _host.Said.Count;

            Assert.IsTrue(_session.HandleTranscript(text));

            Assert.AreEqual(said, _host.Said.Count);
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [TestCase("a camellia")]
        [TestCase("a rose or a tulip")]
        [TestCase("not a rose")]
        public void UnclearFlowerAnswersAreGentlyAskedAgain(string text)
        {
            GoToQuestion();

            _session.HandleTranscript(text);

            Assert.AreEqual(_rose.clarifyLine, _host.Last);
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void StopWorksAtAnyPointAndRestoresConversation(bool arrived, bool paused)
        {
            if (arrived) GoToQuestion();
            else
            {
                _session.HandleTranscript(Request);
                FinishSpeaking();
            }
            if (paused) _session.HandleTranscript("pause");

            Assert.IsTrue(_session.HandleTranscript("That's enough"));

            Assert.AreEqual(ActivityLines.Stop, _host.Last);
            Assert.IsTrue(_host.ReturnRequested);
            Assert.IsFalse(_host.WalkPaused);
            Assert.IsFalse(_session.OwnsConversation);
            Assert.IsFalse(_session.HandleTranscript("How are you?"), "Normal chat returns at once.");

            FinishReturning();
            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
        }

        [Test]
        public void SkipWalksHomeWithoutCounting()
        {
            GoToQuestion();
            _session.HandleTranscript("Skip this");

            Assert.AreEqual(ActivityLines.Skip, _host.Last);
            Assert.IsTrue(_host.ReturnRequested);
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [Test]
        public void ReturnFinishesOnlyWhenCarlAndCameraAreBack()
        {
            GoToQuestion();
            _session.HandleTranscript("stop");
            _host.CameraReturning = true;
            FinishReturning();
            Assert.AreEqual(ActivityPhase.Returning, _session.Phase);

            _host.CameraReturning = false;
            _session.Update();
            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
        }

        [Test]
        public void AnotherActivityCanFollow()
        {
            GoToQuestion();
            _session.HandleTranscript("stop");
            FinishReturning();
            _host.Arrived = false;

            GoToQuestion();
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [Test]
        public void ExitFromPatientModeCancels()
        {
            GoToQuestion();
            _host.Ready = false;

            _session.Update();

            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
            Assert.AreEqual(1, _host.Cancels);
            Assert.IsFalse(_session.HandleTranscript("stop"));
        }

        [Test]
        public void LostWalkCancels()
        {
            GoToQuestion();
            _host.Walking = false;

            _session.Update();

            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
            Assert.AreEqual(1, _host.Cancels);
        }

        [Test]
        public void WalkThatWillNotStartCancels()
        {
            _host.WalkStarts = false;
            _session.HandleTranscript(Request);

            FinishSpeaking();

            Assert.AreEqual(ActivityPhase.Inactive, _session.Phase);
            Assert.AreEqual(1, _host.Cancels);
        }
    }

    public class WalkHoldAndPauseTests
    {
        private FakeCarl _carl;
        private CarlWalkSession _walk;
        private Vector3 _home;

        [SetUp]
        public void SetUp()
        {
            _carl = new FakeCarl();
            _walk = new CarlWalkSession();
            _home = _carl.Position;
            WalkRoute route = WalkRoute.CreateBlushRose();
            route.holdAtFlower = true;
            Assert.IsTrue(_walk.TryStart(_carl, route, out string reason), reason);
        }

        private void Tick(int count, float step = 0.05f)
        {
            for (int i = 0; i < count && _walk.IsActive; i++) _walk.Tick(step);
        }

        [Test]
        public void HoldsAtTheFlowerWithNoTimeLimitUntilAskedToReturn()
        {
            Tick(600);
            Assert.AreEqual(WalkPhase.WaitingAtFlower, _walk.Phase);

            Tick(2000, 10f);
            Assert.AreEqual(WalkPhase.WaitingAtFlower, _walk.Phase);

            _walk.RequestReturn();
            Tick(600);
            Assert.IsFalse(_walk.IsActive);
            Assert.IsTrue(_walk.PoseRestored);
            Assert.AreEqual(_home, _carl.Position);
        }

        [Test]
        public void PauseFreezesCarlWithNoTimeLimit()
        {
            Tick(60);
            Vector3 where = _carl.Position;
            Assert.IsTrue(_walk.SetPaused(true));

            Tick(2000, 10f);

            Assert.IsTrue(_walk.IsActive);
            Assert.AreEqual(where, _carl.Position);
            _walk.SetPaused(false);
            Tick(1);
            Assert.AreNotEqual(where, _carl.Position);
        }

        [Test]
        public void ReturnRequestReleasesAPause()
        {
            Tick(60);
            _walk.SetPaused(true);

            _walk.RequestReturn();
            Assert.IsFalse(_walk.IsPaused);
            Tick(600);

            Assert.AreEqual(_home, _carl.Position);
        }

        [Test]
        public void ExitWhilePausedStillReleasesWithoutMovingCarl()
        {
            Tick(60);
            _walk.SetPaused(true);
            Vector3 where = _carl.Position;
            _carl.Idle = false;

            Tick(1);

            Assert.IsFalse(_walk.IsActive);
            Assert.IsFalse(_walk.PoseRestored);
            Assert.AreEqual(where, _carl.Position);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }
    }
}
