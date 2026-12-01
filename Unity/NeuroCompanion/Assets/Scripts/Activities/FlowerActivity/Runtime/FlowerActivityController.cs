// FlowerActivityController.cs
// NeuroCompanion — Flower Activity: connects Carl's existing voice, speech and
// movement to the activity session
//
// Created at runtime; it is not part of the saved scene. Transcriptions are used
// in memory only and are never logged or stored here.

using NeuroCompanion.Backend;
using NeuroCompanion.Carl;
using UnityEngine;

namespace NeuroCompanion.Activities.Flower
{
    public class FlowerActivityController : MonoBehaviour, IFlowerActivityHost
    {
        // Longest wait for a line to begin, allowing Carl's filler phrase to finish.
        private const float SpeechStartAllowance = 4f;
        private const float SearchInterval = 1f;

        private FlowerDefinition _flower;
        private FlowerActivitySession _session;
        private ActivityVoiceLibrary _voice;
        private FlowerCameraController _view;

        private CarlVoiceListener _listener;
        private CarlDialogueController _dialogue;
        private CarlGardenWelcomeController _welcome;
        private CarlActivityMover _mover;

        private AudioClip _pendingClip;
        private float _speechStartBy;
        private float _nextSearch;

        private void Awake()
        {
            _flower = FlowerDefinition.CreatePinkRose();
            _voice = ActivityVoiceLibrary.Load();
            _view = gameObject.AddComponent<FlowerCameraController>();
            _session = new FlowerActivitySession(this, _flower);

            if (!_voice.Covers(_flower))
                Debug.LogWarning("[FlowerActivity] Voice clips are missing; the activity will not start.");
        }

        private void Update()
        {
            if (_listener == null)
            {
                _session.Abort();
                if (Time.unscaledTime >= _nextSearch)
                {
                    _nextSearch = Time.unscaledTime + SearchInterval;
                    Connect();
                }
                return;
            }

            // The line has begun once its clip is the one playing.
            if (_pendingClip != null && IsPlaying(_pendingClip)) _pendingClip = null;

            _session.Update();
        }

        private void OnDestroy()
        {
            _session?.Abort();
            if (_listener != null && _listener.TranscriptInterceptor == OnTranscript)
            {
                _listener.TranscriptInterceptor = null;
                _listener.SuppressTestHotkeys = null;
            }
        }

        private void Connect()
        {
            var listener = FindFirstObjectByType<CarlVoiceListener>(FindObjectsInactive.Include);
            if (listener == null || listener.TranscriptInterceptor != null) return;

            _welcome = listener.GetComponent<CarlGardenWelcomeController>();
            _dialogue = listener.dialogueController != null
                ? listener.dialogueController
                : listener.GetComponent<CarlDialogueController>();
            if (_welcome == null || _dialogue == null) return;

            _listener = listener;
            _listener.TranscriptInterceptor = OnTranscript;
            _listener.SuppressTestHotkeys = () => _session.OwnsConversation;
        }

        private bool OnTranscript(string transcript)
        {
            return _session.HandleTranscript(transcript);
        }

        // ---- IFlowerActivityHost ----

        public bool IsPatientReady =>
            _welcome != null && _dialogue != null &&
            _welcome.gameObject.activeInHierarchy &&
            _welcome.currentState == CarlGardenWelcomeController.WalkState.IdleWaiting &&
            (ModeManager.Instance == null || !ModeManager.Instance.IsCaregiverMode);

        public bool CanBegin
        {
            get
            {
                if (_welcome == null || Camera.main == null || _dialogue.carlAudioSource == null) return false;
                if (IsWalking || !_voice.Covers(_flower)) return false;

                bool canWalk = CarlActivityMover.CanStart(_welcome, CreateRoute(), out string reason);
                if (!canWalk) Debug.LogWarning("[FlowerActivity] Cannot start: " + reason);
                return canWalk;
            }
        }

        public bool IsSpeaking
        {
            get
            {
                if (_dialogue == null || _dialogue.carlAudioSource == null) return false;
                if (_dialogue.carlAudioSource.isPlaying) return true;
                return _pendingClip != null && Time.time < _speechStartBy;
            }
        }

        public bool IsWalking => _mover != null && _mover.IsWalking;
        public bool HasArrived => _mover != null && _mover.Phase == WalkPhase.WaitingAtFlower;
        public bool IsCameraReturning => _view.IsReturning;

        public void Say(string line)
        {
            _pendingClip = _voice.Find(line);
            _speechStartBy = Time.time + SpeechStartAllowance;
            _dialogue.DeliverCarlReply(line, "talk", _pendingClip);
        }

        public bool StartWalk()
        {
            if (_welcome == null) return false;

            _mover = _welcome.GetComponent<CarlActivityMover>();
            if (_mover == null) _mover = _welcome.gameObject.AddComponent<CarlActivityMover>();
            return _mover.TryStart(CreateRoute(), out _);
        }

        public void SetWalkPaused(bool paused)
        {
            if (_mover != null) _mover.SetPaused(paused);
        }

        public void ReturnHome()
        {
            if (_mover != null) _mover.RequestReturn();
        }

        public void CameraFollowCarl()
        {
            if (_welcome != null) _view.Follow(_welcome.transform);
        }

        public void CameraFrameFlower()
        {
            _view.Frame();
        }

        public void CameraRestore()
        {
            _view.Restore();
        }

        public void CancelImmediately()
        {
            _pendingClip = null;
            _view.SnapRestore();

            // Disabling releases the walk; it only repositions Carl if that is safe.
            if (_mover != null && _mover.IsWalking)
            {
                _mover.enabled = false;
                _mover.enabled = true;
            }
        }

        private bool IsPlaying(AudioClip clip)
        {
            AudioSource source = _dialogue != null ? _dialogue.carlAudioSource : null;
            return source != null && source.isPlaying && source.clip == clip;
        }

        private static WalkRoute CreateRoute()
        {
            WalkRoute route = WalkRoute.CreateBlushRose();
            route.holdAtFlower = true;
            return route;
        }
    }
}
