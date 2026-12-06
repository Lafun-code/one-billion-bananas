using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Decorative pile surface (Optimizasyon L2): thousands of static banana instances drawn with
    /// Graphics.RenderMeshInstanced — no GameObjects, colliders or physics. Instances are spread
    /// area-uniformly over a half-ellipsoid shell (plus a few on the sand around it), split into
    /// tint groups (one material each). Taking from the pile removes the nearest instance.
    /// </summary>
    [ExecuteAlways]
    public sealed class BananaPileVisual : MonoBehaviour
    {
        private const int BatchSize = 1023;

        public Mesh BananaMesh;
        [Tooltip("One material per tint variant (instancing enabled). Used for submesh 0 (peel).")]
        public Material[] BodyMaterials = new Material[0];
        [Tooltip("Submesh 1 (stem/tip).")]
        public Material TipMaterial;
        public int Count = 16000;
        public float Radius = 6f;
        public float Height = 3f;
        [Tooltip("Instances are placed from the surface down to this depth.")]
        public float ShellThickness = 0.22f;
        [Range(0f, 0.2f)] public float ScatterFraction = 0.04f;
        public float ScatterRing = 1.4f;
        public float Scale = 1f;
        public int Seed = 12345;
        public bool CastShadows = true;

        private List<Matrix4x4>[] _groups;
        private List<Matrix4x4>[] _drawGroups;
        private int _drawFrame = -1;
        private float _shapeScale = 1f;
        private bool _single;
        private Vector3 _drawScale = Vector3.one;
        private Mesh _fallbackMesh;
        private Bounds _worldBounds;

        public int InstanceCount
        {
            get
            {
                if (_groups == null) return 0;
                int n = 0;
                foreach (var g in _groups) n += g.Count;
                return n;
            }
        }

        private void OnEnable()
        {
            Rebuild();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        }

        private void OnDestroy()
        {
            if (_fallbackMesh != null)
            {
                if (Application.isPlaying) Destroy(_fallbackMesh);
                else DestroyImmediate(_fallbackMesh);
            }
        }

        /// <summary>
        /// Runtime size of the heap relative to the serialized Radius/Height (pile stages, Optimizasyon L1).
        /// Instance count follows the surface area (scale²) so density stays the same. Rebuilds.
        /// </summary>
        public float ShapeScale => _shapeScale;

        public void SetShapeScale(float scale)
        {
            _shapeScale = Mathf.Max(0f, scale);
            _single = false;
            Rebuild();
        }

        /// <summary>Only one banana, lying on top of a mound of the given height (the "last banana" stage).</summary>
        public void SetSingleBanana(float topHeight)
        {
            _single = true;
            _shapeScale = 0f;
            Rebuild();
            var rot = Quaternion.Euler(0f, 35f, 0f);
            _groups[0].Add(transform.localToWorldMatrix *
                           Matrix4x4.TRS(new Vector3(0f, topHeight, 0f), rot, Vector3.one * Scale));
        }

        /// <summary>
        /// Visual-only scale about the pile base (x = horizontal, y = vertical), for stage transition tweens.
        /// Does not move the instances used by <see cref="TryRemoveNearest"/>.
        /// </summary>
        public Vector3 DrawScale
        {
            get => _drawScale;
            set
            {
                if (_drawScale == value) return;
                _drawScale = value;
                _drawFrame = -1;
            }
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled) Rebuild();
        }

        public void Rebuild()
        {
            int groupCount = Mathf.Max(1, BodyMaterials != null ? BodyMaterials.Length : 0);
            _groups = new List<Matrix4x4>[groupCount];
            int perGroup = Count / groupCount + 1;
            for (int i = 0; i < groupCount; i++) _groups[i] = new List<Matrix4x4>(perGroup);

            _drawGroups = null;
            _drawFrame = -1;
            float shape = Application.isPlaying ? _shapeScale : 1f;
            int count = _single || shape <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(Count * shape * shape));
            var rng = new System.Random(Seed);
            float R = Mathf.Max(0.01f, Radius * shape), H = Mathf.Max(0.01f, Height * shape);
            float ring = ScatterRing * Mathf.Max(0.3f, shape);
            float maxArea = R * R * H / Mathf.Min(R, H); // area-element bound used for rejection sampling
            Matrix4x4 local = transform.localToWorldMatrix;
            Vector3 scale = Vector3.one * Scale;

            for (int made = 0; made < count;)
            {
                Vector3 pos, normal;
                if (Next(rng) < ScatterFraction)
                {
                    float a = Next(rng) * Mathf.PI * 2f;
                    float rr = R + Next(rng) * ring;
                    pos = new Vector3(Mathf.Cos(a) * rr, 0.02f, Mathf.Sin(a) * rr);
                    normal = Vector3.up;
                }
                else
                {
                    Vector3 d = RandomUnit(rng);
                    d.y = Mathf.Abs(d.y);
                    if (d.y < 0.02f) continue;
                    float area = R * R * H * Mathf.Sqrt(
                        d.x * d.x / (R * R) + d.y * d.y / (H * H) + d.z * d.z / (R * R));
                    if (Next(rng) * maxArea > area) continue;
                    Vector3 p = new Vector3(d.x * R, d.y * H, d.z * R);
                    normal = new Vector3(p.x / (R * R), p.y / (H * H), p.z / (R * R)).normalized;
                    float u = Next(rng);
                    pos = p - normal * (ShellThickness * u * u) + normal * 0.015f;
                }

                Vector3 tangent = Vector3.Cross(normal, RandomUnit(rng));
                if (tangent.sqrMagnitude < 1e-6f) continue;
                tangent.Normalize();
                Quaternion rot = Quaternion.LookRotation(Vector3.Cross(tangent, normal), normal)
                                 * Quaternion.Euler(Next(rng) * 360f, 0f, (Next(rng) - 0.5f) * 40f);

                _groups[made % groupCount].Add(local * Matrix4x4.TRS(pos, rot, scale));
                made++;
            }

            Vector3 center = transform.position + Vector3.up * (H * 0.5f);
            float span = 2f * (Mathf.Max(R, Radius) + ScatterRing) + 2f; // full-size bounds: covers tweens
            _worldBounds = new Bounds(center, new Vector3(span, Mathf.Max(H, Height) * 1.3f + 2f, span));
        }

        public bool TryFindNearest(Vector3 worldPos, out Pose pose)
        {
            return Find(worldPos, out pose, out _, out _);
        }

        public bool TryRemoveNearest(Vector3 worldPos, out Pose pose)
        {
            if (!Find(worldPos, out pose, out int group, out int index)) return false;
            var list = _groups[group];
            int last = list.Count - 1;
            list[index] = list[last];
            list.RemoveAt(last);
            return true;
        }

        private bool Find(Vector3 worldPos, out Pose pose, out int group, out int index)
        {
            pose = default;
            group = -1;
            index = -1;
            if (_groups == null) return false;
            float best = float.MaxValue;
            for (int g = 0; g < _groups.Length; g++)
            {
                var list = _groups[g];
                for (int i = 0; i < list.Count; i++)
                {
                    Vector3 p = list[i].GetColumn(3);
                    float d = (p - worldPos).sqrMagnitude;
                    if (d < best) { best = d; group = g; index = i; }
                }
            }
            if (group < 0) return false;
            var m = _groups[group][index];
            pose = new Pose(m.GetColumn(3), m.rotation);
            return true;
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (_groups == null || cam == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            Mesh mesh = BananaMesh;
            if (mesh == null)
            {
                if (_fallbackMesh == null)
                {
                    _fallbackMesh = ProceduralBananaMesh.Build(ProceduralBananaMesh.Lod1Segments);
                    _fallbackMesh.hideFlags = HideFlags.HideAndDontSave;
                }
                mesh = _fallbackMesh;
            }

            var groups = DrawGroups();
            for (int g = 0; g < groups.Length; g++)
            {
                var list = groups[g];
                if (list.Count == 0) continue;
                Material body = BodyMaterials != null && g < BodyMaterials.Length ? BodyMaterials[g] : null;
                if (body != null) Draw(cam, body, mesh, 0, list);
                if (TipMaterial != null && mesh.subMeshCount > 1) Draw(cam, TipMaterial, mesh, 1, list);
            }
        }

        /// <summary>The instance lists, or copies scaled by <see cref="DrawScale"/> (recomputed once per frame).</summary>
        private List<Matrix4x4>[] DrawGroups()
        {
            if (_drawScale == Vector3.one) return _groups;
            if (_drawFrame == Time.frameCount && _drawGroups != null) return _drawGroups;
            _drawFrame = Time.frameCount;
            if (_drawGroups == null || _drawGroups.Length != _groups.Length)
            {
                _drawGroups = new List<Matrix4x4>[_groups.Length];
                for (int i = 0; i < _groups.Length; i++) _drawGroups[i] = new List<Matrix4x4>(_groups[i].Count);
            }
            Vector3 pivot = transform.position;
            Matrix4x4 m = Matrix4x4.Translate(pivot) * Matrix4x4.Scale(new Vector3(_drawScale.x, _drawScale.y, _drawScale.x))
                          * Matrix4x4.Translate(-pivot);
            for (int g = 0; g < _groups.Length; g++)
            {
                var src = _groups[g];
                var dst = _drawGroups[g];
                dst.Clear();
                for (int i = 0; i < src.Count; i++) dst.Add(m * src[i]);
            }
            return _drawGroups;
        }

        private void Draw(Camera cam, Material mat, Mesh mesh, int submesh, List<Matrix4x4> list)
        {
            var rp = new RenderParams(mat)
            {
                camera = cam,
                worldBounds = _worldBounds,
                layer = gameObject.layer,
                shadowCastingMode = CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
            };
            for (int start = 0; start < list.Count; start += BatchSize)
            {
                int n = Mathf.Min(BatchSize, list.Count - start);
                Graphics.RenderMeshInstanced(rp, mesh, submesh, list, n, start);
            }
        }

        private static float Next(System.Random rng) => (float)rng.NextDouble();

        private static Vector3 RandomUnit(System.Random rng)
        {
            float z = Next(rng) * 2f - 1f;
            float a = Next(rng) * Mathf.PI * 2f;
            float r = Mathf.Sqrt(1f - z * z);
            return new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), z);
        }
    }
}
