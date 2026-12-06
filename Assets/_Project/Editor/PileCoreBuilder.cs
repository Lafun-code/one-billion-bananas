using System.IO;
using BillionBananas.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BillionBananas.EditorTools
{
    /// <summary>
    /// Mountain pile setup (2026-12 "dağ" rework): bakes the bright banana-clutter texture for the far skin, creates the
    /// <c>BillionBananas/PileSkin</c> material, sets the mountain size on the <see cref="BananaPileVisual"/>, points its
    /// generated collider at the BananaPile (raycast target) and removes the old Dome collider + PileCore child.
    /// </summary>
    public static class PileCoreBuilder
    {
        private const string TexPath = "Assets/_Project/Textures/T_BananaSkin.png";
        private const string MatPath = "Assets/_Project/Materials/M_PileSkin.mat";

        public const float MountainRadius = 60f;
        public const float MountainHeight = 40f;

        [MenuItem("Billion Bananas/Mountain/1 Build Pile Skin")]
        public static void Build()
        {
            var stager = Object.FindAnyObjectByType<BananaPileStager>();
            var visual = stager != null ? stager.Visual : Object.FindAnyObjectByType<BananaPileVisual>();
            if (visual == null)
            {
                Debug.LogError("PileCoreBuilder: no BananaPileVisual in the scene.");
                return;
            }

            var tex = BakeTexture();
            var shader = Shader.Find("BillionBananas/PileSkin");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "M_PileSkin" };
                AssetDatabase.CreateAsset(mat, MatPath);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(1.05f, 1f, 0.92f));
            EditorUtility.SetDirty(mat);

            Undo.RecordObject(visual, "Build Pile Skin");
            visual.SkinMaterial = mat;
            visual.Radius = MountainRadius;
            visual.Height = MountainHeight;
            var pile = visual.GetComponentInParent<BananaPile>();
            if (pile == null) pile = Object.FindAnyObjectByType<BananaPile>();
            visual.ColliderParent = pile != null ? pile.transform : visual.transform;

            var core = visual.transform.Find("PileCore");
            if (core != null) Undo.DestroyObjectImmediate(core.gameObject);
            if (stager != null && stager.Dome != null)
            {
                Undo.RecordObject(stager, "Build Pile Skin");
                var dome = stager.Dome.gameObject;
                stager.Dome = null;
                Undo.DestroyObjectImmediate(dome);
                EditorUtility.SetDirty(stager);
            }
            EditorUtility.SetDirty(visual);
            visual.Rebuild();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(visual.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"PileCoreBuilder: mountain R={visual.Radius} H={visual.Height}, peak {visual.PeakHeight:F1} m, " +
                      $"foot {visual.FootRadius:F1} m, {visual.SkinChunkCount} skin chunks.");
        }

        /// <summary>Tileable 1024² picture of densely packed, sunlit bananas (dark gaps) for the far skin.</summary>
        private static Texture2D BakeTexture()
        {
            const int size = 1024;
            var px = new Color[size * size];
            var gap = new Color(0.22f, 0.16f, 0.05f);
            for (int i = 0; i < px.Length; i++) px[i] = gap;

            var rng = new System.Random(11);
            var tints = new[]
            {
                new Color(0.98f, 0.82f, 0.22f), new Color(0.92f, 0.86f, 0.28f), new Color(1f, 0.74f, 0.16f),
                new Color(0.80f, 0.76f, 0.22f), new Color(0.95f, 0.88f, 0.36f),
            };
            // Back-to-front: later bananas are "on top" and brighter. Tile = 2.6 m → a 0.46 m banana ≈ 180 px.
            const int count = 900;
            for (int k = 0; k < count; k++)
            {
                float depth = (float)k / count;
                float cx = (float)rng.NextDouble() * size, cy = (float)rng.NextDouble() * size;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float len = 150f + (float)rng.NextDouble() * 60f;
                float thick = 24f + (float)rng.NextDouble() * 10f;
                float bend = 14f + (float)rng.NextDouble() * 14f;
                Color tint = tints[rng.Next(tints.Length)] * Mathf.Lerp(0.5f, 1.05f, depth * depth);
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
            imp.anisoLevel = 8;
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
                    float lu = (dx * ca + dy * sa) / len; // along the banana (-0.5..0.5)
                    if (lu < -0.5f || lu > 0.5f) continue;
                    float centre = bend * (1f - 4f * lu * lu);
                    float w = (-dx * sa + dy * ca) - centre;
                    float taper = Mathf.Sqrt(Mathf.Max(0f, 1f - 4f * lu * lu)) * 0.8f + 0.2f;
                    float half = thick * 0.5f * taper;
                    if (Mathf.Abs(w) > half) continue;
                    float across = w / half;
                    float shade = Mathf.Lerp(1.1f, 0.45f, across * across) * (across < 0f ? 1f : 0.88f);
                    Color c = tint * shade;
                    if (Mathf.Abs(lu) > 0.46f) c = new Color(0.25f, 0.18f, 0.07f);
                    c.a = 1f;
                    int x = ((Mathf.RoundToInt(cx) + dx) % size + size) % size;
                    int y = ((Mathf.RoundToInt(cy) + dy) % size + size) % size;
                    px[y * size + x] = c;
                }
        }
    }
}
