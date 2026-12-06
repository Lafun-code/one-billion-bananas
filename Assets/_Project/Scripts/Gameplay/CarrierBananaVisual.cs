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
        }

        /// <summary>Deterministic heap layout: index order = bottom to top, so a partial fill looks settled.</summary>
        public void Build()
        {
            int max = Mathf.Max(1, MaxShown);
            _local = new Matrix4x4[max];
            int groups = Mathf.Max(1, BodyMaterials != null ? BodyMaterials.Length : 0);
            _world = new Matrix4x4[groups][];
            for (int g = 0; g < groups; g++) _world[g] = new Matrix4x4[max / groups + 1];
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
            int groups = _world.Length;
            for (int g = 0; g < groups; g++) _counts[g] = 0;
            for (int i = 0; i < _shown; i++)
            {
                int g = i % groups;
                _world[g][_counts[g]++] = m * _local[i]; // tints alternate so every height mixes colours
            }
            var bounds = new Bounds(transform.position, Vector3.one * (Mathf.Max(HalfSize.x, HalfSize.y) * 4f + FillHeight * 3f + 2f));

            for (int g = 0; g < groups; g++)
            {
                if (_counts[g] == 0) continue;
                Material body = BodyMaterials != null && g < BodyMaterials.Length ? BodyMaterials[g] : null;
                if (body != null) Draw(cam, body, mesh, 0, _world[g], _counts[g], bounds);
                if (TipMaterial != null && mesh.subMeshCount > 1) Draw(cam, TipMaterial, mesh, 1, _world[g], _counts[g], bounds);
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
