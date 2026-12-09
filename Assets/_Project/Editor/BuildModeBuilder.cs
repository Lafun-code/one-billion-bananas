using System.Linq;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using BillionBananas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.EditorTools
{
    /// <summary>
    /// Builds the free-build automation (Docs/Plans/2026-12-09-buyu-kitabi-otomasyon.md): belt prefabs from the
    /// Cartoon 3D Factory pack, the build ghost material and the scene wiring (BuildGrid + item renderer, BuildMode on
    /// the player, HUD prompt). Safe to re-run.
    /// </summary>
    public static class BuildModeBuilder
    {
        private const string PackDir = "Assets/_Project/Art/ThirdParty/Cartoon3DFactory/";
        private const string PrefabDir = "Assets/_Project/Prefabs/Build/";
        private const string GhostPath = "Assets/_Project/Materials/M_BuildGhost.mat";

        private static readonly string[] BeltModels =
            { "conveyor_straight", "conveyor_curve_left", "conveyor_curve_right", "conveyor_end_stop" };
        private static readonly string[] BeltPrefabNames =
            { "PF_Belt_Straight", "PF_Belt_CurveLeft", "PF_Belt_CurveRight", "PF_Belt_EndStop" };

        [MenuItem("Billion Bananas/Build Mode Setup")]
        public static void Build()
        {
            var belts = BuildBeltPrefabs();
            var ghost = GhostMaterial();
            var monkey = BuildMonkeyPrefab();
            WireScene(belts, ghost, monkey);
            AssetDatabase.SaveAssets();
            Debug.Log("[BuildModeBuilder] Belt prefabs + scene wiring done.");
        }

        public static GameObject[] BuildBeltPrefabs()
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Build");
            var result = new GameObject[BeltModels.Length];
            for (int i = 0; i < BeltModels.Length; i++)
            {
                string modelPath = PackDir + BeltModels[i] + ".glb";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (model == null)
                {
                    Debug.LogError("[BuildModeBuilder] Missing " + modelPath + " — copy the Cartoon 3D Factory pack's glb files there.");
                    continue;
                }
                var clip = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().FirstOrDefault();

                var root = new GameObject(BeltPrefabNames[i]);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                    if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
                }

                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, BeltVisual.SurfaceHeight * 0.5f, 0f);
                box.size = new Vector3(0.96f, BeltVisual.SurfaceHeight, 0.96f);

                var vis = root.AddComponent<BeltVisual>();
                vis.RunClip = clip;
                vis.ClipRoot = inst;

                string path = PrefabDir + BeltPrefabNames[i] + ".prefab";
                result[i] = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
            }
            return result;
        }

        private static Material Lit(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials/Build"))
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "Build");
            string path = "Assets/_Project/Materials/Build/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform Part(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale,
            Material mat, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>Pallet + worker monkey + tier props (wizard hat and spell book, ultra golden glove).</summary>
        public static MonkeyStation BuildMonkeyPrefab()
        {
            var worker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Story/PF_MonkeyWorker.prefab");
            var palletModel = AssetDatabase.LoadAssetAtPath<GameObject>(PackDir + "pallet.glb");
            if (worker == null) { Debug.LogError("[BuildModeBuilder] PF_MonkeyWorker missing"); return null; }

            var root = new GameObject("PF_MonkeyStation");
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.8f, 0f);
            box.size = new Vector3(0.9f, 1.6f, 0.9f);
            if (palletModel != null)
            {
                var pallet = (GameObject)PrefabUtility.InstantiatePrefab(palletModel, root.transform);
                pallet.name = "Pallet";
                pallet.transform.localScale = Vector3.one * 0.92f;
            }
            var monkey = (GameObject)PrefabUtility.InstantiatePrefab(worker, root.transform);
            monkey.name = "Monkey";
            monkey.transform.localPosition = new Vector3(0f, 0.1f, 0f);

            var head = FindChild(monkey.transform, "Head");
            var body = FindChild(monkey.transform, "Body");
            var handR = FindChild(monkey.transform, "ShoulderR");

            // Wizard: pointed purple hat with a star band, spell book floating in front of the chest.
            var hatMat = Lit("M_Wizard_Hat", new Color(0.36f, 0.25f, 0.66f), 0f, 0.3f);
            var starMat = Lit("M_Wizard_Star", new Color(1f, 0.85f, 0.3f), 0f, 0.5f, new Color(0.8f, 0.6f, 0.1f));
            var coverMat = Lit("M_Spellbook_Cover", new Color(0.18f, 0.36f, 0.62f), 0f, 0.35f);
            var pageMat = Lit("M_Spellbook_Pages", new Color(0.95f, 0.91f, 0.78f), 0f, 0.1f, new Color(0.25f, 0.5f, 0.3f));
            var wizardParts = new System.Collections.Generic.List<GameObject>();
            var ultraParts = new System.Collections.Generic.List<GameObject>();
            if (head != null)
            {
                var hat = new GameObject("Hat").transform;
                hat.SetParent(head, false);
                hat.localPosition = new Vector3(0f, 0.3f, -0.02f);
                Part(hat, "Brim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.62f, 0.015f, 0.62f), hatMat);
                Part(hat, "Cone1", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.36f, 0.08f, 0.36f), hatMat);
                Part(hat, "Cone2", PrimitiveType.Cylinder, new Vector3(0f, 0.22f, -0.02f), new Vector3(0.25f, 0.07f, 0.25f), hatMat, new Vector3(-8f, 0f, 0f));
                Part(hat, "Cone3", PrimitiveType.Cylinder, new Vector3(0f, 0.34f, -0.06f), new Vector3(0.14f, 0.06f, 0.14f), hatMat, new Vector3(-18f, 0f, 0f));
                Part(hat, "Star", PrimitiveType.Sphere, new Vector3(0f, 0.42f, -0.11f), Vector3.one * 0.07f, starMat);
                Part(hat, "Band", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0f), new Vector3(0.37f, 0.02f, 0.37f), starMat);
                wizardParts.Add(hat.gameObject);
                // Ultra wears a golden crown-band instead.
                var crown = Part(head, "UltraCrown", PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.44f, 0.05f, 0.42f),
                    Lit("M_Golden_Glove", new Color(1f, 0.76f, 0.1f), 1f, 0.8f, new Color(0.35f, 0.25f, 0.02f)));
                ultraParts.Add(crown.gameObject);
            }
            if (body != null)
            {
                var book = new GameObject("SpellBook").transform;
                book.SetParent(body, false);
                book.localPosition = new Vector3(0f, 0.42f, 0.42f);
                book.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                Part(book, "CoverL", PrimitiveType.Cube, new Vector3(-0.1f, 0f, 0f), new Vector3(0.2f, 0.02f, 0.27f), coverMat, new Vector3(0f, 0f, 12f));
                Part(book, "CoverR", PrimitiveType.Cube, new Vector3(0.1f, 0f, 0f), new Vector3(0.2f, 0.02f, 0.27f), coverMat, new Vector3(0f, 0f, -12f));
                Part(book, "PagesL", PrimitiveType.Cube, new Vector3(-0.09f, 0.02f, 0f), new Vector3(0.17f, 0.025f, 0.24f), pageMat, new Vector3(0f, 0f, 12f));
                Part(book, "PagesR", PrimitiveType.Cube, new Vector3(0.09f, 0.02f, 0f), new Vector3(0.17f, 0.025f, 0.24f), pageMat, new Vector3(0f, 0f, -12f));
                wizardParts.Add(book.gameObject);
            }

            // Ultra: big golden glove on the right hand.
            var goldMat = Lit("M_Golden_Glove", new Color(1f, 0.76f, 0.1f), 1f, 0.8f, new Color(0.35f, 0.25f, 0.02f));
            if (handR != null)
            {
                var glove = new GameObject("GoldenGlove").transform;
                glove.SetParent(handR, false);
                glove.localPosition = new Vector3(0f, -0.45f, 0.03f);
                Part(glove, "Fist", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.2f, 0.24f), goldMat);
                Part(glove, "Cuff", PrimitiveType.Cylinder, new Vector3(0f, 0.11f, 0f), new Vector3(0.18f, 0.05f, 0.18f), goldMat);
                Part(glove, "Thumb", PrimitiveType.Sphere, new Vector3(0.1f, 0.02f, 0.07f), new Vector3(0.08f, 0.1f, 0.08f), goldMat);
                ultraParts.Add(glove.gameObject);
            }

            var lightGo = new GameObject("CastLight");
            lightGo.transform.SetParent(body != null ? body : monkey.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.5f, 0.55f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 2.5f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;

            var station = root.AddComponent<MonkeyStation>();
            station.Monkey = monkey.transform;
            station.WizardParts = wizardParts.ToArray();
            station.UltraParts = ultraParts.ToArray();
            foreach (var g in wizardParts) g.SetActive(false);
            foreach (var g in ultraParts) g.SetActive(false);
            station.CastLight = light;

            string path = PrefabDir + "PF_MonkeyStation.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved.GetComponent<MonkeyStation>();
        }

        public static Material GhostMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GhostPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, GhostPath);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
            mat.SetFloat("_Surface", 1f);   // transparent
            mat.SetFloat("_Blend", 0f);     // alpha
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_Cull", (float)CullMode.Back);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", new Color(0.3f, 1f, 0.45f, 0.45f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void WireScene(GameObject[] belts, Material ghost, MonkeyStation monkey)
        {
            var session = Object.FindFirstObjectByType<GameSession>();
            var sell = Object.FindFirstObjectByType<SellBox>();
            var pile = Object.FindFirstObjectByType<BananaPileVisual>();
            var hands = Object.FindFirstObjectByType<PlayerHands>();
            var hud = Object.FindFirstObjectByType<Hud>();

            var go = GameObject.Find("Build") ?? new GameObject("Build");
            var grid = go.GetComponent<BuildGrid>() ?? go.AddComponent<BuildGrid>();
            grid.Session = session;
            grid.PitSellBox = sell;
            grid.Pit = sell != null ? sell.transform : null;
            grid.PitInnerCells = 2;
            grid.Pile = pile;
            grid.GroundY = 0f;
            grid.BlockMask = ~LayerMask.GetMask("Banana", "UI", "Water", "TransparentFX");
            grid.BeltPrefabs = belts;
            grid.MonkeyPrefab = monkey;
            EditorUtility.SetDirty(grid);

            var items = go.GetComponent<BeltItemRenderer>() ?? go.AddComponent<BeltItemRenderer>();
            items.Grid = grid;
            var vacuum = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Vacuum.prefab");
            var heap = vacuum != null ? vacuum.GetComponentInChildren<CarrierBananaVisual>(true) : null;
            if (heap != null)
            {
                items.BananaMesh = heap.BananaMesh;
                items.BodyMaterials = heap.BodyMaterials;
                items.TipMaterial = heap.TipMaterial;
            }
            items.BananaScale = 2.2f; // same as the pile and the physics banana
            items.YawOffset = 0f;     // mesh long axis = X → lies across the belt
            items.Lift = 0.07f;
            items.KindArt = AssetDatabase.LoadAssetAtPath<BananaKindArt>("Assets/_Project/Data/BananaKindArt.asset");
            EditorUtility.SetDirty(items);

            if (hands != null)
            {
                var mode = hands.GetComponent<BuildMode>() ?? hands.gameObject.AddComponent<BuildMode>();
                mode.Grid = grid;
                mode.Hands = hands;
                mode.Cam = hands.Cam;
                mode.GhostMaterial = ghost;
                mode.AimMask = ~LayerMask.GetMask("Ignore Raycast", "Banana", "UI", "Water", "TransparentFX");
                EditorUtility.SetDirty(mode);
                if (hud != null)
                {
                    hud.Build = mode;
                    hud.Grid = grid;
                    EditorUtility.SetDirty(hud);
                }
            }
            else Debug.LogWarning("[BuildModeBuilder] No PlayerHands in the scene: BuildMode not added.");

            EditorSceneManager.MarkSceneDirty(go.scene);
            EditorSceneManager.SaveScene(go.scene);
        }
    }
}
