using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Far banana layer: the shell bananas of the <i>whole</i> mountain as real (GPU-instanced) bananas, so every
    /// banana on the surface is visible from anywhere, not a texture. Same seeded bananas as the near cells
    /// (<see cref="Generate"/>), stored per tile of 4×4 near cells in GraphicsBuffers and drawn with
    /// Graphics.RenderMeshPrimitives + the BillionBananas/BananaFar shader. Near cells (flat distance &lt;
    /// <see cref="NearCutRadius"/>) are drawn by the near system; the shader drops those cells' far copies, using the
    /// same cell-centre test. Far away only the top layer of each column is drawn (the rest is hidden below it).
    /// </summary>
    public sealed partial class BananaPileVisual
    {
        [Header("Far bananas (whole mountain)")]
        [Tooltip("BillionBananas/BananaFar material. Empty = no far bananas (skin only).")]
        public Material FarMaterial;
        [Tooltip("Cells closer than this (flat, m) are drawn by the near system; farther ones by the far layer.")]
        public float NearCutRadius = 14f;
        [Tooltip("From this distance (m) the bananas under the top layer start shrinking away, one by one.")]
        public float FarTopOnlyDistance = 24f;
        [Tooltip("Distance band (m) over which the under-top bananas shrink away (smooth, per banana — no tile pops).")]
        public float FarThinBand = 18f;
        [Tooltip("Tiles entirely beyond this distance (m) use the lowest banana mesh (a few pixels big there).")]
        public float FarLowMeshDistance = 50f;
        [Tooltip("Milliseconds per frame spent (re)generating far tiles in play mode.")]
        public float FarBuildBudgetMs = 3f;

        private const int TileCells = 4;

        private sealed class FarTile
        {
            public Vector2Int Cell0;     // first near-cell key
            public GraphicsBuffer Pos, Rot;
            public int Capacity, Count, TopCount;
            public Bounds LocalBounds;
            public bool Dirty = true;
            public MaterialPropertyBlock Props;
        }

        private FarTile[] _farTiles = new FarTile[0];
        private int _farMin, _farN; // tile key range: [_farMin, _farMin + _farN)
        private Mesh _farLod1, _farLod2;
        private readonly List<Vector4> _farPos = new List<Vector4>(4096), _farRot = new List<Vector4>(4096);
        private readonly List<Vector4> _farPosTop = new List<Vector4>(2048), _farRotTop = new List<Vector4>(2048);
        private readonly Plane[] _planes = new Plane[6];
        private static readonly int PosId = Shader.PropertyToID("_BananaPos"), RotId = Shader.PropertyToID("_BananaRot"),
            Cell0Id = Shader.PropertyToID("_TileCell0"), CamId = Shader.PropertyToID("_CamLocal"),
            CutId = Shader.PropertyToID("_NearCut"), OriginId = Shader.PropertyToID("_PileOrigin"),
            DrawScaleId = Shader.PropertyToID("_DrawScale"), CellSizeId = Shader.PropertyToID("_CellSize"),
            ScaleId = Shader.PropertyToID("_BananaScale"), TintsId = Shader.PropertyToID("_Tints"),
            SurfId = Shader.PropertyToID("_Surf"), EmisId = Shader.PropertyToID("_Emis"),
            TopCountId = Shader.PropertyToID("_TopCount"), ThinId = Shader.PropertyToID("_Thin");
        private readonly Vector4[] _tints = new Vector4[8], _surf = new Vector4[8], _emis = new Vector4[8];

        /// <summary>Far bananas currently stored on the GPU (whole mountain, all tiles generated so far).</summary>
        public int FarInstanceCount
        {
            get
            {
                int n = 0;
                foreach (var t in _farTiles) if (t != null) n += t.Count;
                return n;
            }
        }

        /// <summary>Far tiles still waiting to be (re)generated.</summary>
        public int FarDirtyTiles
        {
            get
            {
                int n = 0;
                foreach (var t in _farTiles) if (t != null && t.Dirty) n++;
                return n;
            }
        }

        private void BuildFarTiles()
        {
            DestroyFarTiles();
            if (_field == null || FarMaterial == null) return;
            float c = Mathf.Max(0.5f, NearCellSize);
            int cMin = Mathf.FloorToInt(-_field.Extent / c), cMax = Mathf.FloorToInt(_field.Extent / c);
            _farMin = FloorDiv(cMin, TileCells);
            _farN = FloorDiv(cMax, TileCells) - _farMin + 1;
            _farTiles = new FarTile[_farN * _farN];
            float foot = _field.FootRadius + c;
            for (int tz = 0; tz < _farN; tz++)
                for (int tx = 0; tx < _farN; tx++)
                {
                    var cell0 = new Vector2Int((_farMin + tx) * TileCells, (_farMin + tz) * TileCells);
                    // Skip tiles entirely outside the footprint.
                    float x0 = cell0.x * c, z0 = cell0.y * c, s = TileCells * c;
                    float nx = Mathf.Clamp(0f, x0, x0 + s), nz = Mathf.Clamp(0f, z0, z0 + s);
                    if (nx * nx + nz * nz > foot * foot) continue;
                    _farTiles[tz * _farN + tx] = new FarTile { Cell0 = cell0, Props = new MaterialPropertyBlock() };
                }
        }

        private void DestroyFarTiles()
        {
            foreach (var t in _farTiles)
            {
                if (t == null) continue;
                t.Pos?.Release();
                t.Rot?.Release();
            }
            _farTiles = new FarTile[0];
            _farN = 0;
        }

        private static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);

        /// <summary>Marks the far tile holding near cell <paramref name="cell"/> for regeneration.</summary>
        private void MarkFarDirty(Vector2Int cell)
        {
            if (_farN == 0) return;
            int tx = FloorDiv(cell.x, TileCells) - _farMin, tz = FloorDiv(cell.y, TileCells) - _farMin;
            if (tx < 0 || tz < 0 || tx >= _farN || tz >= _farN) return;
            var t = _farTiles[tz * _farN + tx];
            if (t != null) t.Dirty = true;
        }

        /// <summary>Regenerates dirty far tiles, nearest to <paramref name="camLocal"/> first, within a time budget.</summary>
        private void UpdateFarTiles(Vector3 camLocal, float budgetMs)
        {
            if (_farN == 0) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            float c = Mathf.Max(0.5f, NearCellSize), s = TileCells * c;
            while (sw.Elapsed.TotalMilliseconds < budgetMs)
            {
                FarTile best = null;
                float bestD = float.MaxValue;
                foreach (var t in _farTiles)
                {
                    if (t == null || !t.Dirty) continue;
                    float cx = (t.Cell0.x * c + s * 0.5f) - camLocal.x, cz = (t.Cell0.y * c + s * 0.5f) - camLocal.z;
                    float d = cx * cx + cz * cz;
                    if (d < bestD) { bestD = d; best = t; }
                }
                if (best == null) return;
                FillFarTile(best);
            }
        }

        private void FillFarTile(FarTile t)
        {
            t.Dirty = false;
            _farPos.Clear(); _farRot.Clear(); _farPosTop.Clear(); _farRotTop.Clear();
            Vector3 origin = transform.position;
            float topBand = LayerSpacing * 1.3f;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
            for (int b = 0; b < TileCells; b++)
                for (int a = 0; a < TileCells; a++)
                {
                    var key = new Vector2Int(t.Cell0.x + a, t.Cell0.y + b);
                    var cell = Generate(key, false);
                    float packedCell = (b * TileCells + a) * 16f;
                    for (int g2 = 0; g2 < cell.Shell.Length * 2; g2++)
                    {
                        int g = g2 % cell.Shell.Length;
                        var list = g2 < cell.Shell.Length ? cell.Shell[g] : cell.Wall[g];
                        for (int i = 0; i < list.Count; i++)
                        {
                            var m = list[i];
                            Vector3 p = (Vector3)m.GetColumn(3) - origin;
                            Quaternion q = m.rotation;
                            var pos = new Vector4(p.x, p.y, p.z, packedCell + g);
                            var rot = new Vector4(q.x, q.y, q.z, q.w);
                            if (p.y > _field.Height(p.x, p.z) - topBand) { _farPosTop.Add(pos); _farRotTop.Add(rot); }
                            else { _farPos.Add(pos); _farRot.Add(rot); }
                            min = Vector3.Min(min, p);
                            max = Vector3.Max(max, p);
                        }
                    }
                }
            t.TopCount = _farPosTop.Count;
            t.Count = _farPosTop.Count + _farPos.Count;
            if (t.Count == 0) return;
            _farPosTop.AddRange(_farPos);
            _farRotTop.AddRange(_farRot);
            if (t.Pos == null || t.Capacity < t.Count)
            {
                t.Pos?.Release();
                t.Rot?.Release();
                t.Capacity = Mathf.NextPowerOfTwo(t.Count);
                t.Pos = new GraphicsBuffer(GraphicsBuffer.Target.Structured, t.Capacity, 16);
                t.Rot = new GraphicsBuffer(GraphicsBuffer.Target.Structured, t.Capacity, 16);
            }
            t.Pos.SetData(_farPosTop, 0, 0, t.Count);
            t.Rot.SetData(_farRotTop, 0, 0, t.Count);
            float pad = 0.4f * Mathf.Max(0.1f, Scale);
            t.LocalBounds = new Bounds((min + max) * 0.5f, max - min + Vector3.one * pad * 2f);
            t.Props.SetBuffer(PosId, t.Pos);
            t.Props.SetBuffer(RotId, t.Rot);
            t.Props.SetVector(Cell0Id, new Vector4(t.Cell0.x, t.Cell0.y, 0f, 0f));
        }

        private void DrawFar(Camera cam, Vector3 camLocal, bool nearActive)
        {
            if (_farN == 0 || FarMaterial == null) return;
            if (_farLod1 == null)
            {
                _farLod1 = BuildFarMesh(3, 5);
                _farLod2 = BuildFarMesh(2, 3);
            }
            var kinds = new KindGroups(BodyMaterials, KindArt);
            for (int g = 0; g < _tints.Length; g++)
            {
                Material body = kinds.Body(Mathf.Min(g, kinds.Count - 1), BodyMaterials);
                Color col = body != null && body.HasProperty("_BaseColor") ? body.GetColor("_BaseColor") : new Color(0.95f, 0.8f, 0.25f);
                // Same surface as the near (URP Lit) material, so a banana looks the same on both sides of the cut.
                Color e = Color.black;
                if (body != null && body.IsKeywordEnabled("_EMISSION") && body.HasProperty("_EmissionColor"))
                    e = body.GetColor("_EmissionColor");
                float smooth = body != null && body.HasProperty("_Smoothness") ? body.GetFloat("_Smoothness") : 0.5f;
                float metal = body != null && body.HasProperty("_Metallic") ? body.GetFloat("_Metallic") : 0f;
                // SetVectorArray passes raw values: convert to linear like Unity does for a material Color property
                // (gamma values here made the far bananas pale next to the near ones).
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) { col = col.linear; e = e.linear; }
                _tints[g] = col;
                _surf[g] = new Vector4(smooth, metal, 0f, 0f);
                _emis[g] = new Vector4(e.r, e.g, e.b, 0f);
            }
            FarMaterial.SetVectorArray(TintsId, _tints);
            FarMaterial.SetVectorArray(SurfId, _surf);
            FarMaterial.SetVectorArray(EmisId, _emis);

            Matrix4x4 dm = DrawMatrix();
            Matrix4x4 m = dm * Matrix4x4.Translate(transform.position);
            GeometryUtility.CalculateFrustumPlanes(cam, _planes);
            float c = Mathf.Max(0.5f, NearCellSize), s = TileCells * c;
            float cut = nearActive ? NearCutRadius : 0f;
            var rp = new RenderParams(FarMaterial)
            {
                camera = cam,
                layer = gameObject.layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                // Off = the scene's ambient probe goes to SampleSH (as for the near bananas); blended probes give
                // a procedural draw no usable SH and the far bananas came out darker than the near ones.
                lightProbeUsage = LightProbeUsage.Off,
            };
            var camV = new Vector4(camLocal.x, camLocal.y, camLocal.z, 0f);
            var ds = new Vector4(_drawScale.x, _drawScale.y, _drawScale.x, 0f);
            Vector3 origin = transform.position;
            float band = Mathf.Max(0.5f, FarThinBand), thinEnd = FarTopOnlyDistance + band;
            var thin = new Vector4(FarTopOnlyDistance, 1f / band, 0f, 0f);
            foreach (var t in _farTiles)
            {
                if (t == null || t.Count == 0 || t.Pos == null) continue;
                // Whole tile inside the near circle: the near system draws all of it.
                float x0 = t.Cell0.x * c, z0 = t.Cell0.y * c;
                float fx = Mathf.Max(Mathf.Abs(x0 - camLocal.x), Mathf.Abs(x0 + s - camLocal.x));
                float fz = Mathf.Max(Mathf.Abs(z0 - camLocal.z), Mathf.Abs(z0 + s - camLocal.z));
                if (fx * fx + fz * fz < (cut - c) * (cut - c)) continue;
                Bounds wb = TransformBounds(t.LocalBounds, m);
                if (!GeometryUtility.TestPlanesAABB(_planes, wb)) continue;
                // Under-top bananas shrink away per banana in the shader (by their own distance); a tile only stops
                // submitting them once all of it is past the band, where they are all gone already: no visible step.
                float d = Mathf.Sqrt(t.LocalBounds.SqrDistance(camLocal));
                bool topOnly = d > thinEnd;
                int count = topOnly ? t.TopCount : t.Count;
                if (count <= 0) continue;
                t.Props.SetFloat(TopCountId, t.TopCount);
                t.Props.SetVector(ThinId, thin);
                t.Props.SetVector(CamId, camV);
                t.Props.SetFloat(CutId, cut);
                t.Props.SetVector(OriginId, origin);
                t.Props.SetVector(DrawScaleId, ds);
                t.Props.SetFloat(CellSizeId, c);
                t.Props.SetFloat(ScaleId, Scale);
                rp.worldBounds = wb;
                rp.matProps = t.Props;
                Graphics.RenderMeshPrimitives(rp, d > FarLowMeshDistance ? _farLod2 : _farLod1, 0, count);
            }
        }

        /// <summary>
        /// Smooth-shaded banana for the far layer (same size/bend as <see cref="ProceduralBananaMesh"/>), with dark
        /// ends baked into the vertex colour. Few vertices: it is drawn hundreds of thousands of times.
        /// </summary>
        private static Mesh BuildFarMesh(int segments, int sides)
        {
            const float length = 0.21f, bend = 0.035f, maxR = 0.021f;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 c = new Vector3((t - 0.5f) * length, bend * 4f * t * (1f - t), 0f);
                Vector3 tan = new Vector3(length, bend * 4f * (1f - 2f * t), 0f).normalized;
                Vector3 n = new Vector3(-tan.y, tan.x, 0f);
                float r = maxR * (0.35f + 0.65f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.7f));
                float end = Mathf.Abs(t - 0.5f) * 2f;
                Color col = Color.Lerp(Color.white, new Color(0.55f, 0.45f, 0.3f), Mathf.SmoothStep(0.75f, 1f, end));
                for (int k = 0; k < sides; k++)
                {
                    float a = 2f * Mathf.PI * k / sides;
                    Vector3 dir = Mathf.Cos(a) * n + Mathf.Sin(a) * Vector3.forward;
                    verts.Add(c + r * dir);
                    normals.Add(dir);
                    colors.Add(col);
                }
            }
            for (int i = 0; i < segments; i++)
                for (int k = 0; k < sides; k++)
                {
                    int k1 = (k + 1) % sides;
                    int a = i * sides + k, b = i * sides + k1, a2 = a + sides, b2 = b + sides;
                    tris.Add(a); tris.Add(b2); tris.Add(a2); // clockwise seen from outside (Unity front face)
                    tris.Add(a); tris.Add(b); tris.Add(b2);
                }
            // End caps (dark stem / tip).
            var dark = new Color(0.3f, 0.22f, 0.12f);
            for (int e = 0; e < 2; e++)
            {
                int ring = e == 0 ? 0 : segments * sides;
                float t = e == 0 ? 0f : 1f;
                Vector3 c = new Vector3((t - 0.5f) * length * 1.08f, 0f, 0f);
                int centre = verts.Count;
                verts.Add(c);
                normals.Add(e == 0 ? Vector3.left : Vector3.right);
                colors.Add(dark);
                for (int k = 0; k < sides; k++)
                {
                    int k1 = (k + 1) % sides;
                    if (e == 0) { tris.Add(centre); tris.Add(ring + k1); tris.Add(ring + k); }
                    else { tris.Add(centre); tris.Add(ring + k); tris.Add(ring + k1); }
                }
            }
            var mesh = new Mesh { name = "SM_BananaFar_" + segments + "x" + sides, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
