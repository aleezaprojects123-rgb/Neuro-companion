// CarlActivityMovementTests.cs
// NeuroCompanion — Flower Activity, Step 2: EditMode tests for route and ownership rules
//
// Uses a fake Carl, so no GameObject is created and the open scene is not touched.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower.Tests
{
    internal sealed class FakeCarl : ICarlWalkSubject
    {
        private Vector3 _position = new Vector3(3.60f, 0.057f, -26.20f); // includes idle sway
        private Quaternion _rotation = Quaternion.Euler(0f, 203.5f, 0f);
        private Quaternion _mesh = Quaternion.Euler(1.2f, -2.1f, 0f);
        private bool _welcomeEnabled = true;

        public bool CarlExists = true;
        public bool WelcomeExists = true;
        public bool MeshExists = true;
        public bool Active = true;
        public bool Idle = true;
        public int PoseWrites;
        public int EnabledWrites;

        public bool HasCarl => CarlExists;
        public bool HasWelcome => WelcomeExists;
        public bool HasMesh => MeshExists;
        public bool IsActiveInScene => CarlExists && Active;
        public bool IsWelcomeIdle => WelcomeExists && Idle;

        public bool WelcomeEnabled
        {
            get { Require(WelcomeExists); return _welcomeEnabled; }
            set { Require(WelcomeExists); _welcomeEnabled = value; EnabledWrites++; }
        }

        public Vector3 Position { get { Require(CarlExists); return _position; } }
        public Quaternion Rotation { get { Require(CarlExists); return _rotation; } }

        public Quaternion MeshLocalRotation
        {
            get { Require(MeshExists); return _mesh; }
            set { Require(MeshExists); _mesh = value; }
        }

        public void SetPose(Vector3 position, Quaternion rotation)
        {
            Require(CarlExists);
            _position = position;
            _rotation = rotation;
            PoseWrites++;
        }

        /// <summary>Simulates another system moving Carl.</summary>
        public void MoveExternally(Vector3 position, float yaw)
        {
            _position = position;
            _rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // Touching a removed object would throw in Unity too.
        private static void Require(bool exists)
        {
            if (!exists) throw new InvalidOperationException("Accessed a missing object.");
        }
    }

    public class WalkRouteTests
    {
        [Test]
        public void BlushRoseRouteUsesApprovedPoints()
        {
            WalkRoute route = WalkRoute.CreateBlushRose();

            Assert.AreEqual(new Vector3(3.60f, 0.05f, -26.20f), route.homePosition);
            Assert.AreEqual(new Vector3(5.13f, 0.05f, -15.63f), route.stopPosition);
            Assert.AreEqual(203.5f, route.homeYaw);
            Assert.AreEqual(315f, route.flowerYaw);
            Assert.AreEqual(1.2f, route.walkSpeed);
            Assert.IsTrue(route.IsValid(out _));
        }

        [Test]
        public void DistancesAndHeadingsMatchTheInspection()
        {
            WalkRoute route = WalkRoute.CreateBlushRose();
            var rose = new Vector3(3.5f, 0.01f, -14f);

            Assert.AreEqual(10.68f, route.Distance, 0.01f);
            Assert.AreEqual(8.2f, WalkRoute.YawTowards(route.homePosition, route.stopPosition), 0.1f);
            Assert.AreEqual(188.2f, WalkRoute.YawTowards(route.stopPosition, route.homePosition), 0.1f);
            Assert.AreEqual(route.flowerYaw, WalkRoute.YawTowards(route.stopPosition, rose), 0.5f);
            Assert.AreEqual(2.31f, WalkRoute.HorizontalDistance(route.stopPosition, rose), 0.01f);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void InvalidSpeedsAreRejected(float speed)
        {
            WalkRoute walking = WalkRoute.CreateBlushRose();
            walking.walkSpeed = speed;
            WalkRoute turning = WalkRoute.CreateBlushRose();
            turning.turnSpeed = speed;

            Assert.IsFalse(walking.IsValid(out _));
            Assert.IsFalse(turning.IsValid(out _));
        }

        [Test]
        public void NegativeWaitAndNonFinitePointsAreRejected()
        {
            WalkRoute waiting = WalkRoute.CreateBlushRose();
            waiting.waitSeconds = -1f;
            WalkRoute point = WalkRoute.CreateBlushRose();
            point.stopPosition = new Vector3(float.PositiveInfinity, 0f, 0f);

            Assert.IsFalse(waiting.IsValid(out _));
            Assert.IsFalse(point.IsValid(out _));
        }
    }

    public class CarlWalkSessionTests
    {
        private const float Step = 0.05f;

        private FakeCarl _carl;
        private WalkRoute _route;
        private CarlWalkSession _session;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private Quaternion _startMesh;
        private int _endings;

        [SetUp]
        public void SetUp()
        {
            _carl = new FakeCarl();
            _route = WalkRoute.CreateBlushRose();
            _session = new CarlWalkSession();
            _endings = 0;
            _session.Ended += (reason, restored) => _endings++;
            _startPosition = _carl.Position;
            _startRotation = _carl.Rotation;
            _startMesh = _carl.MeshLocalRotation;
        }

        private void Start()
        {
            Assert.IsTrue(_session.TryStart(_carl, _route, out string reason), reason);
        }

        private void TickUntil(WalkPhase phase)
        {
            for (int i = 0; i < 5000 && _session.IsActive && _session.Phase != phase; i++)
                _session.Tick(Step);
            Assert.AreEqual(phase, _session.Phase);
        }

        private void TickToEnd()
        {
            for (int i = 0; i < 5000 && _session.IsActive; i++)
                _session.Tick(Step);
            Assert.IsFalse(_session.IsActive, "Walk did not end.");
        }

        private void AssertFullyRestored()
        {
            Assert.IsFalse(_session.IsActive);
            Assert.AreEqual(WalkPhase.Idle, _session.Phase);
            Assert.IsTrue(_session.PoseRestored);
            Assert.AreEqual(_startPosition, _carl.Position);
            Assert.AreEqual(_startRotation, _carl.Rotation);
            Assert.AreEqual(_startMesh, _carl.MeshLocalRotation);
            Assert.IsTrue(_carl.WelcomeEnabled);
            Assert.AreEqual(1, _endings);
        }

        private void AssertReleasedWithoutMoving(Vector3 expected, int writesBefore)
        {
            Assert.IsFalse(_session.IsActive);
            Assert.IsFalse(_session.PoseRestored);
            Assert.AreEqual(expected, _carl.Position);
            Assert.AreEqual(writesBefore, _carl.PoseWrites);
            Assert.AreEqual(1, _endings);
        }

        private void AssertRefused(ICarlWalkSubject subject, WalkRoute route)
        {
            Assert.IsFalse(_session.TryStart(subject, route, out string reason));
            Assert.IsNotEmpty(reason);
            Assert.IsFalse(_session.IsActive);
            Assert.AreEqual(0, _carl.PoseWrites);
            Assert.AreEqual(0, _carl.EnabledWrites);
        }

        // ---- Start eligibility and missing references ----

        [Test]
        public void CanStartChecksWithoutChangingAnything()
        {
            Assert.IsTrue(CarlWalkSession.CanStart(_carl, _route, out _));
            Assert.AreEqual(0, _carl.PoseWrites);
            Assert.AreEqual(0, _carl.EnabledWrites);
        }

        [Test]
        public void RefusesWhenNotIdle()
        {
            _carl.Idle = false;
            AssertRefused(_carl, _route);
        }

        [Test]
        public void RefusesWhenWelcomeAlreadyDisabled()
        {
            _carl.WelcomeEnabled = false;
            _carl.EnabledWrites = 0;

            AssertRefused(_carl, _route);
            Assert.IsFalse(_carl.WelcomeEnabled);
        }

        [Test]
        public void RefusesWhenAwayFromHome()
        {
            _carl.MoveExternally(new Vector3(14.5f, 0.05f, -7f), 203.5f);
            AssertRefused(_carl, _route);
        }

        [Test]
        public void RefusesWhenFacingTheWrongWay()
        {
            _carl.MoveExternally(_startPosition, 20f);
            AssertRefused(_carl, _route);
        }

        [Test]
        public void RefusesWhenInactive()
        {
            _carl.Active = false;
            AssertRefused(_carl, _route);
        }

        [Test]
        public void RefusesMissingCarl()
        {
            _carl.CarlExists = false;
            AssertRefused(_carl, _route);
        }

        [Test]
        public void RefusesMissingWelcomeController()
        {
            _carl.WelcomeExists = false;
            AssertRefused(_carl, _route);
        }

        [Test]
        public void RefusesMissingMesh()
        {
            _carl.MeshExists = false;
            AssertRefused(_carl, _route);
        }

        [Test]
        public void RefusesNullSubjectOrRoute()
        {
            AssertRefused(null, _route);
            AssertRefused(_carl, null);
        }

        [Test]
        public void MoverRefusesWithoutAWelcomeController()
        {
            Assert.IsFalse(CarlActivityMover.CanStart(null, _route, out string reason));
            Assert.IsNotEmpty(reason);
        }

        // ---- Ownership ----

        [Test]
        public void StartingTakesOwnership()
        {
            Start();

            Assert.IsTrue(_session.IsActive);
            Assert.AreEqual(WalkPhase.TurningToFlower, _session.Phase);
            Assert.IsFalse(_carl.WelcomeEnabled);
            Assert.AreEqual(Quaternion.identity, _carl.MeshLocalRotation);
            Assert.AreEqual(_startPosition, _carl.Position);
        }

        [Test]
        public void SecondStartIsRefusedAndKeepsTheOriginalRecord()
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);

            Assert.IsFalse(_session.TryStart(_carl, _route, out string reason));
            Assert.IsNotEmpty(reason);

            TickToEnd();
            AssertFullyRestored();
        }

        [Test]
        public void ASecondSessionCannotTakeCarl()
        {
            Start();
            var other = new CarlWalkSession();

            Assert.IsFalse(other.TryStart(_carl, _route, out _));
            Assert.IsFalse(other.IsActive);
        }

        // ---- Normal walk ----

        [Test]
        public void NormalWalkVisitsEveryPhaseInOrder()
        {
            Start();
            var phases = new List<WalkPhase> { _session.Phase };

            for (int i = 0; i < 5000 && _session.IsActive; i++)
            {
                _session.Tick(Step);
                if (phases[phases.Count - 1] != _session.Phase) phases.Add(_session.Phase);
            }

            CollectionAssert.AreEqual(new[]
            {
                WalkPhase.TurningToFlower, WalkPhase.WalkingToFlower, WalkPhase.FacingFlower,
                WalkPhase.WaitingAtFlower, WalkPhase.TurningHome, WalkPhase.WalkingHome,
                WalkPhase.FacingHome, WalkPhase.Idle
            }, phases);
        }

        [Test]
        public void StopsAtTheFlowerAndFacesIt()
        {
            Start();
            TickUntil(WalkPhase.WaitingAtFlower);

            Assert.AreEqual(_route.stopPosition, _carl.Position);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 315f, 0f), _carl.Rotation), 0.2f);
            Assert.IsFalse(_carl.WelcomeEnabled);
        }

        [Test]
        public void WaitsBeforeReturning()
        {
            Start();
            TickUntil(WalkPhase.WaitingAtFlower);

            _session.Tick(_route.waitSeconds - 0.1f);
            Assert.AreEqual(WalkPhase.WaitingAtFlower, _session.Phase);

            _session.Tick(0.2f);
            Assert.AreEqual(WalkPhase.TurningHome, _session.Phase);
        }

        [Test]
        public void MovementIsSmoothAndWithinSpeedLimits()
        {
            Start();

            while (_session.IsActive)
            {
                Vector3 before = _carl.Position;
                float yawBefore = _carl.Rotation.eulerAngles.y;
                _session.Tick(Step);

                Assert.LessOrEqual(WalkRoute.HorizontalDistance(before, _carl.Position),
                    _route.walkSpeed * Step + 0.001f);
                Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(yawBefore, _carl.Rotation.eulerAngles.y)),
                    _route.turnSpeed * Step + 0.5f);
            }
        }

        [Test]
        public void NormalReturnRestoresEverythingExactly()
        {
            Start();
            TickToEnd();
            AssertFullyRestored();
        }

        [Test]
        public void NothingMovesAfterTheWalkEnds()
        {
            Start();
            TickToEnd();
            int writes = _carl.PoseWrites;

            _session.Tick(Step);
            _session.Interrupt("again");
            Assert.IsFalse(_session.RequestReturn());

            Assert.AreEqual(writes, _carl.PoseWrites);
            Assert.AreEqual(1, _endings);
        }

        [Test]
        public void ASessionCanBeUsedAgain()
        {
            Start();
            TickToEnd();
            Start();
            TickToEnd();

            Assert.IsTrue(_session.PoseRestored);
            Assert.AreEqual(_startPosition, _carl.Position);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void BadTimeStepsDoNothing(float deltaTime)
        {
            Start();
            _session.Tick(deltaTime);

            Assert.AreEqual(0, _carl.PoseWrites);
            Assert.IsTrue(_session.IsActive);
        }

        // ---- Cancellation ----

        [TestCase(WalkPhase.TurningToFlower)]
        [TestCase(WalkPhase.WalkingToFlower)]
        [TestCase(WalkPhase.FacingFlower)]
        [TestCase(WalkPhase.WaitingAtFlower)]
        [TestCase(WalkPhase.WalkingHome)]
        public void ReturnRequestWalksHomeFromAnyPoint(WalkPhase phase)
        {
            Start();
            TickUntil(phase);
            _session.Tick(Step);
            Vector3 before = _carl.Position;

            Assert.IsTrue(_session.RequestReturn());
            Assert.AreEqual(before, _carl.Position, "A return request must not teleport Carl.");

            TickToEnd();
            AssertFullyRestored();
        }

        [Test]
        public void ReturnRequestWithoutAWalkIsIgnored()
        {
            Assert.IsFalse(_session.RequestReturn());
            Assert.AreEqual(0, _carl.PoseWrites);
        }

        [Test]
        public void InterruptWhileOwnedSendsCarlHome()
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);
            _session.Tick(Step);

            _session.Interrupt("test");

            AssertFullyRestored();
        }

        // ---- Exit from Patient Mode and other systems ----

        [TestCase(true)]
        [TestCase(false)]
        public void PatientModeExitNeverRestoresTheOldPose(bool detectedByTick)
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);

            // What ResetToResting does: changes state and moves Carl to the first waypoint.
            var reset = new Vector3(14.5f, 0.05f, -7f);
            _carl.Idle = false;
            _carl.MoveExternally(reset, 206f);
            _carl.Active = false;
            int writes = _carl.PoseWrites;

            if (detectedByTick) _session.Tick(Step);
            else _session.Interrupt("disabled");

            AssertReleasedWithoutMoving(reset, writes);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }

        [Test]
        public void StateChangeAloneStopsMovement()
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);
            _session.Tick(Step);
            Vector3 where = _carl.Position;
            int writes = _carl.PoseWrites;
            _carl.Idle = false;

            _session.Tick(Step);

            AssertReleasedWithoutMoving(where, writes);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExternalMoveIsNeverOverwritten(bool detectedByTick)
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);
            var elsewhere = new Vector3(1f, 0.05f, 1f);
            _carl.MoveExternally(elsewhere, 0f);
            int writes = _carl.PoseWrites;

            if (detectedByTick) _session.Tick(Step);
            else _session.Interrupt("test");

            AssertReleasedWithoutMoving(elsewhere, writes);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }

        [Test]
        public void ReEnabledWelcomeControllerTakesPriority()
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);
            _session.Tick(Step);
            Vector3 where = _carl.Position;
            int writes = _carl.PoseWrites;
            _carl.WelcomeEnabled = true;

            _session.Tick(Step);

            AssertReleasedWithoutMoving(where, writes);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }

        // ---- Interruptions and cleanup ----

        [Test]
        public void DeactivationWhileIdleSendsCarlHome()
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);
            _session.Tick(Step);
            _carl.Active = false;

            _session.Tick(Step);

            AssertFullyRestored();
        }

        [Test]
        public void RemovedWelcomeControllerStopsWithoutMoving()
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);
            _session.Tick(Step);
            Vector3 where = _carl.Position;
            int writes = _carl.PoseWrites;
            _carl.WelcomeExists = false;

            _session.Tick(Step);

            AssertReleasedWithoutMoving(where, writes);
        }

        [Test]
        public void RemovedCarlStillReleasesTheWelcomeController()
        {
            Start();
            _carl.CarlExists = false;

            _session.Tick(Step);

            Assert.IsFalse(_session.IsActive);
            Assert.IsFalse(_session.PoseRestored);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }

        [Test]
        public void RemovedMeshStillRestoresPoseAndWelcome()
        {
            Start();
            TickUntil(WalkPhase.WalkingToFlower);
            _carl.MeshExists = false;

            _session.Tick(Step);

            Assert.IsFalse(_session.IsActive);
            Assert.IsTrue(_session.PoseRestored);
            Assert.AreEqual(_startPosition, _carl.Position);
            Assert.IsTrue(_carl.WelcomeEnabled);
        }

        [Test]
        public void AnOverlongWalkIsEndedAndRestored()
        {
            Start();
            TickUntil(WalkPhase.WaitingAtFlower);
            _route.waitSeconds = 100000f;

            for (int i = 0; i < 1000 && _session.IsActive; i++) _session.Tick(1f);

            AssertFullyRestored();
        }
    }
}
