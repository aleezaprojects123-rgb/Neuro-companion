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

        private FlowerTourStop[] _flowerTour;
        private FlowerTourStop[] _birdTour;
        private FlowerTourStop[] _tour;
        private FlowerDefinition[] _flowers;
        private FlowerDefinition[] _birds;

        /// <summary>True while Carl is running an activity (asking, walking or returning).</summary>
        public static bool ActivityInProgress { get; private set; }

        public const string ShowHeardWordsPref = "NeuroCompanion.FlowerActivity.ShowHeardWords";
        private FlowerActivitySession _session;
        private ActivityVoiceLibrary _voice;
        private FlowerCameraController _view;
        private SubjectGlow _glow;

        private CarlVoiceListener _listener;
        private CarlDialogueController _dialogue;
        private CarlGardenWelcomeController _welcome;
        private CarlActivityMover _mover;

        private AudioClip _pendingClip;
        private float _speechStartBy;
        private float _nextSearch;

        // ---- Assistance runtime (AS01-AS10) ----
        [Tooltip("Seconds of quiet at a question before the assistance runtime is asked whether to help.")]
        public float hesitationSeconds = 30f;
        private string _assistSessionId;
        private float _tourStartedAt;
        private float _lastActivityAt;      // last time anyone spoke
        private float _lastAssistAt = -1f;  // last time Carl gave any help
        private int _hesitationAskedFor = -1;
        private bool _wasInProgress;

        private void Awake()
        {
            _flowerTour = FlowerTour.Create();
            _birdTour = BirdTour.Create();
            _tour = _flowerTour;
            _flowers = Subjects(_flowerTour);
            _birds = Subjects(_birdTour);

            _voice = ActivityVoiceLibrary.Load();
            _view = gameObject.AddComponent<FlowerCameraController>();
            _glow = gameObject.AddComponent<SubjectGlow>();
            _session = new FlowerActivitySession(this, _flowers, _birds);

            if (!_voice.Covers(_flowers, _birds))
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
            ActivityInProgress = _session.Phase != ActivityPhase.Inactive;
            UpdateGlow();
            UpdateAssistance();
        }

        private void OnDestroy()
        {
            ActivityInProgress = false;
            _session?.Abort();
            if (_listener != null && _listener.TranscriptInterceptor == OnTranscript)
            {
                _listener.TranscriptInterceptor = null;
                _listener.SuppressTestHotkeys = null;
                _listener.SuppressFillerPhrase = null;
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
            _listener.SuppressFillerPhrase = () => _session.OwnsConversation;
        }

        private bool OnTranscript(string transcript)
        {
            _lastActivityAt = Time.time;
#if UNITY_EDITOR
            // Testing aid, off by default: NeuroCompanion > Flower Activity > Show Words Carl Heard.
            if (UnityEditor.EditorPrefs.GetBool(ShowHeardWordsPref, false) && _session.OwnsConversation)
                Debug.Log($"[FlowerActivity] Heard: \"{transcript}\"");
#endif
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
                if (IsWalking || !_voice.Covers(_flowers, _birds)) return false;

                bool canWalk = CarlActivityMover.CanStart(_welcome, _flowerTour[0].route, out string reason);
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
                if (NeuroCompanion.Activities.Birds.ParrotBehaviour.AnyTalking) return true;
                return _pendingClip != null && Time.time < _speechStartBy;
            }
        }

        public bool IsWalking => _mover != null && _mover.IsWalking;
        public bool HasArrived => _mover != null && _mover.Phase == WalkPhase.WaitingAtFlower;
        public bool IsCameraReturning => _view.IsReturning;
        public bool IsCameraSettling => _view.IsFraming;

        public void Say(string line)
        {
            _pendingClip = _voice.Find(line);
            _speechStartBy = Time.time + SpeechStartAllowance;
            _dialogue.DeliverCarlReply(line, "talk", _pendingClip);
        }

        public void SelectTour(TourKind tour)
        {
            _tour = tour == TourKind.Birds ? _birdTour : _flowerTour;
        }

        private static FlowerDefinition[] Subjects(FlowerTourStop[] tour)
        {
            var subjects = new FlowerDefinition[tour.Length];
            for (int i = 0; i < tour.Length; i++) subjects[i] = tour[i].flower;
            return subjects;
        }

        public bool WalkToFlower(int index)
        {
            if (_welcome == null || index < 0 || index >= _tour.Length) return false;
            if (index > 0) return _mover != null && _mover.ContinueTo(_tour[index].route);

            _mover = _welcome.GetComponent<CarlActivityMover>();
            if (_mover == null) _mover = _welcome.gameObject.AddComponent<CarlActivityMover>();
            return _mover.TryStart(_tour[0].route, out _);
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

        public void CameraFrameFlower(int index)
        {
            FlowerTourStop stop = _tour[index];
            _view.Frame(stop.cameraPosition, stop.cameraTarget, stop.glideCamera);
        }

        public void CameraRestore()
        {
            _view.Restore();
        }

        public void RecordResult(FlowerDefinition flower, string outcome, int incorrectAttempts, bool hintRequested)
        {
            ActivityResultsClient.Send(this, ActivityResultsClient.CurrentPatientId(), flower.id, outcome,
                incorrectAttempts, hintRequested);
        }

        public void ReportAssistance(AssistanceReport report)
        {
            // The patient asked for this, so Carl has already responded. The runtime records
            // the decision for the caregiver; it is logged here but not acted on twice.
            _lastAssistAt = Time.time;
            SendAssistance(report, apply: false);
        }

        // Glow on the flower or bird while Carl asks about it and waits for the answer.
        private void UpdateGlow()
        {
            bool asking = _session.Phase == ActivityPhase.Asking && !_session.IsPaused &&
                          _session.FlowerIndex >= 0 && _session.FlowerIndex < _tour.Length;
            if (asking)
            {
                FlowerTourStop stop = _tour[_session.FlowerIndex];
                _glow.Show(stop.subjectPosition, stop.glowRange);
            }
            else
            {
                _glow.Hide();
            }
        }

        private void UpdateAssistance()
        {
            bool inProgress = _session.Phase != ActivityPhase.Inactive;
            if (inProgress && !_wasInProgress)
            {
                _assistSessionId = "garden-" + System.Guid.NewGuid().ToString("N").Substring(0, 12);
                _tourStartedAt = Time.time;
                _lastActivityAt = Time.time;
                _lastAssistAt = -1f;
                _hesitationAskedFor = -1;
            }
            _wasInProgress = inProgress;
            if (!inProgress) return;

            if (IsSpeaking) _lastActivityAt = Time.time;

            // A long quiet spell at a question: ask the runtime whether, and how, to help.
            if (_session.AwaitingAnswer && _hesitationAskedFor != _session.QuestionId &&
                Time.time - _lastActivityAt >= hesitationSeconds)
            {
                _hesitationAskedFor = _session.QuestionId;
                SendAssistance(_session.BuildReport(AssistanceTrigger.Hesitation), apply: true);
            }
        }

        private void SendAssistance(AssistanceReport report, bool apply)
        {
            if (!isActiveAndEnabled) return;

            float idle = Time.time - _lastActivityAt;
            float sinceHelp = _lastAssistAt < 0f ? Time.time - _tourStartedAt + 60f : Time.time - _lastAssistAt;
            StartCoroutine(AssistanceClient.Evaluate(report, ActivityResultsClient.CurrentPatientId(), _assistSessionId,
                (Time.time - _tourStartedAt) / 60f, idle, sinceHelp, decision =>
                {
                    if (decision == null) return;
                    string strategy = decision.requires_carl_action ? decision.selected_strategy_id : null;
                    string done = null;
                    if (apply && strategy != null)
                    {
                        done = _session.ApplyAssistance(strategy, report.QuestionId);
                        if (done != null) _lastAssistAt = Time.time;
                    }
                    Debug.Log($"[Assistance] {report.Trigger} at {report.SubjectId}: " +
                              (strategy != null ? $"{strategy} ({AssistanceClient.FriendlyName(strategy)})" : decision.decision_status ?? decision.runtime_status) +
                              (done != null ? $" -> Carl {done}." : apply ? " -> no action." : " -> recorded."));
                }));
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
    }
}
