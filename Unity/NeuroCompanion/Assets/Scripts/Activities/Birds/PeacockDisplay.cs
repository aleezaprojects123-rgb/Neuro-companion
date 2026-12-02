// PeacockDisplay.cs
// NeuroCompanion — Garden birds: the peacock opens and closes its tail like a fan
//
// The model's tail is closed. When the game starts, a "fan open" shape is calculated
// from the model itself: tail feathers are lifted up behind the bird and spread into a
// half circle. The change runs on the graphics card as a blend shape. The rest of the
// time the original model is shown unchanged.

using System.Threading.Tasks;
using UnityEngine;

namespace NeuroCompanion.Activities.Birds
{
    [DisallowMultipleComponent]
    public class PeacockDisplay : MonoBehaviour
    {
        [Header("Rhythm (seconds)")]
        public float closedSeconds = 5f;
        public float openingSeconds = 1.5f;
        public float openSeconds = 3f;
        public float closingSeconds = 1.5f;

        [Header("Fan shape (model space, metres)")]
        [Tooltip("Where the tail meets the body.")]
        public Vector3 hinge = new Vector3(0f, 0.30f, 0.02f);
        [Tooltip("Tail starts moving behind this point and is fully moving behind tailFull.")]
        public float tailStartZ = 0.02f;
        public float tailFullZ = -0.10f;
        [Tooltip("How far the tail lifts from lying flat (degrees).")]
        public float liftDegrees = 80f;
        [Tooltip("Half the opening angle of the fan (degrees).")]
        public float spreadDegrees = 80f;
        public float fanScale = 1.05f;

        private static Mesh s_fanMesh;            // shared by every peacock using the same model
        private static Mesh s_fanSource;
        private static Task<FanData> s_building;

        private MeshRenderer _plain;
        private SkinnedMeshRenderer _fan;
        private float _cycle;

        // Two frames: half open and fully open, so the tail swings round in an arc
        // instead of moving in a straight line.
        private static readonly float[] FrameAmounts = { 0.5f, 1f };

        private struct FanData
        {
            public Vector3[][] deltaVertices, deltaNormals, deltaTangents;
        }

        private void Start()
        {
            MeshFilter mf = GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) { enabled = false; return; }
            _plain = mf.GetComponent<MeshRenderer>();

            if (s_fanSource != mf.sharedMesh)
            {
                s_fanSource = mf.sharedMesh;
                s_fanMesh = null;
                s_building = null;
            }
            if (s_fanMesh == null && s_building == null) StartBuilding(mf);
        }

        private void StartBuilding(MeshFilter mf)
        {
            Mesh mesh = mf.sharedMesh;
            Vector3[] vertices, normals;
            Vector4[] tangents;
            try
            {
                vertices = mesh.vertices;
                normals = mesh.normals;
                tangents = mesh.tangents;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[PeacockDisplay] Cannot read the peacock model (enable Read/Write in its import settings): " + ex.Message);
                enabled = false;
                return;
            }

            // Model space to the bird's own space (upright, facing +z).
            Quaternion toBird = mf.transform.localRotation;
            Vector3 h = hinge;
            float startZ = tailStartZ, fullZ = tailFullZ, lift = liftDegrees, spread = spreadDegrees, scale = fanScale;
            s_building = Task.Run(() => BuildFan(vertices, normals, tangents, toBird, h, startZ, fullZ, lift, spread, scale));
        }

        private static FanData BuildFan(Vector3[] v, Vector3[] n, Vector4[] t, Quaternion toBird, Vector3 hinge,
            float startZ, float fullZ, float liftDeg, float spreadDeg, float scale)
        {
            int count = v.Length;
            Quaternion toMesh = Quaternion.Inverse(toBird);
            var p = new Vector3[count];
            var w = new float[count];
            for (int i = 0; i < count; i++)
            {
                p[i] = toBird * v[i];
                float k = Mathf.Clamp01((startZ - p[i].z) / (startZ - fullZ));
                w[i] = k * k * (3f - 2f * k);
            }

            // Typical half width of the closed tail at each distance from the hinge. A high
            // percentile rather than the maximum, so a few stray feathers don't narrow the fan.
            const float bin = 0.02f;
            int bins = 80;
            var widths = new System.Collections.Generic.List<float>[bins];
            for (int b = 0; b < bins; b++) widths[b] = new System.Collections.Generic.List<float>();
            for (int i = 0; i < count; i++)
            {
                if (w[i] < 0.5f) continue;
                int b = Mathf.Clamp((int)((hinge.z - p[i].z) / bin), 0, bins - 1);
                widths[b].Add(Mathf.Abs(p[i].x));
            }
            var half = new float[bins];
            for (int b = 0; b < bins; b++)
            {
                if (widths[b].Count < 20) { half[b] = b > 0 ? half[b - 1] : 0.05f; continue; }
                widths[b].Sort();
                half[b] = Mathf.Max(0.03f, widths[b][(int)(widths[b].Count * 0.8f)]);
            }

            int frames = FrameAmounts.Length;
            var data = new FanData
            {
                deltaVertices = new Vector3[frames][],
                deltaNormals = new Vector3[frames][],
                deltaTangents = new Vector3[frames][]
            };

            for (int f = 0; f < frames; f++)
            {
                float amount = FrameAmounts[f];
                // Lift the tail up behind the bird, then spread it sideways within its own
                // plane (around the lifted tail's surface normal), like opening a fan.
                Quaternion lift = Quaternion.AngleAxis(liftDeg * amount, Vector3.right);
                Vector3 axis = lift * Vector3.up;
                Vector3 tailDir = lift * Vector3.back;
                float sign = (Quaternion.AngleAxis(30f, axis) * tailDir).x > 0f ? 1f : -1f;
                float fanScale = Mathf.Lerp(1f, scale, amount);

                var dv = new Vector3[count];
                var dn = new Vector3[count];
                var dt = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    if (w[i] <= 0f) continue;
                    Vector3 q = new Vector3(0f, p[i].y - hinge.y, p[i].z - hinge.z);
                    int b = Mathf.Clamp((int)((hinge.z - p[i].z) / bin), 0, bins - 1);
                    float side = p[i].x / half[b];
                    float angle = Mathf.Clamp(side, -1f, 1f) * spreadDeg * amount * sign;
                    Quaternion turn = Quaternion.AngleAxis(angle, axis) * lift;

                    // Feathers beyond the typical width keep a little of their sideways offset.
                    Vector3 residual = Mathf.Abs(side) > 1f ? new Vector3(p[i].x - Mathf.Sign(side) * half[b], 0f, 0f) : Vector3.zero;
                    Vector3 open = hinge + turn * (q * fanScale + residual);
                    dv[i] = toMesh * ((open - p[i]) * w[i]);

                    Vector3 nb = toBird * n[i];
                    dn[i] = toMesh * ((turn * nb - nb) * w[i]);
                    Vector3 tb = toBird * (Vector3)t[i];
                    dt[i] = toMesh * ((turn * tb - tb) * w[i]);
                }
                data.deltaVertices[f] = dv;
                data.deltaNormals[f] = dn;
                data.deltaTangents[f] = dt;
            }
            return data;
        }

        private void Update()
        {
            if (_fan == null && !TryFinishBuilding()) return;

            float total = closedSeconds + openingSeconds + openSeconds + closingSeconds;
            _cycle = (_cycle + Time.deltaTime) % total;

            float open;
            float c = _cycle;
            if (c < closedSeconds) open = 0f;
            else if ((c -= closedSeconds) < openingSeconds) open = Ease(c / openingSeconds);
            else if ((c -= openingSeconds) < openSeconds) open = 1f;
            else open = 1f - Ease((c - openSeconds) / closingSeconds);

            // Show the plain model while closed; the blend-shape version only while moving or open.
            bool showFan = open > 0.001f;
            if (_fan.enabled != showFan) { _fan.enabled = showFan; _plain.enabled = !showFan; }
            if (showFan) _fan.SetBlendShapeWeight(0, open * 100f);
        }

        private bool TryFinishBuilding()
        {
            if (s_fanMesh == null)
            {
                if (s_building == null || !s_building.IsCompleted) return false;
                if (s_building.IsFaulted)
                {
                    Debug.LogWarning("[PeacockDisplay] Could not build the fan shape: " + s_building.Exception?.GetBaseException().Message);
                    enabled = false;
                    return false;
                }

                FanData data = s_building.Result;
                Mesh mesh = Instantiate(s_fanSource);
                mesh.name = s_fanSource.name + "_Fan";
                for (int f = 0; f < FrameAmounts.Length; f++)
                    mesh.AddBlendShapeFrame("FanOpen", FrameAmounts[f] * 100f,
                        data.deltaVertices[f], data.deltaNormals[f], data.deltaTangents[f]);
                Bounds b = mesh.bounds;
                b.Expand(1.5f);
                mesh.bounds = b;
                s_fanMesh = mesh;
            }

            var child = new GameObject("PeacockFan");
            child.transform.SetParent(_plain.transform, false);
            _fan = child.AddComponent<SkinnedMeshRenderer>();
            _fan.sharedMesh = s_fanMesh;
            _fan.sharedMaterials = _plain.sharedMaterials;
            _fan.localBounds = s_fanMesh.bounds;
            _fan.updateWhenOffscreen = false;
            _fan.enabled = false;
            return true;
        }

        private static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
