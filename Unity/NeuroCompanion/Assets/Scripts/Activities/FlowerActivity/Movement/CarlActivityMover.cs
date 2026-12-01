// CarlActivityMover.cs
// NeuroCompanion — Flower Activity, Step 2: temporary movement ownership of Carl
//
// Carl's existing CarlGardenWelcomeController writes his transform every frame.
// To move him, this code disables that controller, walks him out and back, and
// then hands him over again. The existing controller is never edited.
//
//   CarlWalkSession   — ownership, movement and release rules (testable, no scene)
//   CarlActivityMover — thin runtime component connecting the session to Carl

using System;
using NeuroCompanion.Carl;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    public enum WalkPhase
    {
        Idle,
        TurningToFlower,
        WalkingToFlower,
        FacingFlower,
        WaitingAtFlower,
        TurningHome,
        WalkingHome,
        FacingHome
    }

    /// <summary>What a walk session may read and change. Implemented for Carl and for tests.</summary>
    public interface ICarlWalkSubject
    {
        bool HasCarl { get; }
        bool HasWelcome { get; }
        bool HasMesh { get; }
        bool IsActiveInScene { get; }

        /// <summary>True only while the welcome controller is in IdleWaiting.</summary>
        bool IsWelcomeIdle { get; }

        bool WelcomeEnabled { get; set; }
        Vector3 Position { get; }
        Quaternion Rotation { get; }
        Quaternion MeshLocalRotation { get; set; }
        void SetPose(Vector3 position, Quaternion rotation);
    }

    /// <summary>
    /// One out-and-back walk. Every way of ending goes through <see cref="Release"/>.
    /// </summary>
    public class CarlWalkSession
    {
        public const float HomePositionTolerance = 0.1f;
        public const float HomeYawTolerance = 10f;

        // A larger difference from what this session last wrote means something else moved Carl.
        private const float MovedPositionTolerance = 0.001f;
        private const float MovedRotationTolerance = 0.5f;
        private const float ArrivalTolerance = 0.0001f;
        private const float MinimumTimeLimit = 60f;

        private ICarlWalkSubject _subject;
        private WalkRoute _route;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Quaternion _homeMeshRotation;
        private bool _welcomeWasEnabled;

        private Vector3 _groundPosition; // position without the walking hop
        private Quaternion _facing;      // rotation without the walking waddle
        private Vector3 _lastWrittenPosition;
        private Quaternion _lastWrittenRotation;

        private float _walkTimer;
        private float _waitTimer;
        private float _elapsed;
        private float _timeLimit;

        public bool IsActive { get; private set; }
        public WalkPhase Phase { get; private set; } = WalkPhase.Idle;

        /// <summary>While paused Carl stays still. Safety checks continue.</summary>
        public bool IsPaused { get; private set; }

        /// <summary>Pauses or resumes the walk. False if no walk is active.</summary>
        public bool SetPaused(bool paused)
        {
            if (!IsActive) return false;
            IsPaused = paused;
            return true;
        }

        /// <summary>Why the last walk ended. Empty before any walk has ended.</summary>
        public string EndReason { get; private set; } = string.Empty;

        /// <summary>Whether the last release put Carl back at his recorded pose.</summary>
        public bool PoseRestored { get; private set; }

        /// <summary>Raised once per walk, after release.</summary>
        public event Action<string, bool> Ended;

        /// <summary>Checks every start condition without changing anything.</summary>
        public static bool CanStart(ICarlWalkSubject subject, WalkRoute route, out string reason)
        {
            if (subject == null) reason = "Carl was not provided.";
            else if (route == null) reason = "No walking route was provided.";
            else if (!route.IsValid(out string routeProblem)) reason = routeProblem;
            else if (!subject.HasCarl) reason = "Carl's transform is missing.";
            else if (!subject.HasWelcome) reason = "Carl's welcome controller is missing, so his state cannot be verified.";
            else if (!subject.HasMesh) reason = "Carl's body mesh transform is missing.";
            else if (!subject.IsActiveInScene) reason = "Carl is not active in the scene.";
            else if (!subject.IsWelcomeIdle) reason = "Carl has not finished his greeting (he is not in IdleWaiting).";
            else if (!subject.WelcomeEnabled) reason = "The welcome controller is already disabled, so something else may be controlling Carl.";
            else if (WalkRoute.HorizontalDistance(subject.Position, route.homePosition) > HomePositionTolerance ||
                     Mathf.Abs(subject.Position.y - route.homePosition.y) > HomePositionTolerance)
                reason = $"Carl is not at the home position (he is at {subject.Position:F2}).";
            else if (Mathf.Abs(Mathf.DeltaAngle(subject.Rotation.eulerAngles.y, route.homeYaw)) > HomeYawTolerance)
                reason = $"Carl is not facing the home direction (heading {subject.Rotation.eulerAngles.y:F1}).";
            else reason = string.Empty;

            return reason.Length == 0;
        }

        /// <summary>Records Carl's state and takes ownership of his movement.</summary>
        public bool TryStart(ICarlWalkSubject subject, WalkRoute route, out string reason)
        {
            if (IsActive)
            {
                reason = "A walk is already active.";
                return false;
            }
            if (!CanStart(subject, route, out reason)) return false;

            // Record everything before changing anything.
            _subject = subject;
            _route = route;
            _homePosition = subject.Position;
            _homeRotation = subject.Rotation;
            _homeMeshRotation = subject.MeshLocalRotation;
            _welcomeWasEnabled = subject.WelcomeEnabled;

            _groundPosition = _homePosition;
            _facing = _homeRotation;
            _lastWrittenPosition = _homePosition;
            _lastWrittenRotation = _homeRotation;

            _walkTimer = 0f;
            _waitTimer = 0f;
            _elapsed = 0f;
            _timeLimit = Mathf.Max(MinimumTimeLimit, route.EstimatedSeconds * 3f);

            EndReason = string.Empty;
            PoseRestored = false;
            IsActive = true;
            IsPaused = false;
            Phase = WalkPhase.TurningToFlower;

            subject.WelcomeEnabled = false;
            subject.MeshLocalRotation = Quaternion.identity; // clear the idle head sway
            return true;
        }

        /// <summary>Asks Carl to walk home from wherever he is. False if no walk is active.</summary>
        public bool RequestReturn()
        {
            if (!IsActive) return false;
            IsPaused = false;

            if (Phase == WalkPhase.TurningHome || Phase == WalkPhase.WalkingHome || Phase == WalkPhase.FacingHome)
                return true;

            BeginReturn();
            return true;
        }

        /// <summary>Ends the walk immediately. Carl is only repositioned if that is safe.</summary>
        public void Interrupt(string reason)
        {
            Release(reason);
        }

        public void Tick(float deltaTime)
        {
            if (!IsActive) return;

            string problem = FindInterruption();
            if (problem != null)
            {
                Release(problem);
                return;
            }

            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime <= 0f) return;

            // No time limit applies while the patient has paused or is at the flower.
            if (IsPaused || (Phase == WalkPhase.WaitingAtFlower && _route.holdAtFlower)) return;

            _elapsed += deltaTime;
            if (_elapsed > _timeLimit)
            {
                Release("The walk exceeded its time limit.");
                return;
            }

            switch (Phase)
            {
                case WalkPhase.TurningToFlower:
                    if (Turn(Heading(WalkRoute.YawTowards(_groundPosition, _route.stopPosition)), deltaTime))
                        BeginWalk(WalkPhase.WalkingToFlower);
                    break;

                case WalkPhase.WalkingToFlower:
                    if (Walk(_route.stopPosition, deltaTime))
                        Phase = WalkPhase.FacingFlower;
                    break;

                case WalkPhase.FacingFlower:
                    if (Turn(Heading(_route.flowerYaw), deltaTime))
                    {
                        _waitTimer = 0f;
                        Phase = WalkPhase.WaitingAtFlower;
                    }
                    break;

                case WalkPhase.WaitingAtFlower:
                    _waitTimer += deltaTime;
                    if (_waitTimer >= _route.waitSeconds)
                        BeginReturn();
                    break;

                case WalkPhase.TurningHome:
                    if (Turn(Heading(WalkRoute.YawTowards(_groundPosition, _homePosition)), deltaTime))
                        BeginWalk(WalkPhase.WalkingHome);
                    break;

                case WalkPhase.WalkingHome:
                    if (Walk(_homePosition, deltaTime))
                        Phase = WalkPhase.FacingHome;
                    break;

                case WalkPhase.FacingHome:
                    if (Turn(_homeRotation, deltaTime))
                        Release("Walk completed.");
                    break;
            }
        }

        private string FindInterruption()
        {
            if (!_subject.HasCarl) return "Carl's transform was removed.";
            if (!_subject.HasWelcome) return "Carl's welcome controller was removed.";
            if (!_subject.IsWelcomeIdle) return "Carl's welcome state changed (for example, Patient Mode was exited).";
            if (_subject.WelcomeEnabled) return "Something else re-enabled the welcome controller.";
            if (WasMovedByAnother()) return "Something else moved Carl.";
            if (!_subject.HasMesh) return "Carl's body mesh transform was removed.";
            if (!_subject.IsActiveInScene) return "Carl was deactivated.";
            return null;
        }

        private bool WasMovedByAnother()
        {
            return Vector3.Distance(_subject.Position, _lastWrittenPosition) > MovedPositionTolerance ||
                   Quaternion.Angle(_subject.Rotation, _lastWrittenRotation) > MovedRotationTolerance;
        }

        /// <summary>
        /// The only place ownership ends. The recorded pose is restored only while this
        /// session still verifiably owns Carl, so a reset by another system is never undone.
        /// </summary>
        private void Release(string reason)
        {
            if (!IsActive) return;

            bool stillOwned = _subject.HasCarl && _subject.HasWelcome && _subject.IsWelcomeIdle &&
                              !_subject.WelcomeEnabled && !WasMovedByAnother();

            IsActive = false;
            IsPaused = false;
            Phase = WalkPhase.Idle;
            EndReason = reason ?? string.Empty;
            PoseRestored = false;

            try
            {
                if (stillOwned)
                {
                    _subject.SetPose(_homePosition, _homeRotation);
                    if (_subject.HasMesh) _subject.MeshLocalRotation = _homeMeshRotation;
                    PoseRestored = true;
                }
            }
            finally
            {
                // Always hand the welcome controller back, even if restoring failed.
                if (_subject.HasWelcome) _subject.WelcomeEnabled = _welcomeWasEnabled;
            }

            Ended?.Invoke(EndReason, PoseRestored);
        }

        private void BeginWalk(WalkPhase phase)
        {
            _walkTimer = 0f;
            Phase = phase;
        }

        private void BeginReturn()
        {
            bool atHome = WalkRoute.HorizontalDistance(_groundPosition, _homePosition) <= ArrivalTolerance;
            if (atHome) _groundPosition = _homePosition;
            Phase = atHome ? WalkPhase.FacingHome : WalkPhase.TurningHome;
        }

        private static Quaternion Heading(float yaw)
        {
            return Quaternion.Euler(0f, yaw, 0f);
        }

        // Turns on the spot. True once the target rotation is reached.
        private bool Turn(Quaternion target, float deltaTime)
        {
            _facing = Quaternion.RotateTowards(_facing, target, _route.turnSpeed * deltaTime);
            bool done = Quaternion.Angle(_facing, target) < 0.1f;
            if (done) _facing = target;

            Write(_groundPosition, _facing);
            return done;
        }

        // Moves in a straight line with the same gentle hop and waddle as the welcome walk.
        private bool Walk(Vector3 target, float deltaTime)
        {
            _groundPosition = Vector3.MoveTowards(_groundPosition, target, _route.walkSpeed * deltaTime);
            _walkTimer += deltaTime;

            bool done = Vector3.Distance(_groundPosition, target) <= ArrivalTolerance;
            if (done) _groundPosition = target;

            float cycle = _walkTimer * _route.stepFrequency * Mathf.PI;
            float hop = done ? 0f : Mathf.Abs(Mathf.Sin(cycle)) * _route.stepHopHeight;
            float roll = done ? 0f : Mathf.Sin(cycle) * _route.waddleRollAngle;

            Write(_groundPosition + new Vector3(0f, hop, 0f), _facing * Quaternion.Euler(0f, 0f, roll));
            return done;
        }

        private void Write(Vector3 position, Quaternion rotation)
        {
            _subject.SetPose(position, rotation);
            _lastWrittenPosition = _subject.Position;
            _lastWrittenRotation = _subject.Rotation;
        }
    }

    /// <summary>
    /// Runtime component added to Carl during Play Mode only. It is not part of the saved scene.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public class CarlActivityMover : MonoBehaviour
    {
        private CarlWalkSession _session;

        public bool IsWalking => _session != null && _session.IsActive;
        public WalkPhase Phase => _session != null ? _session.Phase : WalkPhase.Idle;

        /// <summary>Checks whether a walk could start, without adding or changing anything.</summary>
        public static bool CanStart(CarlGardenWelcomeController welcome, WalkRoute route, out string reason)
        {
            return CarlWalkSession.CanStart(CreateSubject(welcome), route, out reason);
        }

        public bool TryStart(WalkRoute route, out string reason)
        {
            if (!Application.isPlaying)
            {
                reason = "Activity walking is only available in Play Mode.";
            }
            else if (!isActiveAndEnabled)
            {
                reason = "The activity mover is not active.";
            }
            else if (IsWalking)
            {
                reason = "A walk is already active.";
            }
            else
            {
                if (_session == null)
                {
                    _session = new CarlWalkSession();
                    _session.Ended += OnWalkEnded;
                }

                var welcome = GetComponent<CarlGardenWelcomeController>();
                if (_session.TryStart(CreateSubject(welcome), route, out reason))
                {
                    Debug.Log("[CarlActivityMover] Walk started. Welcome controller paused.");
                    return true;
                }
            }

            Debug.LogWarning("[CarlActivityMover] Walk not started: " + reason);
            return false;
        }

        public bool RequestReturn()
        {
            return _session != null && _session.RequestReturn();
        }

        public bool SetPaused(bool paused)
        {
            return _session != null && _session.SetPaused(paused);
        }

        private void Update()
        {
            _session?.Tick(Time.deltaTime);
        }

        private void OnDisable()
        {
            _session?.Interrupt("The activity mover was disabled.");
        }

        private void OnDestroy()
        {
            _session?.Interrupt("The activity mover was destroyed.");
        }

        private static ICarlWalkSubject CreateSubject(CarlGardenWelcomeController welcome)
        {
            return welcome == null ? null : new CarlSubject(welcome);
        }

        private void OnWalkEnded(string reason, bool poseRestored)
        {
            string message = $"[CarlActivityMover] {reason} " +
                             (poseRestored ? "Carl restored to his starting pose." : "Carl was not repositioned.");

            if (poseRestored) Debug.Log(message);
            else Debug.LogWarning(message);
        }

        private sealed class CarlSubject : ICarlWalkSubject
        {
            private readonly CarlGardenWelcomeController _welcome;
            private readonly Transform _carl;
            private readonly Transform _mesh;

            public CarlSubject(CarlGardenWelcomeController welcome)
            {
                _welcome = welcome;
                _carl = welcome.transform;
                _mesh = welcome.headTransform; // the existing controller's body mesh
            }

            // Unity's == reports destroyed objects as null.
            public bool HasCarl => _carl != null;
            public bool HasWelcome => _welcome != null;
            public bool HasMesh => _mesh != null && _mesh != _carl;
            public bool IsActiveInScene => _carl != null && _carl.gameObject.activeInHierarchy;

            public bool IsWelcomeIdle =>
                _welcome != null && _welcome.currentState == CarlGardenWelcomeController.WalkState.IdleWaiting;

            public bool WelcomeEnabled
            {
                get => _welcome.enabled;
                set => _welcome.enabled = value;
            }

            public Vector3 Position => _carl.position;
            public Quaternion Rotation => _carl.rotation;

            public Quaternion MeshLocalRotation
            {
                get => _mesh.localRotation;
                set => _mesh.localRotation = value;
            }

            public void SetPose(Vector3 position, Quaternion rotation)
            {
                _carl.SetPositionAndRotation(position, rotation);
            }
        }
    }
}
