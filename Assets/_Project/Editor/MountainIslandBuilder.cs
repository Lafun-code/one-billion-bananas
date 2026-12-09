using System.Collections.Generic;
using System.IO;
using BillionBananas.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BillionBananas.EditorTools
{
    /// <summary>
    /// Mountain-scale map (plan Docs/Plans/2026-12-06-dag-yigin.md): rebuilds the island ground (flat radius
    /// <see cref="FlatRadius"/>, shore down to <see cref="ShoreRadius"/>), the ring wall and the sea; moves the work area
    /// (Royal Pit, throne, terminal, automation, player spawn, vacuum) south as one block so it sits at the
    /// mountain's foot again; spreads the other decor radially between the foot and the new shore; sets camera/shadow/
    /// fog distances for the scale. Run once on the old (r ≈ 79 m) layout, after "1 Build Pile Skin".
    /// </summary>
    public static class MountainIslandBuilder
    {
        private const string GroundPath = "Assets/_Project/Art/Models/SM_Island_Ground.asset";
        public const float FlatRadius = 185f;
        public const float ShoreRadius = 215f;
        public const float WallRadius = 182f;
        private const int WallCount = 72;
        private const float PitToFoot = 8f;
        // Old layout (before this rework).
        private const float OldPileRadius = 15f, OldFlat = 79f, OldShore = 101f;

        private static readonly string[] WorkRoots =
            { "RoyalPit", "RoyalThrone", "UpgradeTerminal", "Automation", "Player", "Vacuum", "Environment/Decor/WorkArea" };

        [MenuItem("Billion Bananas/Mountain/2 Build Island + Move Layout")]
        public static void Build()
        {
            var visual = Object.FindAnyObjectByType<BananaPileVisual>();
            var sand = GameObject.Find("Environment/Sand");
            if (visual == null || sand == null || visual.Field == null)
            {
                Debug.LogError("[MountainIsland] BananaPileVisual (with field) / Environment/Sand missing.");
                return;
            }
            if (GameObject.Find("Environment/Bounds/Wall_71") != null)
            {
                Debug.LogError("[MountainIsland] Layout already converted (72 walls). Not moving things twice.");
                return;
            }
            var field = visual.Field;
            Vector3 pile = visual.transform.position;
            var sandCol = sand.GetComponent<MeshCollider>();

            // Remember decor heights above the old ground before the ground changes.
            var decor = new List<(Transform t, float offset)>();
            foreach (var group in new[] { "Lounge", "Shore", "Palms", "Plantation", "RockyWest", "Grass" })
            {
                var g = GameObject.Find("Environment/Decor/" + group);
                if (g == null) continue;
                foreach (Transform c in g.transform)
                    decor.Add((c, Mathf.Max(-1.2f, c.position.y - Ground(sandCol, c.position))));
            }

            // 1) Work area: one rigid shift south so the Royal Pit is PitToFoot m from the mountain's foot again (it was
            //    6 m from the old heap's edge); the automation is rebuilt afterwards at each facility's own foot point.
            var pitGo = GameObject.Find("RoyalPit/PF_RoyalPit");
            Vector3 oldPit = pitGo != null ? pitGo.transform.position : new Vector3(3.5f, 0f, -21.4f);
            float footZ = oldPit.z;
            while (footZ > -400f && field.BaseHeight(oldPit.x - pile.x, footZ - pile.z) > 0.25f) footZ -= 0.25f;
            float shift = oldPit.z - (footZ - PitToFoot);
            var move = new Vector3(0f, 0f, -shift);
            foreach (var path in WorkRoots)
            {
                var go = GameObject.Find(path) ?? FindInactiveRoot(path);
                if (go == null) { Debug.LogWarning("[MountainIsland] not found: " + path); continue; }
                Undo.RecordObject(go.transform, "Move work area");
                if (path.Contains("/"))
                {
                    foreach (Transform c in go.transform)
                    {
                        if (c.position.z > -15f) { decor.Add((c, Mathf.Max(-1.2f, c.position.y - Ground(sandCol, c.position)))); continue; }
                        Undo.RecordObject(c, "Move work area");
                        c.position += move;
                    }
                }
                else go.transform.position += move;
            }
            var spawn = visual.transform.Find("SpawnPoint");
            if (spawn != null)
            {
                Undo.RecordObject(spawn, "Move work area");
                spawn.position = new Vector3(3.5f, 2f, -FootAlong(field, pile, new Vector3(0f, 0f, -1f)) + 1f);
            }

            // 2) Ground, sea, walls.
            var mesh = BuildGround();
            Undo.RecordObject(sand.transform, "Island");
            sand.transform.localScale = Vector3.one;
            sand.GetComponent<MeshFilter>().sharedMesh = mesh;
            sandCol.sharedMesh = null;
            sandCol.sharedMesh = mesh;
            var sea = GameObject.Find("Environment/Sea");
            if (sea != null) { Undo.RecordObject(sea.transform, "Island"); sea.transform.localScale = new Vector3(500f, 1f, 500f); }
            BuildWalls();

            // 3) Decor: between the foot (per direction) and the new shore; work-area block keeps its own layout.
            Vector3 pit = GameObject.Find("RoyalPit") != null ? GameObject.Find("RoyalPit").transform.position : pile;
            int moved = 0;
            foreach (var (t, offset) in decor)
            {
                Vector3 p = t.position - pile;
                float r = new Vector2(p.x, p.z).magnitude;
                if (r < 0.01f) continue;
                var dir = new Vector3(p.x / r, 0f, p.z / r);
                float foot = FootAlong(field, pile, dir) + 8f;
                float rNew;
                if (r <= OldFlat)
                    rNew = Mathf.Lerp(foot, FlatRadius - 6f, Mathf.InverseLerp(OldPileRadius + 8f, OldFlat, r));
                else
                    rNew = Mathf.Lerp(FlatRadius, ShoreRadius, Mathf.InverseLerp(OldFlat, OldShore, r));
                Vector3 np = pile + dir * rNew;
                // Keep clear of the moved work area.
                if (Vector2.Distance(new Vector2(np.x, np.z), new Vector2(pit.x, pit.z)) < 28f)
                    np = pile + dir * Mathf.Max(rNew, new Vector2(pit.x - pile.x, pit.z - pile.z).magnitude + 30f);
                Undo.RecordObject(t, "Decor");
                np.y = Ground(sandCol, np) + offset;
                t.position = np;
                moved++;
            }

            BuildModeBuilder.Build(); // player-built automation (belts, monkeys) replaced the fixed facilities

            // 4) Camera / shadows / fog for a 40 m mountain on a 430 m island.
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                Undo.RecordObject(cam, "Camera range");
                cam.farClipPlane = 3000f;
                cam.nearClipPlane = 0.05f;
            }
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                Undo.RecordObject(urp, "Shadow distance");
                urp.shadowDistance = 260f;
                urp.shadowCascadeCount = 4;
                urp.cascade4Split = new Vector3(0.05f, 0.16f, 0.42f);
                EditorUtility.SetDirty(urp);
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0013f;
            RenderSettings.fogColor = new Color(0.74f, 0.85f, 0.93f);

            EditorSceneManager.MarkSceneDirty(sand.scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MountainIsland] work area moved {shift:F1} m south, {moved} decor objects spread, " +
                      $"island flat r={FlatRadius} shore r={ShoreRadius}, {WallCount} walls at r={WallRadius}.");
        }

        private static GameObject FindInactiveRoot(string name)
        {
            foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }

        private static float Ground(MeshCollider col, Vector3 p)
        {
            var ray = new Ray(new Vector3(p.x, 60f, p.z), Vector3.down);
            return col != null && col.Raycast(ray, out var hit, 200f) ? hit.point.y : 0f;
        }

        /// <summary>Distance from the pile centre to its foot (height ≤ 0.25 m) along a horizontal direction.</summary>
        private static float FootAlong(PileHeightField f, Vector3 pile, Vector3 dir)
        {
            float r = f.FootRadius;
            while (r > 0f && f.BaseHeight(dir.x * r, dir.z * r) <= 0.25f) r -= 0.25f;
            return r;
        }

        /// <summary>Round low-poly island: flat top to FlatRadius, a sloped shore into the sea; uv = xz / 6 m (as before).</summary>
        private static Mesh BuildGround()
        {
            var radii = new List<float>();
            for (float r = 0f; r < FlatRadius; r += 12f) radii.Add(r);
            radii.Add(FlatRadius);
            radii.Add(FlatRadius + 9f);
            radii.Add(FlatRadius + 19f);
            radii.Add(ShoreRadius);
            const int segs = 160;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var rng = new System.Random(5);
            for (int ri = 0; ri < radii.Count; ri++)
            {
                float r = radii[ri];
                int n = ri == 0 ? 1 : segs;
                for (int s = 0; s < n; s++)
                {
                    float a = Mathf.PI * 2f * s / segs;
                    float wobble = r > FlatRadius ? ((float)rng.NextDouble() - 0.5f) * 2.5f : 0f;
                    float rr = r + wobble;
                    float y = r <= FlatRadius ? 0f : -3f * Mathf.SmoothStep(0f, 1f, (r - FlatRadius) / (ShoreRadius - FlatRadius));
                    var v = new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr);
                    verts.Add(v);
                    uvs.Add(new Vector2(v.x, v.z) / 6f);
                }
            }
            var tris = new List<int>();
            for (int s = 0; s < segs; s++) { tris.Add(0); tris.Add(1 + (s + 1) % segs); tris.Add(1 + s); }
            for (int ri = 1; ri < radii.Count - 1; ri++)
            {
                int a0 = 1 + (ri - 1) * segs, b0 = a0 + segs;
                for (int s = 0; s < segs; s++)
                {
                    int s1 = (s + 1) % segs;
                    tris.Add(a0 + s); tris.Add(a0 + s1); tris.Add(b0 + s);
                    tris.Add(a0 + s1); tris.Add(b0 + s1); tris.Add(b0 + s);
                }
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(GroundPath);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "SM_Island_Ground";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (isNew)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(GroundPath));
                AssetDatabase.CreateAsset(mesh, GroundPath);
            }
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void BuildWalls()
        {
            var bounds = GameObject.Find("Environment/Bounds");
            if (bounds == null) return;
            var template = bounds.transform.Find("Wall_0");
            if (template == null) return;
            Vector3 baseScale = template.localScale;
            float oldLen = 2f * Mathf.PI * 77.25f / bounds.transform.childCount;
            float newLen = 2f * Mathf.PI * WallRadius / WallCount;
            var existing = new List<Transform>();
            foreach (Transform c in bounds.transform) existing.Add(c);
            for (int i = 0; i < WallCount; i++)
            {
                Transform w = i < existing.Count ? existing[i] : Object.Instantiate(template.gameObject, bounds.transform).transform;
                if (i >= existing.Count) Undo.RegisterCreatedObjectUndo(w.gameObject, "Walls");
                else Undo.RecordObject(w, "Walls");
                w.name = "Wall_" + i;
                float a = Mathf.PI * 2f * i / WallCount;
                w.position = new Vector3(Mathf.Sin(a) * WallRadius, template.position.y, Mathf.Cos(a) * WallRadius);
                w.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                w.localScale = new Vector3(baseScale.x * newLen / oldLen * 1.05f, baseScale.y, baseScale.z);
            }
        }
    }
}
