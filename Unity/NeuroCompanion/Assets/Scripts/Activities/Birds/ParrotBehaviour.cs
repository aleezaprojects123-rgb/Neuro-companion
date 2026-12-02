// ParrotBehaviour.cs
// NeuroCompanion — Garden birds: the parrot on the bench
//
// The parrot stays where it is placed and sways gently. The first time the patient's
// view comes near it during a garden visit, it flutters its wings and says
// "Hello Professor Hassan!" once, and then stays quiet. It never speaks over Carl or
// while the patient is speaking, and the microphone ignores it.

using System.Collections.Generic;
using NeuroCompanion.Carl;
using UnityEngine;

namespace NeuroCompanion.Activities.Birds
{
    [DisallowMultipleComponent]
    public class ParrotBehaviour : MonoBehaviour
    {
        [Header("Talking")]
        [Tooltip("Said once per garden visit, when the patient's view comes near.")]
        public AudioClip greeting;
        [Tooltip("How close (metres) the patient's view must come before the parrot speaks.")]
        public float greetDistance = 3.5f;
        public float voicePitch = 1.08f;

        /// <summary>True while any parrot is talking, so Carl can wait for it.</summary>
        public static bool AnyTalking { get; private set; }

        [Header("Wings")]
        public float flutterDegrees = 18f;
        public float flutterSpeed = 5f;

        private AudioSource _audio;
        private CarlGardenWelcomeController _welcome;
        private CarlDialogueController _dialogue;
        private CarlVoiceListener _listener;
        private System.Func<bool> _previousExternalSound;

        private readonly List<Transform> _leftWings = new List<Transform>();
        private readonly List<Transform> _rightWings = new List<Transform>();
        private Transform _leftPivot, _rightPivot;
        private Quaternion _leftRest, _rightRest;
        private Vector3 _basePosition;
        private Quaternion _baseRotation;

        private bool _greeted;
        private float _talkTimer;

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;            // heard from where the parrot is
            _audio.rolloffMode = AudioRolloffMode.Linear;
            _audio.minDistance = 3f;
            _audio.maxDistance = 30f;
            _audio.volume = 0.9f;
            _audio.pitch = voicePitch;

            SplitWings();
        }

        private void Start()
        {
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
        }

        private void OnDisable()
        {
            if (_audio != null) _audio.Stop();
            if (_listener != null && _listener.ExternalSoundPlaying == IsTalking)
                _listener.ExternalSoundPlaying = _previousExternalSound;
            _listener = null;
            AnyTalking = false;
        }

        private bool IsTalking() => _audio != null && _audio.isPlaying;

        private void Update()
        {
            FindCarl();
            Animate();
            AnyTalking = _audio.isPlaying;

            // A new garden visit (Carl's welcome starting again) allows one new greeting.
            if (!WelcomeFinished())
            {
                _greeted = false;
                return;
            }
            if (_greeted || _audio.isPlaying || !ViewIsNear() || !GardenIsQuiet()) return;

            Speak();
        }

        private bool ViewIsNear()
        {
            Camera view = Camera.main;
            return view != null && Vector3.Distance(view.transform.position, transform.position) <= greetDistance;
        }

        private bool WelcomeFinished()
        {
            return _welcome != null && _welcome.gameObject.activeInHierarchy &&
                   _welcome.currentState == CarlGardenWelcomeController.WalkState.IdleWaiting;
        }

        // Not while Carl is talking or the patient is speaking or being answered.
        private bool GardenIsQuiet()
        {
            if (_dialogue != null && _dialogue.carlAudioSource != null && _dialogue.carlAudioSource.isPlaying) return false;
            if (_listener != null && _listener.IsHandlingSpeech) return false;
            return true;
        }

        private void Speak()
        {
            _greeted = true;
            if (greeting == null) return;
            _audio.pitch = voicePitch;
            _audio.clip = greeting;
            _audio.Play();
            _talkTimer = 0f;
            AnyTalking = true;
        }

        private void FindCarl()
        {
            if (_welcome == null) _welcome = FindFirstObjectByType<CarlGardenWelcomeController>();
            if (_dialogue == null && _welcome != null) _dialogue = _welcome.GetComponent<CarlDialogueController>();
            if (_listener == null && _welcome != null)
            {
                _listener = _welcome.GetComponent<CarlVoiceListener>();
                if (_listener != null)
                {
                    // Keep any other sound check that was already registered.
                    _previousExternalSound = _listener.ExternalSoundPlaying;
                    System.Func<bool> previous = _previousExternalSound;
                    _listener.ExternalSoundPlaying = previous == null ? (System.Func<bool>)IsTalking : () => IsTalking() || previous();
                }
            }
        }

        // ---- animation ----

        private void Animate()
        {
            float t = Time.time;
            bool talking = _audio.isPlaying;
            if (talking) _talkTimer += Time.deltaTime;

            // Gentle sway at rest; quick little bobs while talking.
            float bob = talking ? Mathf.Abs(Mathf.Sin(_talkTimer * 9f)) * 0.012f : Mathf.Sin(t * 1.3f) * 0.003f;
            float sway = talking ? Mathf.Sin(_talkTimer * 6f) * 6f : Mathf.Sin(t * 0.6f) * 3f;
            transform.localPosition = _basePosition + new Vector3(0f, bob, 0f);
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, sway, 0f);

            // Wings flutter while talking, and drift a little at rest.
            float wing = talking
                ? Mathf.Sin(_talkTimer * flutterSpeed * Mathf.PI * 2f) * flutterDegrees
                : Mathf.Sin(t * 0.8f) * 3f;
            if (_leftPivot != null) _leftPivot.localRotation = _leftRest * Quaternion.Euler(wing, 0f, 0f);
            if (_rightPivot != null) _rightPivot.localRotation = _rightRest * Quaternion.Euler(-wing, 0f, 0f);
        }

        // The model stores both wings in each wing mesh. Split them into left and right
        // halves, each turning around its own shoulder.
        private void SplitWings()
        {
            Transform model = transform.childCount > 0 ? transform.GetChild(0) : transform;
            var wings = new List<MeshFilter>();
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
                if (mf.name.StartsWith("Wing") && mf.sharedMesh != null) wings.Add(mf);
            if (wings.Count == 0) return;

            var leftShoulder = new List<Vector3>();
            var rightShoulder = new List<Vector3>();

            foreach (MeshFilter mf in wings)
            {
                Mesh source = mf.sharedMesh;
                Vector3[] v = source.vertices;
                Matrix4x4 toModel = model.worldToLocalMatrix * mf.transform.localToWorldMatrix;

                // Side is decided along the model's left-right (z) axis.
                bool[] isLeft = new bool[v.Length];
                for (int i = 0; i < v.Length; i++) isLeft[i] = toModel.MultiplyPoint3x4(v[i]).z > 0f;

                Mesh leftMesh = HalfMesh(source, isLeft, true);
                Mesh rightMesh = HalfMesh(source, isLeft, false);

                var right = new GameObject(mf.name + "_Right");
                right.transform.SetParent(mf.transform.parent, false);
                right.transform.localPosition = mf.transform.localPosition;
                right.transform.localRotation = mf.transform.localRotation;
                right.transform.localScale = mf.transform.localScale;
                right.AddComponent<MeshFilter>().sharedMesh = rightMesh;
                right.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;

                mf.sharedMesh = leftMesh;
                mf.name += "_Left";
                _leftWings.Add(mf.transform);
                _rightWings.Add(right.transform);

                CollectShoulder(leftMesh, mf.transform, model, leftShoulder);
                CollectShoulder(rightMesh, right.transform, model, rightShoulder);
            }

            _leftPivot = MakePivot("WingPivot_Left", model, Average(leftShoulder), _leftWings);
            _rightPivot = MakePivot("WingPivot_Right", model, Average(rightShoulder), _rightWings);
            _leftRest = _leftPivot.localRotation;
            _rightRest = _rightPivot.localRotation;
        }

        private static Mesh HalfMesh(Mesh source, bool[] isLeft, bool left)
        {
            Mesh mesh = Object.Instantiate(source);
            mesh.name = source.name + (left ? "_Left" : "_Right");
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                int[] tris = source.GetTriangles(sub);
                var kept = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    // A triangle belongs to the side most of its corners are on.
                    int count = (isLeft[tris[i]] ? 1 : 0) + (isLeft[tris[i + 1]] ? 1 : 0) + (isLeft[tris[i + 2]] ? 1 : 0);
                    if ((count >= 2) == left) { kept.Add(tris[i]); kept.Add(tris[i + 1]); kept.Add(tris[i + 2]); }
                }
                mesh.SetTriangles(kept, sub);
            }
            return mesh;
        }

        // The shoulder is where the wing is closest to the body's middle.
        private static void CollectShoulder(Mesh mesh, Transform part, Transform model, List<Vector3> into)
        {
            Matrix4x4 toModel = model.worldToLocalMatrix * part.localToWorldMatrix;
            var points = new List<Vector3>();
            int[] tris = mesh.triangles;
            Vector3[] v = mesh.vertices;
            foreach (int i in tris) points.Add(toModel.MultiplyPoint3x4(v[i]));
            if (points.Count == 0) return;
            points.Sort((a, b) => Mathf.Abs(a.z).CompareTo(Mathf.Abs(b.z)));
            int take = Mathf.Max(1, points.Count / 20);
            for (int i = 0; i < take; i++) into.Add(points[i]);
        }

        private static Vector3 Average(List<Vector3> points)
        {
            if (points.Count == 0) return Vector3.zero;
            Vector3 sum = Vector3.zero;
            foreach (Vector3 p in points) sum += p;
            return sum / points.Count;
        }

        private static Transform MakePivot(string name, Transform model, Vector3 shoulder, List<Transform> parts)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(model, false);
            pivot.localPosition = shoulder;
            pivot.localRotation = Quaternion.identity;
            foreach (Transform part in parts) part.SetParent(pivot, true);
            return pivot;
        }
    }
}
