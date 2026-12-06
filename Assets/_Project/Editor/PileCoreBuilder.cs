using System.IO;
using BillionBananas.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BillionBananas.EditorTools
{
    /// <summary>
    /// Makes the pile core read as "more bananas in shadow" instead of a smooth yellow dome:
    /// bakes a tileable banana-clutter texture, builds a hemi-ellipsoid dome mesh with azimuthal-equidistant UVs
    /// (no pole pinch on top, little stretch on the sides) and sinks the dome a little below the instanced shell.
    /// </summary>
    public static class PileCoreBuilder
    {
        private const string TexPath = "Assets/_Project/Textures/T_BananaClutter.png";
        private const string MeshPath = "Assets/_Project/Meshes/SM_PileDome.asset";
        private const string MatPath = "Assets/_Project/Materials/BananaCore.mat";
        private const float CoreInset = 0.95f;   // metres below the shell surface (under the deep layers)
        private const float TileMetres = 2.4f;   // texture repeat on the full-size pile
        private const float SurfaceInset = 0.08f; // collider just under the top of the banana shell

        [MenuItem("Billion Bananas/Build Pile Core")]
        public static void Build()
        {
            var stager = Object.FindAnyObjectByType<BananaPileStager>();
            if (stager == null || stager.Dome == null || stager.Visual == null)
            {
                Debug.LogError("PileCoreBuilder: no BananaPileStager with Dome + Visual in the scene.");
                return;
            }
            var visual = stager.Visual;
            float R = visual.Radius - CoreInset, H = visual.Height - CoreInset;

            var tex = BakeTexture();
            var mesh = BuildDome(R / TileMetres, visual.Shape);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Smoothness", 0.15f);
                mat.SetTextureScale("_BaseMap", Vector2.one);
                EditorUtility.SetDirty(mat);
            }

            var dome = stager.Dome;
            Undo.RecordObject(dome, "Build Pile Core");
            dome.localScale = new Vector3(R * 2f, H * 2f, R * 2f); // mesh is a unit-diameter hemisphere (before the shape offset)
            var mf = dome.GetComponent<MeshFilter>();
            if (mf != null) { Undo.RecordObject(mf, "Build Pile Core"); mf.sharedMesh = mesh; }
            // The walkable/raycast surface sits on top of the banana shell, not on the sunken core:
            // otherwise the player stands inside the bananas and sees the core from within.
            var mc = dome.GetComponent<MeshCollider>();
            if (mc != null) Undo.DestroyObjectImmediate(mc);
            var surface = dome.Find("SurfaceCollider");
            if (surface == null)
            {
                surface = new GameObject("SurfaceCollider").transform;
                Undo.RegisterCreatedObjectUndo(surface.gameObject, "Build Pile Core");
                surface.SetParent(dome, false);
                surface.gameObject.layer = dome.gameObject.layer;
            }
            float sr = visual.Radius - SurfaceInset, sh = visual.Height - SurfaceInset;
            surface.localPosition = Vector3.zero;
            surface.localRotation = Quaternion.identity;
            surface.localScale = new Vector3(sr / R, sh / H, sr / R); // follows the stage scaling of the dome
            var smc = surface.GetComponent<MeshCollider>();
            if (smc == null) smc = Undo.AddComponent<MeshCollider>(surface.gameObject);
            smc.sharedMesh = mesh;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(dome.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("PileCoreBuilder: core dome R=" + R + " H=" + H + " with banana clutter texture.");
        }

        /// <summary>
        /// Upper half of a radius-0.5 sphere pushed out radially by the heap <paramref name="shape"/> (same multiplier
        /// as the instanced shell, so the core and collider follow its mounds); uv = azimuthal-equidistant projection × tiles.
        /// </summary>
        private static Mesh BuildDome(float tilesAtRim, PileShape shape)
        {
            const int rings = 40, segs = 112;
            var verts = new Vector3[(rings + 1) * (segs + 1)];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            float uvScale = tilesAtRim / (Mathf.PI * 0.5f);
            int v = 0;
            for (int r = 0; r <= rings; r++)
            {
                float theta = (Mathf.PI * 0.5f) * r / rings; // 0 = top
                for (int s = 0; s <= segs; s++, v++)
                {
                    float phi = Mathf.PI * 2f * s / segs;
                    var n = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    verts[v] = n * (0.5f * (1f + shape.Offset(n)));
                    normals[v] = n;
                    uvs[v] = new Vector2(Mathf.Cos(phi), Mathf.Sin(phi)) * (theta * uvScale) + new Vector2(0.5f, 0.5f);
                }
            }
            var tris = new int[rings * segs * 6];
            int t = 0;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s, b = a + segs + 1;
                    tris[t++] = a; tris[t++] = a + 1; tris[t++] = b;
                    tris[t++] = a + 1; tris[t++] = b + 1; tris[t++] = b;
                }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = "SM_PileDome" };
            mesh.Clear();
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (isNew)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(MeshPath));
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Tileable 512² picture of densely packed, shadowed bananas (darker toward the gaps).</summary>
        private static Texture2D BakeTexture()
        {
            const int size = 512;
            var px = new Color[size * size];
            var gap = new Color(0.16f, 0.12f, 0.04f);
            for (int i = 0; i < px.Length; i++) px[i] = gap;

            var rng = new System.Random(7);
            var tints = new[]
            {
                new Color(0.80f, 0.64f, 0.16f), new Color(0.72f, 0.66f, 0.20f), new Color(0.84f, 0.58f, 0.12f),
                new Color(0.62f, 0.50f, 0.12f),
            };
            // Back-to-front: later bananas are "on top" and a bit brighter.
            const int count = 260;
            for (int k = 0; k < count; k++)
            {
                float depth = (float)k / count;
                float cx = (float)rng.NextDouble() * size, cy = (float)rng.NextDouble() * size;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float len = 70f + (float)rng.NextDouble() * 40f;     // pixels
                float thick = 9f + (float)rng.NextDouble() * 5f;
                float bend = 6f + (float)rng.NextDouble() * 7f;
                Color tint = tints[rng.Next(tints.Length)] * Mathf.Lerp(0.55f, 1.05f, depth);
                tint.a = 1f;
                DrawBanana(px, size, cx, cy, ang, len, thick, bend, tint);
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.SetPixels(px);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(TexPath));
            File.WriteAllBytes(TexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        }

        /// <summary>Curved capsule along a parabola, shaded across its width (round look), wrapped for tiling.</summary>
        private static void DrawBanana(Color[] px, int size, float cx, float cy, float ang, float len, float thick, float bend, Color tint)
        {
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            int reach = Mathf.CeilToInt(len * 0.5f + thick + bend);
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    // Local frame: u along the banana (-0.5..0.5), w across.
                    float lu = (dx * ca + dy * sa) / len;
                    if (lu < -0.5f || lu > 0.5f) continue;
                    float centre = bend * (1f - 4f * lu * lu); // arc
                    float w = (-dx * sa + dy * ca) - centre;
                    float taper = Mathf.Sqrt(Mathf.Max(0f, 1f - 4f * lu * lu)) * 0.8f + 0.2f;
                    float half = thick * 0.5f * taper;
                    if (Mathf.Abs(w) > half) continue;
                    float across = w / half;                         // -1..1
                    float shade = Mathf.Lerp(1.08f, 0.5f, across * across) * (across < 0f ? 1f : 0.9f);
                    Color c = tint * shade;
                    if (Mathf.Abs(lu) > 0.46f) c = new Color(0.25f, 0.18f, 0.07f); // dark ends
                    c.a = 1f;
                    int x = ((Mathf.RoundToInt(cx) + dx) % size + size) % size;
                    int y = ((Mathf.RoundToInt(cy) + dy) % size + size) % size;
                    px[y * size + x] = c;
                }
        }
    }
}
