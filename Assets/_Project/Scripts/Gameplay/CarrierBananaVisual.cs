using BillionBananas.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Visible contents of a bulk carrier (Optimizasyon L4): up to <see cref="MaxShown"/> banana meshes
    /// heaped inside a round or box volume, drawn with Graphics.RenderMeshInstanced — no GameObjects,
    /// colliders or physics. The heap grows with the fill ratio and mounds above the rim when nearly full.
    /// </summary>
    public sealed class CarrierBananaVisual : MonoBehaviour
    {
        public Mesh BananaMesh;
        [Tooltip("One material per tint variant (instancing enabled); submesh 0.")]
        public Material[] BodyMaterials = new Material[0];
        [Tooltip("Submesh 1 (stem/tip).")]
        public Material TipMaterial;
        [Tooltip("Unripe / golden / emerald look (empty = all normal).")]
        public BananaKindArt KindArt;
        public int MaxShown = 30;
        [Tooltip("Local centre of the heap floor.")]
        public Vector3 FloorCenter = new Vector3(0f, 0.08f, 0f);
        [Tooltip("Half size of the floor (x, z); with Round the x value is the radius.")]
        public Vector2 HalfSize = new Vector2(0.28f, 0.28f);
        public bool Round = true;
        [Tooltip("Height of the walls; bananas past this mound up towards the centre.")]
        public float FillHeight = 0.5f;
        public float MoundHeight = 0.25f;
        public float BananaScale = 2.2f;
        public int Seed = 7;
        public bool CastShadows = true;

        private Matrix4x4[] _local;
        private Matrix4x4[][] _world;
        private int[] _counts;
        private int _shown;
        private Mesh _fallback;
        private BananaCounts _kinds;
        private bool _hasKinds;
        private BananaKind[] _shownKinds = new BananaKind[0];

        public int Shown => _shown;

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

        /// <summary>Shows a heap proportional to count / capacity (at least one banana when not empty).</summary>
        public void SetFill(long count, long capacity)
        {
            if (_local == null) Build();
            int n = 0;
            if (count > 0 && capacity > 0)
                n = Mathf.Clamp(Mathf.CeilToInt(MaxShown * (float)((double)count / capacity)), 1, MaxShown);
            _shown = n;
            AssignKinds();
        }

        /// <summary>
        /// The real kinds in the carrier (vacuum tank): shown bananas take them proportionally, and every golden /
        /// emerald one present is shown on top of the heap. Without this call the kinds are rolled per index.
        /// </summary>
        public void SetKinds(BananaCounts kinds)
        {
            _kinds = kinds;
            _hasKinds = true;
            AssignKinds();
        }

        /// <summary>Kind drawn at heap index <paramref name="i"/> (0 = bottom).</summary>
        public BananaKind ShownKind(int i) => _hasKinds && i < _shownKinds.Length ? _shownKinds[i] : BananaKind.Normal;

        private void AssignKinds()
        {
            if (!_hasKinds) return;
            if (_shownKinds.Length < Mathf.Max(1, MaxShown)) _shownKinds = new BananaKind[Mathf.Max(1, MaxShown)];
            int n = _shown;
            for (int i = 0; i < n; i++) _shownKinds[i] = BananaKind.Normal;
            long total = _kinds.Total;
            if (n == 0 || total <= 0) return;
            int top = n - 1;
            // Rare ones on top (at most the whole heap), then green ones spread over the rest.
            for (int k = BananaKinds.Count - 1; k >= (int)BananaKind.Golden; k--)
                for (long c = _kinds[(BananaKind)k]; c > 0 && top >= 0; c--) _shownKinds[top--] = (BananaKind)k;
            int green = Mathf.Min(top + 1, Mathf.RoundToInt((float)(n * ((double)_kinds.Unripe / total))));
            if (green == 0 && _kinds.Unripe > 0 && top >= 0) green = 1;
            for (int j = 0; j < green; j++)
            {
                int i = Mathf.Min(top, Mathf.FloorToInt((j + 0.5f) * (top + 1) / green));
                _shownKinds[i] = BananaKind.Unripe;
            }
        }

        /// <summary>Deterministic heap layout: index order = bottom to top, so a partial fill looks settled.</summary>
        public void Build()
        {
            int max = Mathf.Max(1, MaxShown);
            _local = new Matrix4x4[max];
            int groups = new KindGroups(BodyMaterials, KindArt).Count;
            _world = new Matrix4x4[groups][];
            for (int g = 0; g < groups; g++) _world[g] = new Matrix4x4[max]; // kinds make the split uneven
            _counts = new int[groups];
            var rng = new System.Random(Seed);
            float top = FillHeight + MoundHeight;
            for (int i = 0; i < max; i++)
            {
                float t = (i + 0.5f) / max;
                float y = t * top;
                // Above the rim the heap narrows into a mound.
                float shrink = y <= FillHeight ? 1f : Mathf.Lerp(1f, 0.25f, (y - FillHeight) / Mathf.Max(0.01f, MoundHeight));
                float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                Vector3 p;
                if (Round)
                {
                    float a = v * Mathf.PI * 2f;
                    float r = Mathf.Sqrt(u) * HalfSize.x * shrink;
                    p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                }
                else p = new Vector3((u * 2f - 1f) * HalfSize.x * shrink, y, (v * 2f - 1f) * HalfSize.y * shrink);
                var rot = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 50f, (float)rng.NextDouble() * 360f,
                    ((float)rng.NextDouble() - 0.5f) * 70f);
                _local[i] = Matrix4x4.TRS(FloorCenter + p, rot, Vector3.one * BananaScale);
            }
        }

        private void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (_shown <= 0 || cam == null) return;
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
            for (int i = 0; i < _shown; i++)
            {
                // Tints alternate so every height mixes colours; kinds come from SetKinds or a per-index roll.
                int g = _hasKinds ? kinds.GroupOf(ShownKind(i), i) : kinds.GroupForIndex(i, Seed);
                _world[g][_counts[g]++] = m * _local[i];
            }
            var bounds = new Bounds(transform.position, Vector3.one * (Mathf.Max(HalfSize.x, HalfSize.y) * 4f + FillHeight * 3f + 2f));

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
    }
}
