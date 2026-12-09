using System.Collections.Generic;
using BillionBananas.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// The banana mountain (2026-12 "dağ" rework, plan Docs/Plans/2026-12-06-dag-yigin.md).
    /// <list type="bullet">
    /// <item><b>Skin:</b> one banana-textured mesh over a <see cref="PileHeightField"/> (shape from
    /// <see cref="PileShape.MountainHeight"/>), split into chunks, sunk below the banana shell band: it only fills the
    /// gaps between bananas and casts the mountain's shadow.</item>
    /// <item><b>Bananas:</b> every banana of the shell band is a real instance, generated per small xz cell from a
    /// seeded hash (vertical banana columns; a banana is shown when it lies in the band just under the current
    /// surface). Near the camera (flat &lt; <see cref="NearCutRadius"/>) with the full mesh and, within
    /// <see cref="DeepDrawRadius"/>, the whole stack; beyond that the far layer (BananaPileVisual.Far.cs) draws the
    /// same bananas over the whole mountain on the GPU.</item>
    /// <item><b>Digging:</b> <see cref="TryRemoveNearest"/> removes the nearest banana for good (remembered per cell)
    /// and removes its volume from the height field: a spot dug often becomes a crater in the skin (visible from
    /// afar), the collider and the banana band (deeper bananas show up in it).</item>
    /// </list>
    /// The walkable collider (play mode) is built from the same field, under <see cref="ColliderParent"/>.
    /// The pile is assumed unrotated and unscaled (pile-local = world offset from transform.position).
    /// </summary>
    [ExecuteAlways]
    public sealed partial class BananaPileVisual : MonoBehaviour
    {
        private const int BatchSize = 1023;
        private const int IdLayers = 4096; // banana id = column * IdLayers + layer

        public Mesh BananaMesh;
        [Tooltip("One material per tint variant (instancing enabled). Used for submesh 0 (peel).")]
        public Material[] BodyMaterials = new Material[0];
        [Tooltip("Submesh 1 (stem/tip).")]
        public Material TipMaterial;
        [Tooltip("Unripe / golden / emerald look; each pile banana's kind is rolled from its seed (empty = all normal).")]
        public BananaKindArt KindArt;
        public float Scale = 1f;
        public int Seed = 12345;
        [Tooltip("Instanced bananas cast shadows (the skin casts the mountain shadow either way).")]
        public bool CastShadows;

        [Header("Mountain")]
        public float Radius = 60f;
        public float Height = 40f;
        [Tooltip("Summit/dent strength of the mountain (0 = smooth cone).")]
        [Range(0f, 0.5f)] public float BumpAmount = 0.28f;
        public int ShapeSeed = 4242;
        [Tooltip("Height field / skin / collider grid spacing (m).")]
        public float GridStep = 0.5f;
        [Tooltip("Banana-textured skin material (BillionBananas/PileSkin).")]
        public Material SkinMaterial;
        public bool SkinShadows = true;
        [Tooltip("Skin vertex tint where bananas are drawn above it (gaps read as shadow).")]
        public Color NearSkinTint = new Color(0.9f, 0.78f, 0.5f);
        [Tooltip("Darkening of hollows / brightening of crests on the skin (per 1/m curvature).")]
        public float CavityShading = 0.6f;
        [Tooltip("Skin depth below the surface where no instanced bananas are drawn.")]
        public float SkinInset = 0.08f;
        [Tooltip("Walkable collider depth below the surface (feet sink a little into the top bananas).")]
        public float ColliderInset = 0.1f;
        [Tooltip("Parent of the generated collider (must be under the BananaPile for raycasts). Default: this.")]
        public Transform ColliderParent;

        [Header("Near bananas")]
        [Tooltip("Banana columns per m² (xz). Volume density = ColumnDensity / LayerSpacing.")]
        public float ColumnDensity = 12f;
        public float LayerSpacing = 0.13f;
        [Tooltip("Banana band shown everywhere (m below the surface); only this band can be taken.")]
        public float ShellDepth = 0.35f;
        [Tooltip("Full banana stack drawn near the camera (m below the surface).")]
        public float StackDepth = 1.15f;
        public float NearCellSize = 2.5f;
        public float DeepDrawRadius = 8f;
        [Tooltip("Unused (2026-12-09): near cells always use the full mesh; the far layer starts at NearCutRadius.")]
        public float FullMeshRadius = 11f;
        [Tooltip("Extra skin depth below the deepest drawn banana.")]
        public float CoreGap = 0.08f;

        [Header("Digging")]
        [Tooltip("Spread of one take's volume over the surface (m).")]
        public float DigSigma = 0.45f;
        [Tooltip("Heap volume per banana (m³); ≈ LayerSpacing / ColumnDensity.")]
        public float BananaVolume = 0.011f;

        /// <summary>A taken banana stays gone while it is this close under the current surface (m).</summary>
        public float TakenHiddenDepth => Mathf.Max(0.03f, LayerSpacing) * 1.5f;

        // ---------------------------------------------------------------- state
        private sealed class NearCell
        {
            public Vector3 Centre; // pile-local
            public bool HasDeep;
            public int LastUsed;
            // Shell: the takeable top band. Wall: the rest of the drawn band (steep slopes, crater walls), drawn like
            // the shell but never taken by TryRemoveNearest. Deep: the stack under it, drawn near the camera only.
            public List<Matrix4x4>[] Shell, Wall, Deep;
            public List<int>[] ShellIds, WallIds, DeepIds;

            public NearCell(int groups)
            {
                Shell = New<Matrix4x4>(groups); Wall = New<Matrix4x4>(groups); Deep = New<Matrix4x4>(groups);
                ShellIds = New<int>(groups); WallIds = New<int>(groups); DeepIds = New<int>(groups);
            }

            public int Count
            {
                get
                {
                    int n = 0;
                    for (int g = 0; g < Shell.Length; g++) n += Shell[g].Count + Wall[g].Count + Deep[g].Count;
                    return n;
                }
            }
        }

        private sealed class DrawCache
        {
            public int Version = -1;
            public Vector3Int Quant;
            public Vector3 DrawScale;
            public List<Matrix4x4>[] Near, Far;
        }

        private sealed class Chunk
        {
            public int I0, J0;           // first grid vertex
            public Mesh Mesh;
            public Vector3[] V;
            public Vector3[] N;
            public Color32[] C;
            public Bounds LocalBounds;
            public bool Deformed, Dirty;
            public MeshCollider Collider;
            public Mesh ColliderMesh;
            public bool ColliderDirty;
        }

        private PileShape _shape;
        private PileHeightField _field;
        private Chunk[] _chunks = new Chunk[0];
        private static int[] _gridTris;
        private GameObject _colliderRoot;
        private float _colliderTimer;

        private readonly Dictionary<Vector2Int, NearCell> _cells = new Dictionary<Vector2Int, NearCell>();
        private readonly Dictionary<Vector2Int, HashSet<int>> _removed = new Dictionary<Vector2Int, HashSet<int>>();
        private readonly Dictionary<Vector2Int, float> _cellDig = new Dictionary<Vector2Int, float>();
        private const float RegenDig = 0.04f;
        private readonly Dictionary<Camera, DrawCache> _caches = new Dictionary<Camera, DrawCache>();
        private int _version;
        private int _groupCount = 1;
        private KindGroups _kinds;

        private float _shapeScale = 1f;
        private bool _single;
        private readonly List<Matrix4x4> _singleList = new List<Matrix4x4>(1);
        private Vector3 _drawScale = Vector3.one;
        private Mesh _fallbackMesh;
        private Mesh _farMesh;

        private Vector3 _skinFocus = new Vector3(1e6f, 0f, 0f);
        private bool _skinFocusValid;

        // ---------------------------------------------------------------- public API
        /// <summary>Instances generated around the cameras (plus the lone last banana).</summary>
        public int InstanceCount
        {
            get
            {
                int n = _singleList.Count;
                foreach (var c in _cells.Values) n += c.Count;
                return n;
            }
        }

        /// <summary>The current height field (null when the pile is empty or a single banana).</summary>
        public PileHeightField Field => _field;

        /// <summary>Peak height of the shown stage (m above the pile base).</summary>
        public float PeakHeight => _field != null ? _field.Peak : 0f;

        /// <summary>Footprint radius of the shown stage (m).</summary>
        public float FootRadius => _field != null ? _field.FootRadius : 0f;

        /// <summary>Generated walkable collider root (play mode), or null.</summary>
        public GameObject ColliderRoot => _colliderRoot;

        public int SkinChunkCount
        {
            get
            {
                int n = 0;
                foreach (var c in _chunks) if (c != null) n++;
                return n;
            }
        }

        /// <summary>The heap shape (shared with the height field).</summary>
        public PileShape Shape => _shape ??= new PileShape(ShapeSeed, BumpAmount);

        /// <summary>Current surface height (world y) at the world position's xz; the base y outside the heap.</summary>
        public float SurfaceHeight(Vector3 worldPos)
        {
            Vector3 p = worldPos - transform.position;
            return transform.position.y + (_field != null ? _field.Height(p.x, p.z) : 0f);
        }

        /// <summary>Undug surface height (world y) at the world position's xz.</summary>
        public float BaseSurfaceHeight(Vector3 worldPos)
        {
            Vector3 p = worldPos - transform.position;
            return transform.position.y + (_field != null ? _field.BaseHeight(p.x, p.z) : 0f);
        }

        /// <summary>
        /// Runtime size of the heap relative to the serialized Radius/Height (pile stages, Optimizasyon L1). Rebuilds
        /// (digs are reset: known limit).
        /// </summary>
        public float ShapeScale => _shapeScale;

        public void SetShapeScale(float scale)
        {
            _shapeScale = Mathf.Max(0f, scale);
            _single = false;
            Rebuild();
        }

        /// <summary>Only one banana, lying on the sand at the given height (the "last banana" stage).</summary>
        public void SetSingleBanana(float topHeight)
        {
            _single = true;
            _shapeScale = 0f;
            Rebuild();
            _singleList.Add(Matrix4x4.TRS(transform.position + new Vector3(0f, topHeight, 0f), Quaternion.Euler(0f, 35f, 0f),
                Vector3.one * Scale));
        }

        /// <summary>
        /// Visual-only scale about the pile base (x = horizontal, y = vertical), for stage transition tweens.
        /// Does not move the bananas used by <see cref="TryRemoveNearest"/> nor the collider.
        /// </summary>
        public Vector3 DrawScale
        {
            get => _drawScale;
            set => _drawScale = value;
        }

        // ---------------------------------------------------------------- lifecycle
        private void OnEnable()
        {
            Rebuild();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            DestroyColliders();
            DestroyFarTiles();
        }

        private void OnDestroy()
        {
            DestroyChunks();
            DestroyColliders();
            Kill(_fallbackMesh);
            Kill(_farMesh);
            Kill(_runtimeHighlight);
            Kill(_farLod1);
            Kill(_farLod2);
            DestroyFarTiles();
        }

        private bool _rebuildPending;

        private void OnValidate()
        {
            if (!isActiveAndEnabled) return;
            // Play mode builds collider GameObjects, which is not allowed inside OnValidate: defer to the next frame.
            if (Application.isPlaying) _rebuildPending = true;
            else Rebuild();
        }

        private static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        public void Rebuild()
        {
            _rebuildPending = false;
            _kinds = new KindGroups(BodyMaterials, KindArt);
            _groupCount = _kinds.Count;
            _cells.Clear();
            _removed.Clear();
            _cellDig.Clear();
            _caches.Clear();
            _singleList.Clear();
            _version++;
            _shape = new PileShape(ShapeSeed, BumpAmount);
            DestroyChunks();
            DestroyColliders();
            _skinFocusValid = false;

            float s = Application.isPlaying ? _shapeScale : 1f;
            if (_single || s <= 0f)
            {
                _field = null;
                DestroyFarTiles();
                return;
            }
            float R = Mathf.Max(0.05f, Radius * s), H = Mathf.Max(0.05f, Height * s);
            float step = Mathf.Clamp(GridStep * Mathf.Max(0.35f, s), 0.08f, GridStep);
            _field = new PileHeightField(_shape, R, H, step);
            BuildChunks();
            BuildFarTiles();
            if (Application.isPlaying) BuildColliders();
        }

        private void LateUpdate()
        {
            if (_rebuildPending)
            {
                _rebuildPending = false;
                Rebuild();
            }
            if (_colliderRoot == null) return;
            _colliderTimer -= Time.unscaledDeltaTime;
            if (_colliderTimer > 0f) return;
            bool any = false;
            foreach (var ch in _chunks)
            {
                if (ch == null || !ch.ColliderDirty || ch.Collider == null) continue;
                FillColliderMesh(ch);
                ch.Collider.sharedMesh = null;
                ch.Collider.sharedMesh = ch.ColliderMesh;
                ch.ColliderDirty = false;
                any = true;
            }
            if (any) _colliderTimer = 0.25f; // re-cook at most 4×/s while digging
        }

        // ---------------------------------------------------------------- skin + collider chunks
        private static List<T>[] New<T>(int n)
        {
            var a = new List<T>[n];
            for (int i = 0; i < n; i++) a[i] = new List<T>();
            return a;
        }

        private static int[] GridTris()
        {
            if (_gridTris != null) return _gridTris;
            const int n = PileHeightField.ChunkSteps, w = n + 1;
            var t = new int[n * n * 6];
            int k = 0;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * w + i, b = a + w;
                    t[k++] = a; t[k++] = b; t[k++] = a + 1;
                    t[k++] = a + 1; t[k++] = b; t[k++] = b + 1;
                }
            return _gridTris = t;
        }

        private void BuildChunks()
        {
            int n = _field.Chunks;
            _chunks = new Chunk[n * n];
            const int w = PileHeightField.ChunkSteps + 1;
            for (int cj = 0; cj < n; cj++)
                for (int ci = 0; ci < n; ci++)
                {
                    int i0 = ci * PileHeightField.ChunkSteps, j0 = cj * PileHeightField.ChunkSteps;
                    float maxH = 0f;
                    for (int b = 0; b < w; b++)
                        for (int a = 0; a < w; a++)
                            maxH = Mathf.Max(maxH, _field.VertexBase(i0 + a, j0 + b));
                    if (maxH <= 0f) continue;
                    var ch = new Chunk { I0 = i0, J0 = j0, V = new Vector3[w * w], N = new Vector3[w * w], C = new Color32[w * w] };
                    float x0 = _field.VertexX(i0), z0 = _field.VertexX(j0), size = PileHeightField.ChunkSteps * _field.Step;
                    float bottom = -(StackDepth + CoreGap) - 0.5f;
                    ch.LocalBounds = new Bounds(new Vector3(x0 + size * 0.5f, (maxH + bottom) * 0.5f + 0.25f, z0 + size * 0.5f),
                        new Vector3(size, maxH - bottom + 0.5f, size));
                    ch.Mesh = new Mesh { name = "PileSkin chunk", hideFlags = HideFlags.HideAndDontSave };
                    ch.Mesh.MarkDynamic();
                    FillSkin(ch, Vector3.zero, false);
                    ch.Mesh.SetVertices(ch.V);
                    ch.Mesh.SetNormals(ch.N);
                    ch.Mesh.SetColors(ch.C);
                    ch.Mesh.SetTriangles(GridTris(), 0, false);
                    ch.Mesh.bounds = ch.LocalBounds;
                    _chunks[cj * n + ci] = ch;
                }
        }

        private void DestroyChunks()
        {
            foreach (var ch in _chunks)
            {
                if (ch == null) continue;
                Kill(ch.Mesh);
                Kill(ch.ColliderMesh);
            }
            _chunks = new Chunk[0];
        }

        /// <summary>Skin depth below the surface at distance <paramref name="d"/> from the focus camera.</summary>
        private float SkinReach => DeepDrawRadius + 4f;

        /// <summary>1 where the whole banana stack is drawn (skin under it), 0 where only the shell band is.</summary>
        private float SkinNear(float d)
        {
            if (d <= DeepDrawRadius) return 1f;
            if (d <= DeepDrawRadius + 3f) return 1f - (d - DeepDrawRadius) / 3f;
            return 0f; // real bananas (near or far layer) cover the whole mountain
        }

        /// <summary>Skin vertices: surface minus a depth that grows near the focus (pile-local), normals, tint.</summary>
        private void FillSkin(Chunk ch, Vector3 focus, bool useFocus)
        {
            const int w = PileHeightField.ChunkSteps + 1;
            float shellDepth = ShellDepth + CoreGap;
            Color nearTint = NearSkinTint;
            bool dugAny = _field.DugVolume > 0f;
            bool deformed = false;
            int last = _field.Size - 1;
            for (int b = 0, k = 0; b < w; b++)
            {
                int j = ch.J0 + b;
                float z = _field.VertexX(j);
                for (int a = 0; a < w; a++, k++)
                {
                    int i = ch.I0 + a;
                    float x = _field.VertexX(i);
                    float h = _field.VertexHeight(i, j);
                    float baseDepth = FarMaterial != null ? shellDepth : SkinInset;
                    float depth = baseDepth, near = 0f;
                    if (useFocus)
                    {
                        float dx = x - focus.x, dy = h - focus.y, dz = z - focus.z;
                        float d2 = dx * dx + dy * dy + dz * dz;
                        if (d2 < SkinReach * SkinReach) near = SkinNear(Mathf.Sqrt(d2));
                        if (near > 0f)
                        {
                            // Under the whole near stack, which goes 1/ny deeper on slopes and down crater walls.
                            float ny = Mathf.Max(0.35f, _field.VertexNormal(i, j).y);
                            float wall = dugAny ? WallExtra(x, z, _field.VertexBase(i, j) - h) : 0f;
                            depth = Mathf.Lerp(baseDepth, StackDepth / ny + wall + CoreGap, near);
                        }
                    }
                    if (Mathf.Abs(depth - baseDepth) > 1e-4f) deformed = true;
                    ch.V[k] = new Vector3(x, h > 0f ? Mathf.Max(h - depth, -0.05f) : -0.05f, z);
                    ch.N[k] = _field.VertexNormal(i, j);
                    // Riper / greener patches far away; dark (shadow between bananas) where bananas are drawn on top.
                    float patch = Mathf.PerlinNoise(x * 0.045f + 11.3f, z * 0.045f + 4.1f);
                    patch = Mathf.Clamp01(patch * 1.5f - 0.25f + 0.35f * (Mathf.PerlinNoise(x * 0.16f + 2.2f, z * 0.16f + 8.8f) - 0.5f));
                    var far = Color.Lerp(new Color(0.84f, 0.97f, 0.72f), new Color(1f, 0.8f, 0.6f), patch); // greener ↔ riper
                    // Cavity shading: hollows between clumps darker, crests brighter (reads as shadowed heaps far away).
                    float lap = (_field.VertexHeight(Mathf.Min(i + 1, last), j) + _field.VertexHeight(Mathf.Max(i - 1, 0), j)
                                 + _field.VertexHeight(i, Mathf.Min(j + 1, last)) + _field.VertexHeight(i, Mathf.Max(j - 1, 0))
                                 - 4f * h) / (_field.Step * _field.Step);
                    float cavity = Mathf.Clamp(lap * CavityShading, -0.25f, 0.55f);
                    far *= 1f - cavity;
                    // Alpha → PileSkin: 0 where the near bananas are drawn over the skin (plain gap shadow), 1 where
                    // the skin is seen as bananas itself (textured).
                    far.a = 1f - near;
                    // Only the gaps between bananas show the skin: banana-shadow colour, with the same patches.
                    ch.C[k] = far * nearTint;
                }
            }
            ch.Deformed = deformed;
        }

        /// <summary>Re-deforms the skin chunks around the focus camera (pile-local position).</summary>
        private void UpdateSkin(Vector3 focus)
        {
            bool moved = !_skinFocusValid || (focus - _skinFocus).sqrMagnitude > 0.16f;
            if (moved)
            {
                _skinFocus = focus;
                _skinFocusValid = true;
            }
            float reach = SkinReach + 1f;
            foreach (var ch in _chunks)
            {
                if (ch == null) continue;
                bool inReach = ch.LocalBounds.SqrDistance(_skinFocus) < reach * reach;
                bool need = ch.Dirty || (moved && (inReach || ch.Deformed));
                if (!need) continue;
                FillSkin(ch, _skinFocus, true);
                ch.Mesh.SetVertices(ch.V);
                ch.Mesh.SetNormals(ch.N);
                ch.Mesh.SetColors(ch.C);
                ch.Mesh.bounds = ch.LocalBounds;
                ch.Dirty = false;
            }
        }

        private void BuildColliders()
        {
            var parent = ColliderParent != null ? ColliderParent : transform;
            _colliderRoot = new GameObject("PileCollider") { hideFlags = HideFlags.DontSave };
            _colliderRoot.layer = gameObject.layer;
            _colliderRoot.transform.SetParent(parent, false);
            _colliderRoot.transform.position = transform.position;
            _colliderRoot.transform.rotation = Quaternion.identity;
            foreach (var ch in _chunks)
            {
                if (ch == null) continue;
                var go = new GameObject("Chunk") { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
                go.transform.SetParent(_colliderRoot.transform, false);
                ch.ColliderMesh = new Mesh { name = "PileCollider chunk", hideFlags = HideFlags.HideAndDontSave };
                FillColliderMesh(ch);
                ch.Collider = go.AddComponent<MeshCollider>();
                ch.Collider.sharedMesh = ch.ColliderMesh;
            }
        }

        private void FillColliderMesh(Chunk ch)
        {
            const int w = PileHeightField.ChunkSteps + 1;
            var v = new Vector3[w * w];
            for (int b = 0, k = 0; b < w; b++)
                for (int a = 0; a < w; a++, k++)
                {
                    int i = ch.I0 + a, j = ch.J0 + b;
                    float h = _field.VertexHeight(i, j);
                    v[k] = new Vector3(_field.VertexX(i), h > 0f ? Mathf.Max(h - ColliderInset, -0.05f) : -0.05f, _field.VertexX(j));
                }
            bool first = ch.ColliderMesh.vertexCount == 0;
            ch.ColliderMesh.vertices = v;
            if (first) ch.ColliderMesh.SetTriangles(GridTris(), 0, false);
            ch.ColliderMesh.RecalculateBounds();
        }

        private void DestroyColliders()
        {
            if (_colliderRoot != null) Kill(_colliderRoot);
            _colliderRoot = null;
            foreach (var ch in _chunks)
            {
                if (ch == null) continue;
                ch.Collider = null;
                Kill(ch.ColliderMesh);
                ch.ColliderMesh = null;
                ch.ColliderDirty = false;
            }
        }

        // ---------------------------------------------------------------- near banana cells
        private Vector2Int CellOf(Vector3 local)
        {
            float c = Mathf.Max(0.5f, NearCellSize);
            return new Vector2Int(Mathf.FloorToInt(local.x / c), Mathf.FloorToInt(local.z / c));
        }

        private static uint Hash(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352dU;
            x ^= x >> 15; x *= 0x846ca68bU;
            x ^= x >> 16;
            return x;
        }

        private static float U01(uint h) => (h & 0xFFFFFF) / 16777216f;

        private NearCell GetCell(Vector2Int key, bool deep)
        {
            if (_cells.TryGetValue(key, out var cell) && (cell.HasDeep || !deep)) return cell;
            cell = Generate(key, deep);
            _cells[key] = cell;
            return cell;
        }

        /// <summary>
        /// Bananas of one cell: seeded vertical columns; banana j of a column sits at a fixed depth below the
        /// <i>undug</i> surface, and is shown when it lies in the band under the <i>current</i> surface and was not
        /// taken. Digging lowers the surface, so the band (and the crater lining) moves down by itself.
        /// </summary>
        private static readonly Vector2[] WallDirs =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(0.7071f, 0.7071f), new Vector2(-0.7071f, -0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(0.7071f, -0.7071f),
        };

        private float WallReach => 2.5f / Mathf.Sqrt(Mathf.Max(1f, ColumnDensity)); // ~2.5 column spacings

        /// <summary>How much deeper than this spot (dug depth <paramref name="selfDug"/>) the pile was dug within
        /// <see cref="WallReach"/>: a crater wall's bananas (and the skin under them) must reach that much lower.</summary>
        private float WallExtra(float x, float z, float selfDug)
        {
            float r = WallReach, wall = 0f;
            for (int k = 0; k < 8; k++)
            {
                float sx = x + WallDirs[k].x * r, sz = z + WallDirs[k].y * r;
                wall = Mathf.Max(wall, _field.BaseHeight(sx, sz) - _field.Height(sx, sz) - selfDug);
            }
            return wall;
        }

        private NearCell Generate(Vector2Int key, bool deep)
        {
            var cell = new NearCell(_groupCount) { HasDeep = deep };
            float c = Mathf.Max(0.5f, NearCellSize);
            float x0 = key.x * c, z0 = key.y * c;
            cell.Centre = new Vector3(x0 + c * 0.5f, _field != null ? _field.Height(x0 + c * 0.5f, z0 + c * 0.5f) : 0f, z0 + c * 0.5f);
            if (_field == null) return cell;
            _removed.TryGetValue(key, out var removed);
            uint cs = Hash((uint)Seed ^ Hash((uint)key.x * 73856093U ^ (uint)key.y * 19349663U));
            int cols = Mathf.RoundToInt(c * c * ColumnDensity);
            float sp = Mathf.Max(0.03f, LayerSpacing);
            bool dugAny = _field.DugVolume > 0f;
            Vector3 origin = transform.position;
            Vector3 scale = Vector3.one * Scale;
            for (int col = 0; col < cols; col++)
            {
                uint h0 = Hash(cs + (uint)col * 0x9E3779B9U);
                uint h1 = Hash(h0), h2 = Hash(h1);
                float x = x0 + U01(h0) * c, z = z0 + U01(h1) * c, phase = U01(h2);
                float hb = _field.BaseHeight(x, z);
                if (hb <= 0.05f) continue;
                float h = _field.Height(x, z);
                Vector3 n = _field.Normal(x, z);
                float ny = Mathf.Max(0.35f, n.y);
                // Steep crater walls: a column must reach down as far as its neighbours were dug deeper than it,
                // otherwise the wall face between the rim column and the crater floor has no bananas and the skin
                // shows through. (Only the dug part counts: the undug slope is already covered by the 1/ny band.)
                float wall = dugAny ? WallExtra(x, z, hb - h) : 0f;
                float takeBottom = h - ShellDepth / Mathf.Max(0.7f, n.y);
                float shellBottom = Mathf.Min(takeBottom, h - ShellDepth / ny - wall);
                float bottom = Mathf.Max(0.03f, deep ? h - StackDepth / ny - wall : shellBottom);
                int jFirst = Mathf.Max(0, Mathf.CeilToInt((hb - (h - 0.02f)) / sp - phase));
                int jLast = Mathf.Min(IdLayers - 1, Mathf.FloorToInt((hb - bottom) / sp - phase));
                Vector3 t1 = Vector3.Cross(n, Vector3.forward).normalized;
                Vector3 t2 = Vector3.Cross(n, t1);
                for (int j = jFirst; j <= jLast; j++)
                {
                    int id = col * IdLayers + j;
                    float y = hb - (phase + j) * sp;
                    if (removed != null && removed.Contains(id))
                    {
                        // A taken banana leaves a gap only in the top layers. The height field spreads each take as a
                        // Gaussian, wider than the bananas actually taken, so deeper gaps add up to bare patches and
                        // whole bare crater walls (the skin shows): there the height field says the volume is still
                        // bananas, so they come back (and could be taken again; the count lives in EconomyState).
                        if (y >= h - TakenHiddenDepth) continue;
                        removed.Remove(id);
                    }
                    bool shell = y >= shellBottom;
                    bool top = y >= takeBottom;
                    uint b = Hash(h2 ^ ((uint)j * 0x85EBCA6BU));
                    float jx = (U01(b) - 0.5f) * 0.2f; b = Hash(b);
                    float jz = (U01(b) - 0.5f) * 0.2f; b = Hash(b);
                    float ang = U01(b) * Mathf.PI * 2f; b = Hash(b);
                    float roll = U01(b) * 360f; b = Hash(b);
                    float tilt = (U01(b) - 0.5f) * (shell ? 40f : 70f); b = Hash(b);
                    var pos = new Vector3(x + jx, y, z + jz);
                    Vector3 tangent = t1 * Mathf.Cos(ang) + t2 * Mathf.Sin(ang);
                    Quaternion rot = Quaternion.LookRotation(Vector3.Cross(tangent, n), n) * Quaternion.Euler(roll, 0f, tilt);
                    // Tint in patches (riper / greener / browner areas) instead of evenly mixed.
                    float patch = Mathf.PerlinNoise(pos.x * 0.11f + 31.7f, pos.z * 0.11f + pos.y * 0.17f + 7.3f);
                    float pick = Mathf.Clamp01(patch * 1.6f - 0.3f + (U01(b) - 0.5f) * 0.55f);
                    int normals = _kinds.Normals;
                    int g = Mathf.Min(normals - 1, (int)(pick * normals));
                    if (_kinds.Art != null)
                    {
                        // Kind: own hash stream (the pose stays as before); green bananas grow in patches (0–2× share).
                        uint kb = Hash(b ^ 0x68E31DA4U);
                        float green = Mathf.PerlinNoise(pos.x * 0.07f + 113.1f, pos.z * 0.07f + pos.y * 0.09f + 57.9f);
                        var kind = BananaKinds.Roll(U01(kb), Mathf.Clamp01((green - 0.3f) / 0.4f) * 2f);
                        g = _kinds.GroupOf(kind, g);
                    }
                    var m = Matrix4x4.TRS(origin + pos, rot, scale);
                    if (top) { cell.Shell[g].Add(m); cell.ShellIds[g].Add(id); }
                    else if (shell) { cell.Wall[g].Add(m); cell.WallIds[g].Add(id); }
                    else { cell.Deep[g].Add(m); cell.DeepIds[g].Add(id); }
                }
            }
            return cell;
        }

        public bool TryFindNearest(Vector3 worldPos, out Pose pose)
        {
            return FindNearest(worldPos, out pose, out _, out _, out _, out _, out _);
        }

        /// <summary>
        /// Kinds of every generated banana (shell, wall and deep stack) in the near cells within
        /// <paramref name="radius"/> metres of the pile centre — tests / debug.
        /// </summary>
        public BananaCounts CountKinds(float radius)
        {
            var counts = new BananaCounts();
            if (_field == null) return counts;
            float c = Mathf.Max(0.5f, NearCellSize);
            int r = Mathf.CeilToInt(radius / c);
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    var cell = Generate(new Vector2Int(dx, dz), true);
                    for (int g = 0; g < cell.Shell.Length; g++)
                        counts.Add(_kinds.KindOf(g), cell.Shell[g].Count + cell.Wall[g].Count + cell.Deep[g].Count);
                }
            return counts;
        }

        /// <summary>Kind of the instancing group <paramref name="group"/> (normal tint variants, then the kinds).</summary>
        public BananaKind KindOfGroup(int group) => _kinds.KindOf(group);

        /// <summary>
        /// Takes the banana nearest to <paramref name="worldPos"/> out of the pile for good and digs its volume out of
        /// the height field. Repeated takes at one spot dig a growing crater (lined with deeper bananas).
        /// </summary>
        public bool TryRemoveNearest(Vector3 worldPos, out Pose pose) => TryRemoveNearest(worldPos, out pose, out _);

        /// <summary>As <see cref="TryRemoveNearest(Vector3, out Pose)"/>; also returns the taken banana's kind.</summary>
        public bool TryRemoveNearest(Vector3 worldPos, out Pose pose, out BananaKind kind)
        {
            kind = BananaKind.Normal;
            if (!FindNearest(worldPos, out pose, out var key, out var list, out var ids, out int index, out int group)) return false;
            kind = _kinds.KindOf(group);
            RemoveAt(key, list, ids, index, pose);
            return true;
        }

        /// <summary>
        /// Takes the best banana around <paramref name="worldPos"/> for a choosy picker (monkey workers):
        /// kinds with <paramref name="priority"/> &lt; 0 are left in the pile, a higher priority beats a shorter
        /// distance. Searches the same 5 × 5 near cells as <see cref="TryRemoveNearest(Vector3, out Pose, out BananaKind)"/>.
        /// </summary>
        public bool TryRemoveBest(Vector3 worldPos, System.Func<BananaKind, int> priority, out Pose pose, out BananaKind kind)
        {
            pose = default;
            kind = BananaKind.Normal;
            if (_field == null || priority == null) return false;
            var centre = CellOf(worldPos - transform.position);
            int bestPrio = -1;
            float bestDist = float.MaxValue;
            Vector2Int bestKey = default;
            List<Matrix4x4> bestList = null;
            List<int> bestIds = null;
            int bestIndex = -1, bestGroup = 0;
            for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    var key = centre + new Vector2Int(dx, dz);
                    var cell = GetCell(key, true);
                    var lists = cell.Shell;
                    for (int g = 0; g < lists.Length; g++)
                    {
                        int prio = priority(_kinds.KindOf(g));
                        if (prio < 0 || prio < bestPrio) continue;
                        var list = lists[g];
                        for (int i = 0; i < list.Count; i++)
                        {
                            float d = ((Vector3)list[i].GetColumn(3) - worldPos).sqrMagnitude;
                            if (prio > bestPrio || d < bestDist)
                            {
                                bestPrio = prio; bestDist = d; bestKey = key; bestList = list; bestIds = cell.ShellIds[g];
                                bestIndex = i; bestGroup = g;
                            }
                        }
                    }
                }
            if (bestList == null) return false;
            var m = bestList[bestIndex];
            pose = new Pose(m.GetColumn(3), m.rotation);
            kind = _kinds.KindOf(bestGroup);
            RemoveAt(bestKey, bestList, bestIds, bestIndex, pose);
            return true;
        }

        private void RemoveAt(Vector2Int key, List<Matrix4x4> list, List<int> ids, int index, Pose pose)
        {
            if (!_removed.TryGetValue(key, out var set)) _removed[key] = set = new HashSet<int>();
            set.Add(ids[index]);
            MarkFarDirty(key);
            SwapRemove(list, index);
            SwapRemove(ids, index);
            Vector3 local = pose.position - transform.position;
            if (_field.Dig(local.x, local.z, BananaVolume, DigSigma, out var touched)) OnDug(touched);
            _version++;
        }

        private void OnDug(RectInt r)
        {
            // Cells whose band moved are regenerated on next use (taken bananas stay taken). One take lowers the
            // surface by only ~1 cm, so a cell is regenerated once its accumulated dig passes RegenDig.
            float x0 = _field.VertexX(r.xMin), x1 = _field.VertexX(r.xMax);
            float z0 = _field.VertexX(r.yMin), z1 = _field.VertexX(r.yMax);
            var k0 = CellOf(new Vector3(x0, 0f, z0));
            var k1 = CellOf(new Vector3(x1, 0f, z1));
            float amp = BananaVolume / (2f * Mathf.PI * DigSigma * DigSigma);
            for (int kz = k0.y; kz <= k1.y; kz++)
                for (int kx = k0.x; kx <= k1.x; kx++)
                {
                    var key = new Vector2Int(kx, kz);
                    _cellDig.TryGetValue(key, out float acc);
                    acc += amp;
                    if (acc >= RegenDig) { _cells.Remove(key); MarkFarDirty(key); acc = 0f; }
                    _cellDig[key] = acc;
                }
            // Skin + collider chunks under the dig (a dig can straddle chunk edges; shared edge vertices too).
            int n = _field.Chunks;
            int c0 = Mathf.Max(0, (r.xMin - 1) / PileHeightField.ChunkSteps), c1 = Mathf.Min(n - 1, (r.xMax + 1) / PileHeightField.ChunkSteps);
            int d0 = Mathf.Max(0, (r.yMin - 1) / PileHeightField.ChunkSteps), d1 = Mathf.Min(n - 1, (r.yMax + 1) / PileHeightField.ChunkSteps);
            for (int cj = d0; cj <= d1; cj++)
                for (int ci = c0; ci <= c1; ci++)
                {
                    var ch = _chunks[cj * n + ci];
                    if (ch == null) continue;
                    ch.Dirty = true;
                    ch.ColliderDirty = true;
                }
            if (!_skinFocusValid) // no focus camera yet (tests, edit mode): refresh the dug chunks undeformed
                foreach (var ch in _chunks)
                    if (ch != null && ch.Dirty)
                    {
                        FillSkin(ch, Vector3.zero, false);
                        ch.Mesh.SetVertices(ch.V);
                        ch.Mesh.SetNormals(ch.N);
                        ch.Dirty = false;
                    }
        }

        private static void SwapRemove<T>(List<T> list, int index)
        {
            int last = list.Count - 1;
            list[index] = list[last];
            list.RemoveAt(last);
        }

        /// <summary>Nearest banana (shell or deep) in the 3×3 cells around the position.</summary>
        private bool FindNearest(Vector3 worldPos, out Pose pose, out Vector2Int bestKey, out List<Matrix4x4> bestList,
                                 out List<int> bestIds, out int bestIndex, out int bestGroup)
        {
            pose = default;
            bestGroup = 0;
            bestKey = default;
            bestList = null;
            bestIds = null;
            bestIndex = -1;
            if (_field == null) return false;
            var centre = CellOf(worldPos - transform.position);
            float best = float.MaxValue;
            for (int ring = 1; ring <= 2 && bestList == null; ring++)
                for (int dz = -ring; dz <= ring; dz++)
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (ring == 2 && Mathf.Abs(dx) < 2 && Mathf.Abs(dz) < 2) continue; // inner 3×3 done
                        var key = centre + new Vector2Int(dx, dz);
                        var cell = GetCell(key, true);
                        // Only the shell band (top ~0.35 m) can be taken: a hand reaches the bananas on top, and takes
                        // spread sideways like the height field's Gaussian dig instead of drilling a narrow well.
                        // (Deeper taken bananas are refilled in Generate, so the crater floor never shows holes.)
                        {
                            var lists = cell.Shell;
                            var idLists = cell.ShellIds;
                            for (int g = 0; g < lists.Length; g++)
                            {
                                var list = lists[g];
                                for (int i = 0; i < list.Count; i++)
                                {
                                    float d = ((Vector3)list[i].GetColumn(3) - worldPos).sqrMagnitude;
                                    if (d < best) { best = d; bestKey = key; bestList = list; bestIds = idLists[g]; bestIndex = i; bestGroup = g; }
                                }
                            }
                        }
                    }
            if (bestList == null) return false;
            var m = bestList[bestIndex];
            pose = new Pose(m.GetColumn(3), m.rotation);
            return true;
        }

        // ---------------------------------------------------------------- drawing
        private Matrix4x4 DrawMatrix()
        {
            Vector3 pivot = transform.position;
            return Matrix4x4.Translate(pivot) * Matrix4x4.Scale(new Vector3(_drawScale.x, _drawScale.y, _drawScale.x))
                   * Matrix4x4.Translate(-pivot);
        }

        private bool IsFocus(Camera cam)
        {
            if (Application.isPlaying)
            {
                var main = Camera.main;
                return main != null ? cam == main : cam.cameraType == CameraType.Game;
            }
            return cam.cameraType == CameraType.SceneView;
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            Matrix4x4 dm = DrawMatrix();
            Vector3 camLocal = dm.inverse.MultiplyPoint3x4(cam.transform.position) - transform.position;

            if (_field != null && SkinMaterial != null)
            {
                if (IsFocus(cam)) UpdateSkin(camLocal);
                Matrix4x4 m = dm * Matrix4x4.Translate(transform.position);
                var rp = new RenderParams(SkinMaterial)
                {
                    camera = cam,
                    layer = gameObject.layer,
                    shadowCastingMode = SkinShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    receiveShadows = true,
                };
                foreach (var ch in _chunks)
                {
                    if (ch == null) continue;
                    rp.worldBounds = TransformBounds(ch.LocalBounds, m);
                    Graphics.RenderMesh(rp, ch.Mesh, 0, m);
                }
            }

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
            if (_single)
            {
                if (_singleList.Count > 0) DrawLists(cam, mesh, new[] { _singleList }, CastShadows, BoundsAround(transform.position, 2f));
                return;
            }
            if (_field == null) return;
            var cache = GetDrawCache(cam, camLocal);
            var bounds = BoundsAround(transform.position + new Vector3(camLocal.x, camLocal.y, camLocal.z), NearCutRadius * 2f + 8f);
            DrawLists(cam, mesh, cache.Near, CastShadows, bounds);
            DrawHighlight(cam, mesh);
            if (IsFocus(cam)) UpdateFarTiles(camLocal, Application.isPlaying ? FarBuildBudgetMs : 250f);
            DrawFar(cam, camLocal, true);
        }

        private static Bounds BoundsAround(Vector3 c, float size) => new Bounds(c, Vector3.one * size);

        private static Bounds TransformBounds(Bounds b, Matrix4x4 m)
        {
            Vector3 c = m.MultiplyPoint3x4(b.center);
            Vector3 e = b.extents;
            Vector3 ax = m.MultiplyVector(new Vector3(e.x, 0f, 0f)), ay = m.MultiplyVector(new Vector3(0f, e.y, 0f)),
                    az = m.MultiplyVector(new Vector3(0f, 0f, e.z));
            var ext = new Vector3(Mathf.Abs(ax.x) + Mathf.Abs(ay.x) + Mathf.Abs(az.x),
                                  Mathf.Abs(ax.y) + Mathf.Abs(ay.y) + Mathf.Abs(az.y),
                                  Mathf.Abs(ax.z) + Mathf.Abs(ay.z) + Mathf.Abs(az.z));
            return new Bounds(c, ext * 2f);
        }

        /// <summary>
        /// Instance lists for <paramref name="cam"/> (camera in unscaled pile-local space): near cells with the full
        /// mesh up to NearCutRadius (and the whole stack within DeepDrawRadius). Cached per camera until it moves
        /// ~1 m or the pile changes.
        /// </summary>
        private DrawCache GetDrawCache(Camera cam, Vector3 camLocal)
        {
            if (!_caches.TryGetValue(cam, out var cache))
            {
                cache = new DrawCache { Near = New<Matrix4x4>(_groupCount), Far = New<Matrix4x4>(_groupCount) };
                _caches.Add(cam, cache);
            }
            float c = Mathf.Max(0.5f, NearCellSize);
            float q = c * 0.5f;
            var quant = new Vector3Int(Mathf.FloorToInt(camLocal.x / q), Mathf.FloorToInt(camLocal.y / q), Mathf.FloorToInt(camLocal.z / q));
            if (cache.Version == _version && cache.Quant == quant && cache.DrawScale == _drawScale) return cache;
            cache.Version = _version;
            cache.Quant = quant;
            cache.DrawScale = _drawScale;
            foreach (var l in cache.Near) l.Clear();
            foreach (var l in cache.Far) l.Clear();

            float flat = new Vector2(camLocal.x, camLocal.z).magnitude;
            if (flat > _field.FootRadius + NearCutRadius + c) return cache;

            bool scaled = _drawScale != Vector3.one;
            Matrix4x4 m = DrawMatrix();
            int frame = Time.frameCount;
            var ck = CellOf(camLocal);
            int reach = Mathf.CeilToInt(NearCutRadius / c) + 1;
            float footReach = _field.FootRadius + c;
            for (int dz = -reach; dz <= reach; dz++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    var key = new Vector2Int(ck.x + dx, ck.y + dz);
                    float cx = (key.x + 0.5f) * c, cz = (key.y + 0.5f) * c;
                    if (cx * cx + cz * cz > footReach * footReach) continue;
                    float fx = cx - camLocal.x, fz = cz - camLocal.z;
                    // Same cell-centre test as the far layer's shader: inside = near system, outside = far layer.
                    if (fx * fx + fz * fz >= NearCutRadius * NearCutRadius) continue;
                    float cy = _field.Height(cx, cz);
                    float d = Mathf.Sqrt(fx * fx + fz * fz + (cy - camLocal.y) * (cy - camLocal.y));
                    bool deep = d < DeepDrawRadius;
                    var cell = GetCell(key, deep);
                    cell.LastUsed = frame;
                    // Always the full mesh inside the cut: a cheaper ring here popped (different silhouette, no
                    // stem/tip) every time a cell crossed it. Outside the cut the far layer draws the same bananas.
                    for (int g = 0; g < _groupCount; g++)
                    {
                        Append(cache.Near[g], cell.Shell[g], cell.Shell[g].Count, scaled, m);
                        Append(cache.Near[g], cell.Wall[g], cell.Wall[g].Count, scaled, m);
                        if (deep) Append(cache.Near[g], cell.Deep[g], cell.Deep[g].Count, scaled, m);
                    }
                }

            if (_cells.Count > 2500) // forget cells no camera has used for a while (taken bananas stay remembered)
            {
                var stale = new List<Vector2Int>();
                foreach (var kv in _cells) if (kv.Value.LastUsed < frame - 120) stale.Add(kv.Key);
                foreach (var k in stale) _cells.Remove(k);
            }
            return cache;
        }

        private static void Append(List<Matrix4x4> dst, List<Matrix4x4> src, int count, bool scaled, Matrix4x4 m)
        {
            if (count <= 0) return;
            if (!scaled && count == src.Count) { dst.AddRange(src); return; }
            for (int i = 0; i < count; i++) dst.Add(scaled ? m * src[i] : src[i]);
        }

        private void DrawLists(Camera cam, Mesh mesh, List<Matrix4x4>[] groups, bool shadows, Bounds bounds, bool bodyOnly = false)
        {
            for (int g = 0; g < groups.Length; g++)
            {
                var list = groups[g];
                if (list.Count == 0) continue;
                Material body = _kinds.Body(g, BodyMaterials);
                Material tip = _kinds.Tip(g, TipMaterial);
                Mesh m = _kinds.MeshFor(g, mesh);
                if (body != null) Draw(cam, body, m, 0, list, shadows, bounds);
                if (!bodyOnly && tip != null && m.subMeshCount > 1) Draw(cam, tip, m, 1, list, shadows, bounds);
            }
        }

        private void Draw(Camera cam, Material mat, Mesh mesh, int submesh, List<Matrix4x4> list, bool shadows, Bounds bounds)
        {
            var rp = new RenderParams(mat)
            {
                camera = cam,
                worldBounds = bounds,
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
    }
}
