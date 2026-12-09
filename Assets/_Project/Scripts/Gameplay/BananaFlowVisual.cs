using BillionBananas.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// A stream of bananas moving along a path (conveyor belt, cannon arc, pipe mouth), drawn with
    /// Graphics.RenderMeshInstanced — no GameObjects or physics (Optimizasyon L4). The stream is a picture of the
    /// rate, not the count: density grows with <see cref="SetRate"/> up to <see cref="MaxShown"/>.
    /// </summary>
    public sealed class BananaFlowVisual : MonoBehaviour
    {
        public Mesh BananaMesh;
        public Material[] BodyMaterials = new Material[0];
        public Material TipMaterial;
        [Tooltip("Unripe / golden / emerald look (empty = all normal).")]
        public BananaKindArt KindArt;

        [Header("Path (local space)")]
        [Tooltip("Polyline points. With Arc on only the first and last are used.")]
        public Vector3[] Points = { Vector3.zero, Vector3.forward * 5f };
        public bool Arc;
        public float ArcHeight = 6f;

        [Header("Stream")]
        public int MaxShown = 60;
        public int MinShown = 4;
        [Tooltip("Bananas/second at which the stream is full.")]
        public float RateForFull = 2000f;
        public float Speed = 2f;
        public float BananaScale = 2.2f;
        public float Jitter = 0.12f;
        public float Spin = 0f;
        public int Seed = 11;
        public bool CastShadows = true;

        private const int Samples = 48;
        private Vector3[] _samplePos;
        private float[] _sampleLen;
        private float _length;
        private Vector3[] _offsets;
        private Quaternion[] _rots;
        private Matrix4x4[][] _world;
        private int[] _counts;
        private int _shown;
        private float _time;
        private Mesh _fallback;

        public int Shown => _shown;
        public float Length => _length;

        private void OnEnable()
        {
            Build();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;

        private void OnDestroy()
        {
            if (_fallback != null) Destroy(_fallback);
        }

        private void Update() => _time += Time.deltaTime;

        /// <summary>Stream density from bananas/second (0 hides the stream).</summary>
        public void SetRate(double rate)
        {
            if (_offsets == null) Build();
            if (rate <= 0) { _shown = 0; return; }
            float t = Mathf.Clamp01((float)(rate / Mathf.Max(1f, RateForFull)));
            _shown = Mathf.Clamp(Mathf.CeilToInt(MaxShown * Mathf.Sqrt(t)), Mathf.Min(MinShown, MaxShown), MaxShown);
        }

        public void Build()
        {
            _samplePos = new Vector3[Samples + 1];
            _sampleLen = new float[Samples + 1];
            _length = 0f;
            for (int i = 0; i <= Samples; i++)
            {
                _samplePos[i] = Evaluate(i / (float)Samples);
                if (i > 0) _length += Vector3.Distance(_samplePos[i - 1], _samplePos[i]);
                _sampleLen[i] = _length;
            }
            int max = Mathf.Max(1, MaxShown);
            var rng = new System.Random(Seed);
            _offsets = new Vector3[max];
            _rots = new Quaternion[max];
            for (int i = 0; i < max; i++)
            {
                _offsets[i] = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() * 0.5f, (float)rng.NextDouble() - 0.5f) * Jitter;
                _rots[i] = Quaternion.Euler((float)rng.NextDouble() * 40f - 20f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 60f - 30f);
            }
            int groups = new KindGroups(BodyMaterials, KindArt).Count;
            _world = new Matrix4x4[groups][];
            for (int g = 0; g < groups; g++) _world[g] = new Matrix4x4[max]; // kinds make the split uneven
            _counts = new int[groups];
        }

        /// <summary>Point on the path at 0..1 of its parameter (not of its length).</summary>
        public Vector3 Evaluate(float u)
        {
            if (Points == null || Points.Length == 0) return Vector3.zero;
            if (Points.Length == 1) return Points[0];
            if (Arc)
            {
                Vector3 a = Points[0], b = Points[Points.Length - 1];
                return Vector3.Lerp(a, b, u) + Vector3.up * (4f * ArcHeight * u * (1f - u));
            }
            float f = u * (Points.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), Points.Length - 2);
            return Vector3.Lerp(Points[i], Points[i + 1], f - i);
        }

        private Vector3 AtDistance(float d, out Vector3 tangent)
        {
            int hi = 1;
            while (hi < Samples && _sampleLen[hi] < d) hi++;
            float seg = Mathf.Max(1e-4f, _sampleLen[hi] - _sampleLen[hi - 1]);
            tangent = _samplePos[hi] - _samplePos[hi - 1];
            return Vector3.Lerp(_samplePos[hi - 1], _samplePos[hi], Mathf.Clamp01((d - _sampleLen[hi - 1]) / seg));
        }

        private void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (_shown <= 0 || cam == null || _length <= 0f) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            Mesh mesh = BananaMesh;
            if (mesh == null)
            {
                if (_fallback == null)
                {
                    _fallback = ProceduralBananaMesh.Build(ProceduralBananaMesh.Lod1Segments);
                    _fallback.hideFlags = HideFlags.HideAndDontSave;
                }
                mesh = _fallback;
            }

            Matrix4x4 m = transform.localToWorldMatrix;
            var kinds = new KindGroups(BodyMaterials, KindArt);
            if (kinds.Count != _world.Length) Build();
            int groups = _world.Length;
            for (int g = 0; g < groups; g++) _counts[g] = 0;
            float spacing = _length / _shown;
            float travel = (_time * Speed) % _length;
            var scale = Vector3.one * BananaScale;
            for (int i = 0; i < _shown; i++)
            {
                float d = (travel + i * spacing) % _length;
                Vector3 p = AtDistance(d, out Vector3 tangent) + _offsets[i];
                Quaternion look = tangent.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(tangent) : Quaternion.identity;
                Quaternion rot = look * _rots[i] * Quaternion.Euler(0f, 0f, Spin * (_time + i));
                int g = kinds.GroupForIndex(i, Seed); // count-only stream: kinds at their real share
                _world[g][_counts[g]++] = m * Matrix4x4.TRS(p, rot, scale);
            }

            Vector3 center = transform.TransformPoint(Evaluate(0.5f));
            var bounds = new Bounds(center, Vector3.one * (_length + ArcHeight * 2f + 4f));
            for (int g = 0; g < groups; g++)
            {
                if (_counts[g] == 0) continue;
                Material body = kinds.Body(g, BodyMaterials);
                Material tip = kinds.Tip(g, TipMaterial);
                Mesh km = kinds.MeshFor(g, mesh);
                if (body != null) Draw(cam, body, km, 0, _world[g], _counts[g], bounds);
                if (tip != null && km.subMeshCount > 1) Draw(cam, tip, km, 1, _world[g], _counts[g], bounds);
            }
        }

        private void Draw(Camera cam, Material mat, Mesh mesh, int submesh, Matrix4x4[] list, int count, Bounds bounds)
        {
            var rp = new RenderParams(mat)
            {
                camera = cam,
                worldBounds = bounds,
                layer = gameObject.layer,
                shadowCastingMode = CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
            };
            Graphics.RenderMeshInstanced(rp, mesh, submesh, list, count, 0);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Vector3 prev = Evaluate(0f);
            for (int i = 1; i <= 24; i++)
            {
                Vector3 p = Evaluate(i / 24f);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
    }
}
