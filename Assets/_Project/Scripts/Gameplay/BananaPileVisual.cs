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
    /// The shell follows an irregular <see cref="PileShape"/> (mounds and dents). Under it, extra "deep" layers
    /// are generated into a coarse xz grid and only the cells near each camera are drawn, so gaps and dug-out
    /// spots show more bananas instead of the core dome; deep bananas plucked near a dug spot are replaced at once
    /// (the pile behind always looks full).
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

        [Header("Shape")]
        [Tooltip("Mound/dent strength of the irregular heap (0 = smooth half-ellipsoid). Also used by the core dome builder.")]
        [Range(0f, 0.5f)] public float BumpAmount = 0.28f;
        public int ShapeSeed = 4242;

        [Header("Deep layers (near camera only)")]
        [Range(0, 4)] public int DeepLayers = 2;
        [Tooltip("Instances per deep layer relative to the shell count.")]
        [Range(0f, 1.5f)] public float DeepDensity = 0.85f;
        public float DeepLayerSpacing = 0.28f;
        [Tooltip("Deep cells farther than this from the camera (xz) are not drawn.")]
        public float DeepDrawRadius = 8f;
        public float DeepCellSize = 2.5f;
        [Tooltip("When the nearest shell banana is farther than this, a closer deep banana is plucked instead (and replaced).")]
        public float DeepTakeDistance = 0.45f;

        private sealed class DeepCell
        {
            public Vector3 Centre;
            public List<Matrix4x4>[] Groups;
        }

        private sealed class DeepDrawCache
        {
            public int Version = -1;
            public Vector2Int Cell;
            public Vector3 DrawScale;
            public List<Matrix4x4>[] Groups;
        }

        private readonly Dictionary<Vector2Int, DeepCell> _deep = new Dictionary<Vector2Int, DeepCell>();
        private readonly Dictionary<Camera, DeepDrawCache> _deepCaches = new Dictionary<Camera, DeepDrawCache>();
        private int _deepVersion;
        private int _deepCount;
        private System.Random _refillRng = new System.Random(1);
        private PileShape _shape;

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

        /// <summary>Deep-layer instances (all cells, drawn only near cameras).</summary>
        public int DeepInstanceCount => _deepCount;

        /// <summary>The heap shape used for the shell (and by the core dome builder).</summary>
        public PileShape Shape => _shape ??= new PileShape(ShapeSeed, BumpAmount);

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
            _deep.Clear();
            _deepCount = 0;
            _deepVersion++;
            _shape = new PileShape(ShapeSeed, BumpAmount);

            _drawGroups = null;
            _drawFrame = -1;
            float shape = Application.isPlaying ? _shapeScale : 1f;
            int count = _single || shape <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(Count * shape * shape));
            float R = Mathf.Max(0.01f, Radius * shape), H = Mathf.Max(0.01f, Height * shape);
            Matrix4x4 local = transform.localToWorldMatrix;

            var rng = new System.Random(Seed);
            Scatter(rng, count, R, H, shape, 0f, ShellThickness, ScatterFraction, local, groupCount, (m, g) => _groups[g].Add(m));

            if (count > 0 && DeepLayers > 0 && DeepDensity > 0f)
            {
                int perLayer = Mathf.RoundToInt(count * DeepDensity);
                for (int layer = 0; layer < DeepLayers; layer++)
                {
                    var lr = new System.Random(Seed * 31 + layer + 1);
                    float from = ShellThickness + layer * DeepLayerSpacing;
                    Scatter(lr, perLayer, R, H, shape, from, DeepLayerSpacing, 0f, local, groupCount, (m, g) => AddDeep(m, g, groupCount));
                }
            }

            Vector3 center = transform.position + Vector3.up * (H * 0.5f);
            float bump = 1f + BumpAmount * 1.5f;
            float span = 2f * (Mathf.Max(R, Radius) * bump + ScatterRing) + 2f; // full-size bounds: covers tweens
            _worldBounds = new Bounds(center, new Vector3(span, Mathf.Max(H, Height) * bump * 1.3f + 2f, span));
        }

        /// <summary>
        /// Places <paramref name="count"/> bananas area-uniformly on the heap surface, sunk between
        /// <paramref name="depthFrom"/> and depthFrom + <paramref name="depthRange"/> below it (pile-local → world via
        /// <paramref name="local"/>). A <paramref name="scatter"/> fraction lies flat on the sand around the base.
        /// </summary>
        private void Scatter(System.Random rng, int count, float R, float H, float shape, float depthFrom, float depthRange,
                             float scatter, Matrix4x4 local, int groupCount, System.Action<Matrix4x4, int> add)
        {
            float ring = ScatterRing * Mathf.Max(0.3f, shape);
            float maxK = 1f + BumpAmount * 1.6f;
            float maxArea = R * R * H / Mathf.Min(R, H) * maxK * maxK; // area-element bound for rejection sampling
            Vector3 scale = Vector3.one * Scale;
            var heap = Shape;

            for (int made = 0, guard = 0; made < count && guard < count * 50; guard++)
            {
                Vector3 pos, normal;
                if (scatter > 0f && Next(rng) < scatter)
                {
                    float a = Next(rng) * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float rr = R * (1f + heap.Offset(dir)) + Next(rng) * ring;
                    pos = new Vector3(dir.x * rr, 0.02f, dir.z * rr);
                    normal = Vector3.up;
                }
                else
                {
                    Vector3 d = RandomUnit(rng);
                    d.y = Mathf.Abs(d.y);
                    if (d.y < 0.02f) continue;
                    float k = 1f + heap.Offset(d);
                    float area = R * R * H * k * k * Mathf.Sqrt(
                        d.x * d.x / (R * R) + d.y * d.y / (H * H) + d.z * d.z / (R * R));
                    if (Next(rng) * maxArea > area) continue;
                    Vector3 p = new Vector3(d.x * R * k, d.y * H * k, d.z * R * k);
                    normal = heap.Normal(d, R, H);
                    float u = Next(rng);
                    float depth = depthFrom + depthRange * (depthFrom > 0f ? u : u * u);
                    pos = p - normal * depth + normal * 0.015f;
                    if (pos.y < 0.03f) continue; // deep layers near the rim would poke through the sand
                }

                Vector3 tangent = Vector3.Cross(normal, RandomUnit(rng));
                if (tangent.sqrMagnitude < 1e-6f) continue;
                tangent.Normalize();
                Quaternion rot = Quaternion.LookRotation(Vector3.Cross(tangent, normal), normal)
                                 * Quaternion.Euler(Next(rng) * 360f, 0f, (Next(rng) - 0.5f) * (depthFrom > 0f ? 70f : 40f));

                // Tint in patches (riper / greener / browner areas) instead of evenly mixed: the pile reads less uniform.
                float patch = Mathf.PerlinNoise(pos.x * 0.11f + 31.7f, pos.z * 0.11f + pos.y * 0.17f + 7.3f);
                float pick = Mathf.Clamp01(patch * 1.6f - 0.3f + (Next(rng) - 0.5f) * 0.55f);
                int group = Mathf.Min(groupCount - 1, (int)(pick * groupCount));
                add(local * Matrix4x4.TRS(pos, rot, scale), group);
                made++;
            }
        }

        private Vector2Int CellOf(Vector3 worldPos)
        {
            Vector3 p = worldPos - transform.position;
            float c = Mathf.Max(0.5f, DeepCellSize);
            return new Vector2Int(Mathf.FloorToInt(p.x / c), Mathf.FloorToInt(p.z / c));
        }

        private void AddDeep(Matrix4x4 m, int group, int groupCount)
        {
            Vector3 p = m.GetColumn(3);
            var key = CellOf(p);
            if (!_deep.TryGetValue(key, out var cell))
            {
                float c = Mathf.Max(0.5f, DeepCellSize);
                cell = new DeepCell
                {
                    Centre = transform.position + new Vector3((key.x + 0.5f) * c, 0f, (key.y + 0.5f) * c),
                    Groups = new List<Matrix4x4>[groupCount],
                };
                for (int i = 0; i < groupCount; i++) cell.Groups[i] = new List<Matrix4x4>();
                _deep.Add(key, cell);
            }
            cell.Groups[group].Add(m);
            _deepCount++;
        }

        public bool TryFindNearest(Vector3 worldPos, out Pose pose)
        {
            return Find(worldPos, out pose, out _, out _);
        }

        public bool TryRemoveNearest(Vector3 worldPos, out Pose pose)
        {
            bool shell = Find(worldPos, out pose, out int group, out int index);
            float shellDist = shell ? Vector3.Distance(pose.position, worldPos) : float.MaxValue;
            // Dug into the shell here: pluck the deep banana right behind instead, and put a fresh one in its place
            // so the pile never looks hollow.
            if (shellDist > DeepTakeDistance && TryTakeDeep(worldPos, shellDist, out Pose deepPose))
            {
                pose = deepPose;
                return true;
            }
            if (!shell) return false;
            var list = _groups[group];
            int last = list.Count - 1;
            list[index] = list[last];
            list.RemoveAt(last);
            return true;
        }

        private bool TryTakeDeep(Vector3 worldPos, float maxDist, out Pose pose)
        {
            pose = default;
            if (_deep.Count == 0) return false;
            var centre = CellOf(worldPos);
            List<Matrix4x4> bestList = null;
            int bestIndex = -1;
            float best = maxDist * maxDist;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (!_deep.TryGetValue(centre + new Vector2Int(dx, dz), out var cell)) continue;
                    foreach (var list in cell.Groups)
                        for (int i = 0; i < list.Count; i++)
                        {
                            float d = ((Vector3)list[i].GetColumn(3) - worldPos).sqrMagnitude;
                            if (d < best) { best = d; bestList = list; bestIndex = i; }
                        }
                }
            if (bestList == null) return false;
            var m = bestList[bestIndex];
            Vector3 pos = m.GetColumn(3);
            pose = new Pose(pos, m.rotation);
            // Replacement: same spot, new orientation (spun about its own up axis).
            float spin = (float)_refillRng.NextDouble() * 360f;
            bestList[bestIndex] = m * Matrix4x4.Rotate(Quaternion.Euler(0f, spin, 0f));
            _deepVersion++;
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

            DrawLists(cam, mesh, DrawGroups(), CastShadows);
            if (_deep.Count > 0) DrawLists(cam, mesh, DeepDrawGroups(cam), false);
        }

        private void DrawLists(Camera cam, Mesh mesh, List<Matrix4x4>[] groups, bool shadows)
        {
            for (int g = 0; g < groups.Length; g++)
            {
                var list = groups[g];
                if (list.Count == 0) continue;
                Material body = BodyMaterials != null && g < BodyMaterials.Length ? BodyMaterials[g] : null;
                if (body != null) Draw(cam, body, mesh, 0, list, shadows);
                if (TipMaterial != null && mesh.subMeshCount > 1) Draw(cam, TipMaterial, mesh, 1, list, shadows);
            }
        }

        private Matrix4x4 DrawMatrix()
        {
            Vector3 pivot = transform.position;
            return Matrix4x4.Translate(pivot) * Matrix4x4.Scale(new Vector3(_drawScale.x, _drawScale.y, _drawScale.x))
                   * Matrix4x4.Translate(-pivot);
        }

        /// <summary>Deep-layer instances of the cells near <paramref name="cam"/>, cached per camera until it changes cell.</summary>
        private List<Matrix4x4>[] DeepDrawGroups(Camera cam)
        {
            var id = cam;
            if (!_deepCaches.TryGetValue(id, out var cache))
            {
                cache = new DeepDrawCache();
                _deepCaches.Add(id, cache);
            }
            Matrix4x4 m = DrawMatrix();
            Vector3 camLocal = m.inverse.MultiplyPoint3x4(cam.transform.position); // into unscaled pile space
            var cellKey = CellOf(camLocal);
            if (cache.Version == _deepVersion && cache.Cell == cellKey && cache.DrawScale == _drawScale && cache.Groups != null)
                return cache.Groups;

            int groupCount = _groups.Length;
            if (cache.Groups == null || cache.Groups.Length != groupCount)
            {
                cache.Groups = new List<Matrix4x4>[groupCount];
                for (int i = 0; i < groupCount; i++) cache.Groups[i] = new List<Matrix4x4>();
            }
            foreach (var l in cache.Groups) l.Clear();
            bool scaled = _drawScale != Vector3.one;
            float reach = DeepDrawRadius + DeepCellSize * 0.71f;
            foreach (var cell in _deep.Values)
            {
                float dx = cell.Centre.x - camLocal.x, dz = cell.Centre.z - camLocal.z;
                if (dx * dx + dz * dz > reach * reach) continue;
                for (int g = 0; g < groupCount && g < cell.Groups.Length; g++)
                {
                    var src = cell.Groups[g];
                    var dst = cache.Groups[g];
                    if (!scaled) dst.AddRange(src);
                    else for (int i = 0; i < src.Count; i++) dst.Add(m * src[i]);
                }
            }
            cache.Version = _deepVersion;
            cache.Cell = cellKey;
            cache.DrawScale = _drawScale;
            return cache.Groups;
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
            Matrix4x4 m = DrawMatrix();
            for (int g = 0; g < _groups.Length; g++)
            {
                var src = _groups[g];
                var dst = _drawGroups[g];
                dst.Clear();
                for (int i = 0; i < src.Count; i++) dst.Add(m * src[i]);
            }
            return _drawGroups;
        }

        private void Draw(Camera cam, Material mat, Mesh mesh, int submesh, List<Matrix4x4> list, bool shadows)
        {
            var rp = new RenderParams(mat)
            {
                camera = cam,
                worldBounds = _worldBounds,
                layer = gameObject.layer,
                shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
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
