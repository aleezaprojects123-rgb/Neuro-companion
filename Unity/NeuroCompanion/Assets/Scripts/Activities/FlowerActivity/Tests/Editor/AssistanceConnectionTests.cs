// AssistanceConnectionTests.cs
// NeuroCompanion — EditMode tests for connecting the activity to the AS01-AS10 runtime.
// Uses a fake host; no network, GameObject or scene is involved.

using NUnit.Framework;

namespace NeuroCompanion.Activities.Flower.Tests
{
    public class AssistanceConnectionTests
    {
        private FakeHost _host;
        private FlowerActivitySession _session;
        private FlowerDefinition _rose;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            _session = new FlowerActivitySession(_host, VoiceClipTests.TourFlowers(), VoiceClipTests.TourBirds());
            _rose = FlowerDefinition.CreatePinkRose();
            _session.HandleTranscript("Let's look at the flowers");
            _host.Speaking = false;
            _session.Update();
            _host.Arrived = true;
            _session.Update();
            _host.Speaking = false;
            Assert.IsTrue(_session.AwaitingAnswer);
        }

        [Test]
        public void PatientRequestsAreReportedWithCounts()
        {
            _session.HandleTranscript("tulip");                 // one wrong answer
            _session.HandleTranscript("give me a hint");
            _session.HandleTranscript("say that again");
            _session.HandleTranscript("wait");

            Assert.AreEqual(3, _host.Assistance.Count);
            AssistanceReport help = _host.Assistance[0];
            Assert.AreEqual(AssistanceTrigger.HelpRequested, help.Trigger);
            Assert.AreEqual("pink_rose", help.SubjectId);
            Assert.AreEqual(TourKind.Flowers, help.Tour);
            Assert.AreEqual(1, help.Step);
            Assert.AreEqual(4, help.TotalSteps);
            Assert.AreEqual(1, help.StepErrors);
            Assert.AreEqual(1, help.ConsecutiveErrors);
            Assert.AreEqual(1, help.SessionErrors);
            Assert.AreEqual(AssistanceTrigger.RepeatRequested, _host.Assistance[1].Trigger);
            Assert.AreEqual(AssistanceTrigger.PauseRequested, _host.Assistance[2].Trigger);
        }

        [TestCase("AS01_REPEAT_INSTRUCTION")]
        [TestCase("AS06_SLOWER_SPEECH")]
        public void RepeatStrategiesAskAgainSlowlyAndCalmly(string strategy)
        {
            Assert.IsNotNull(_session.ApplyAssistance(strategy, _session.QuestionId));
            Assert.AreEqual(ActivityLines.SlowRepeatFlower, _host.Last);
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [Test]
        public void SimplifyStrategyAsksEitherOr()
        {
            Assert.IsNotNull(_session.ApplyAssistance("AS02_SIMPLIFY_INSTRUCTION", _session.QuestionId));
            Assert.AreEqual(_rose.eitherOrLine, _host.Last);
            Assert.AreEqual(0, _session.IncorrectAttempts);
        }

        [Test]
        public void BirdToursUseTheBirdVersionOfTheSlowRepeat()
        {
            var host = new FakeHost();
            var session = new FlowerActivitySession(host, VoiceClipTests.TourFlowers(), VoiceClipTests.TourBirds());
            session.HandleTranscript("Let's look at the birds");
            host.Speaking = false;
            session.Update();
            host.Arrived = true;
            session.Update();

            session.ApplyAssistance("AS01_REPEAT_INSTRUCTION", session.QuestionId);
            Assert.AreEqual(ActivityLines.SlowRepeatBird, host.Last);
        }

        [TestCase("AS04_VISUAL_HINT")]
        [TestCase("AS09_VERBAL_EXPLANATION")]
        [TestCase("AS05_DEMONSTRATION")]
        public void ClueStrategiesGiveTheClueAndAreScoredAsHelped(string strategy)
        {
            Assert.IsNotNull(_session.ApplyAssistance(strategy, _session.QuestionId));
            Assert.AreEqual(_rose.hintLine, _host.Last);

            _session.HandleTranscript("a rose");
            CollectionAssert.AreEqual(new[] { "pink_rose:correct:0:hint" }, _host.Results);
        }

        [Test]
        public void ABreakIsOnlyOffered()
        {
            Assert.IsNotNull(_session.ApplyAssistance("AS08_BREAK_PAUSE", _session.QuestionId));
            Assert.AreEqual(ActivityLines.OfferRest, _host.Last);
            Assert.IsFalse(_session.IsPaused, "A break is never forced.");
        }

        [TestCase("AS07_ADDITIONAL_RESPONSE_TIME")]
        [TestCase("AS10_INDEPENDENT_COMPLETION")]
        [TestCase("")]
        [TestCase(null)]
        public void WaitingStrategiesSayNothing(string strategy)
        {
            int said = _host.Said.Count;
            Assert.IsNull(_session.ApplyAssistance(strategy, _session.QuestionId));
            Assert.AreEqual(said, _host.Said.Count);
        }

        [Test]
        public void LateDecisionsAreIgnored()
        {
            int oldQuestion = _session.QuestionId;
            _session.HandleTranscript("a rose");                // answered; Carl moves on
            int said = _host.Said.Count;

            Assert.IsNull(_session.ApplyAssistance("AS01_REPEAT_INSTRUCTION", oldQuestion));
            Assert.AreEqual(said, _host.Said.Count);
        }

        [Test]
        public void NoHelpWhilePaused()
        {
            _session.HandleTranscript("pause");
            Assert.IsNull(_session.ApplyAssistance("AS04_VISUAL_HINT", _session.QuestionId));
        }

        [Test]
        public void EveryNewQuestionHasANewId()
        {
            int first = _session.QuestionId;
            _session.HandleTranscript("a rose");
            _host.Speaking = false;
            _session.Update();                                  // walks to the lavender
            _host.Speaking = false;
            _host.Arrived = true;
            _session.Update();

            Assert.AreNotEqual(first, _session.QuestionId);
            Assert.IsTrue(_session.AwaitingAnswer);
        }
    }
}
