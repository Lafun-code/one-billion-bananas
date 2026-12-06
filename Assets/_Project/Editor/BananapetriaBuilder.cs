using System.Collections.Generic;
using System.IO;
using BillionBananas.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace BillionBananas.EditorTools
{
    /// <summary>
    /// Builds the story set pieces as prefabs: the Royal Pit (Kraliyet Çukuru) rim mesh and Petra's throne
    /// with Petra and two guards. Characters are low-poly placeholders made of primitives until real models
    /// exist (Docs/Plans/2026-12-06-genel-rework.md). Re-run from the menu to regenerate.
    /// </summary>
    public static class BananapetriaBuilder
    {
        private const string MatDir = "Assets/_Project/Materials/Characters";
        private const string MeshDir = "Assets/_Project/Meshes";
        private const string PrefabDir = "Assets/_Project/Prefabs/Story";

        [MenuItem("Billion Bananas/Build Story Prefabs (Pit, Throne, Monkeys)")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            BuildPitPrefab();
            BuildThronePrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("Bananapetria story prefabs built.");
        }

        // ---------------------------------------------------------------- materials

        internal static Material Mat(string name, Color color, float metallic = 0f, float smooth = 0.25f, bool unlit = false)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            if (!unlit)
            {
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Smoothness", smooth);
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        // ---------------------------------------------------------------- primitive helper

        internal static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale,
            Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        internal static Transform Node(Transform parent, string name, Vector3 pos, Vector3 euler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = euler;
            return t;
        }

        // ---------------------------------------------------------------- monkeys

        internal enum Role { King, Guard, Worker }

        /// <summary>Low-poly cartoon monkey, root at the feet (standing) or at the seat (sitting).</summary>
        internal static GameObject Monkey(string name, Role role, bool sitting)
        {
            var fur = role == Role.King ? Mat("M_Fur_Petra", Hex("#6B4A33"))
                : role == Role.Guard ? Mat("M_Fur_Guard", Hex("#4A3A30")) : Mat("M_Fur_Worker", Hex("#8A6242"));
            var face = Mat("M_Monkey_Face", Hex("#E6C49A"));
            var dark = Mat("M_Monkey_Eye", Hex("#141010"), 0f, 0.8f);
            var white = Mat("M_Monkey_EyeWhite", Hex("#F7F3EA"), 0f, 0.6f);

            var root = new GameObject(name);
            float s = role == Role.King ? 1.25f : role == Role.Guard ? 1.05f : 0.9f;
            var rig = Node(root.transform, "Rig", Vector3.zero);
            rig.localScale = Vector3.one * s;

            float hip = sitting ? 0.05f : 0.55f;
            var body = Node(rig, "Body", new Vector3(0f, hip, 0f));
            // torso (pear shaped: a bigger belly for the king)
            Part(body, "Torso", PrimitiveType.Sphere, new Vector3(0f, 0.32f, 0f),
                role == Role.King ? new Vector3(0.62f, 0.72f, 0.52f) : new Vector3(0.5f, 0.66f, 0.42f), fur);
            Part(body, "Belly", PrimitiveType.Sphere, new Vector3(0f, 0.28f, role == Role.King ? 0.15f : 0.12f),
                role == Role.King ? new Vector3(0.44f, 0.5f, 0.3f) : new Vector3(0.34f, 0.44f, 0.24f), face);

            // head
            var head = Node(body, "Head", new Vector3(0f, 0.78f, 0.02f));
            Part(head, "Skull", PrimitiveType.Sphere, new Vector3(0f, 0.1f, 0f), new Vector3(0.46f, 0.44f, 0.44f), fur);
            Part(head, "Muzzle", PrimitiveType.Sphere, new Vector3(0f, 0.02f, 0.17f), new Vector3(0.32f, 0.24f, 0.2f), face);
            Part(head, "FaceMask", PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0.15f), new Vector3(0.32f, 0.22f, 0.16f), face);
            Part(head, "EyeWhiteL", PrimitiveType.Sphere, new Vector3(-0.075f, 0.15f, 0.215f), Vector3.one * 0.085f, white);
            Part(head, "EyeWhiteR", PrimitiveType.Sphere, new Vector3(0.075f, 0.15f, 0.215f), Vector3.one * 0.085f, white);
            Part(head, "EyeL", PrimitiveType.Sphere, new Vector3(-0.075f, 0.148f, 0.25f), Vector3.one * 0.045f, dark);
            Part(head, "EyeR", PrimitiveType.Sphere, new Vector3(0.075f, 0.148f, 0.25f), Vector3.one * 0.045f, dark);
            // brows: haughty for the king, stern for guards
            float browTilt = role == Role.King ? -14f : 16f;
            Part(head, "BrowL", PrimitiveType.Cube, new Vector3(-0.08f, 0.215f, 0.22f), new Vector3(0.1f, 0.022f, 0.03f), dark, new Vector3(0f, 0f, -browTilt));
            Part(head, "BrowR", PrimitiveType.Cube, new Vector3(0.08f, 0.215f, 0.22f), new Vector3(0.1f, 0.022f, 0.03f), dark, new Vector3(0f, 0f, browTilt));
            Part(head, "Nostrils", PrimitiveType.Sphere, new Vector3(0f, 0.06f, 0.27f), new Vector3(0.07f, 0.03f, 0.03f), dark);
            Part(head, "Mouth", PrimitiveType.Cube, new Vector3(0f, -0.03f, 0.262f), new Vector3(0.11f, 0.012f, 0.02f), dark,
                new Vector3(0f, 0f, role == Role.King ? 6f : 0f));
            Part(head, "EarL", PrimitiveType.Sphere, new Vector3(-0.24f, 0.12f, 0f), new Vector3(0.07f, 0.15f, 0.13f), fur);
            Part(head, "EarR", PrimitiveType.Sphere, new Vector3(0.24f, 0.12f, 0f), new Vector3(0.07f, 0.15f, 0.13f), fur);
            Part(head, "EarInL", PrimitiveType.Sphere, new Vector3(-0.255f, 0.12f, 0.01f), new Vector3(0.03f, 0.1f, 0.08f), face);
            Part(head, "EarInR", PrimitiveType.Sphere, new Vector3(0.255f, 0.12f, 0.01f), new Vector3(0.03f, 0.1f, 0.08f), face);

            // arms
            for (int side = -1; side <= 1; side += 2)
            {
                string n = side < 0 ? "L" : "R";
                var shoulder = Node(body, "Shoulder" + n, new Vector3(0.26f * side, 0.55f, 0.02f), new Vector3(0f, 0f, 12f * side));
                float forward = sitting ? -55f : (role == Role.Guard && side > 0 ? -35f : -8f);
                shoulder.localEulerAngles += new Vector3(forward, 0f, 0f);
                Part(shoulder, "UpperArm" + n, PrimitiveType.Capsule, new Vector3(0f, -0.2f, 0f), new Vector3(0.12f, 0.2f, 0.12f), fur);
                Part(shoulder, "Hand" + n, PrimitiveType.Sphere, new Vector3(0f, -0.43f, 0.02f), new Vector3(0.11f, 0.1f, 0.12f), face);
            }

            // legs
            for (int side = -1; side <= 1; side += 2)
            {
                string n = side < 0 ? "L" : "R";
                var legRoot = Node(rig, "Hip" + n, new Vector3(0.13f * side, hip + 0.05f, 0f));
                if (sitting)
                {
                    Part(legRoot, "Thigh" + n, PrimitiveType.Capsule, new Vector3(0f, 0f, 0.2f), new Vector3(0.15f, 0.2f, 0.15f), fur, new Vector3(90f, 0f, 0f));
                    Part(legRoot, "Shin" + n, PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0.4f), new Vector3(0.12f, 0.2f, 0.12f), fur);
                    Part(legRoot, "Foot" + n, PrimitiveType.Sphere, new Vector3(0f, -0.44f, 0.46f), new Vector3(0.13f, 0.07f, 0.2f), face);
                }
                else
                {
                    Part(legRoot, "Leg" + n, PrimitiveType.Capsule, new Vector3(0f, -0.28f, 0f), new Vector3(0.14f, 0.26f, 0.14f), fur);
                    Part(legRoot, "Foot" + n, PrimitiveType.Sphere, new Vector3(0f, -0.56f, 0.06f), new Vector3(0.14f, 0.07f, 0.22f), face);
                }
            }

            // tail
            var tail = Node(body, "Tail", new Vector3(0f, 0.08f, -0.24f));
            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f;
                Part(tail, "Tail" + i, PrimitiveType.Capsule,
                    new Vector3(0f, -0.02f + t * 0.35f, -0.06f - Mathf.Sin(t * 1.6f) * 0.22f),
                    new Vector3(0.06f, 0.1f, 0.06f), fur, new Vector3(-40f + t * 70f, 0f, 0f));
            }

            if (role == Role.King) DressKing(body, head);
            else if (role == Role.Guard) DressGuard(body, head);
            else
            {
                DressWorker(body, head);
                return root; // workers are animated by MonkeyWorkerCrew: no idle look-at, no collider
            }

            var idle = root.AddComponent<CharacterIdle>();
            idle.Head = head;
            idle.Body = body;
            idle.MaxYaw = role == Role.King ? 60f : 35f;
            idle.BreathAmount = role == Role.King ? 0.025f : 0.015f;

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, (sitting ? 0.55f : 0.75f) * s, 0f);
            col.height = (sitting ? 1.1f : 1.5f) * s;
            col.radius = 0.32f * s;
            return root;
        }

        private static void DressWorker(Transform body, Transform head)
        {
            var cloth = Mat("M_Worker_Cloth", Hex("#B9A27A"), 0f, 0.1f);
            var band = Mat("M_Worker_Band", Hex("#C0392B"), 0f, 0.2f);
            var iron = Mat("M_Guard_Steel", Hex("#9AA3AD"), 0.85f, 0.55f);
            // Sack loincloth, sweat band, and the iron collar of a royal labourer.
            Part(body, "Loincloth", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.5f, 0.09f, 0.44f), cloth);
            Part(head, "Headband", PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.47f, 0.025f, 0.45f), band);
            Part(body, "Collar", PrimitiveType.Cylinder, new Vector3(0f, 0.66f, 0f), new Vector3(0.3f, 0.03f, 0.3f), iron);
        }

        private static void DressKing(Transform body, Transform head)
        {
            var gold = Mat("M_Gold", Hex("#FFC21A"), 1f, 0.75f);
            var red = Mat("M_Royal_Red", Hex("#A51C2A"), 0f, 0.35f);
            var ermine = Mat("M_Royal_Ermine", Hex("#F4F1E8"), 0f, 0.2f);
            var gem = Mat("M_Gem_Blue", Hex("#2F6BFF"), 0.2f, 0.9f);

            // crown: band + five points + gems
            var crown = Node(head, "Crown", new Vector3(0f, 0.34f, -0.01f), new Vector3(-6f, 0f, 0f));
            crown.localScale = Vector3.one * 1.6f;
            Part(crown, "Band", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.3f, 0.05f, 0.3f), gold);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Sin(a) * 0.14f, 0.09f, Mathf.Cos(a) * 0.14f);
                Part(crown, "Point" + i, PrimitiveType.Cube, p, new Vector3(0.06f, 0.11f, 0.03f), gold,
                    new Vector3(0f, a * Mathf.Rad2Deg, 45f));
                Part(crown, "Pearl" + i, PrimitiveType.Sphere, p + new Vector3(0f, 0.075f, 0f), Vector3.one * 0.035f, gold);
                Part(crown, "Gem" + i, PrimitiveType.Sphere, new Vector3(p.x * 1.1f, 0.01f, p.z * 1.1f), Vector3.one * 0.04f, i % 2 == 0 ? gem : red);
            }

            // cape and collar
            Part(body, "Cape", PrimitiveType.Cube, new Vector3(0f, 0.25f, -0.26f), new Vector3(0.72f, 0.9f, 0.05f), red, new Vector3(8f, 0f, 0f));
            Part(body, "Collar", PrimitiveType.Sphere, new Vector3(0f, 0.62f, -0.02f), new Vector3(0.62f, 0.14f, 0.5f), ermine);
            Part(body, "Medal", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0.27f), new Vector3(0.11f, 0.01f, 0.11f), gold, new Vector3(90f, 0f, 0f));

            // golden banana scepter in the right hand
            var hand = body.Find("ShoulderR");
            if (hand != null)
            {
                var scepter = Node(hand, "Scepter", new Vector3(0f, -0.43f, 0.06f), new Vector3(70f, 0f, 0f));
                Part(scepter, "Rod", PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.035f, 0.32f, 0.035f), gold);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/SM_Banana_LOD1.asset");
                if (mesh != null)
                {
                    var b = new GameObject("GoldenBanana");
                    b.transform.SetParent(scepter, false);
                    b.transform.localPosition = new Vector3(0f, 0.56f, 0f);
                    b.transform.localEulerAngles = new Vector3(0f, 0f, 70f);
                    b.transform.localScale = Vector3.one * 1.6f;
                    b.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = b.AddComponent<MeshRenderer>();
                    var mats = new Material[mesh.subMeshCount];
                    for (int i = 0; i < mats.Length; i++) mats[i] = gold;
                    r.sharedMaterials = mats;
                }
            }
        }

        private static void DressGuard(Transform body, Transform head)
        {
            var steel = Mat("M_Guard_Steel", Hex("#9AA3AD"), 0.85f, 0.55f);
            var tunic = Mat("M_Guard_Tunic", Hex("#A51C2A"), 0f, 0.3f);
            var gold = Mat("M_Gold", Hex("#FFC21A"), 1f, 0.75f);
            var wood = Mat("M_Guard_Wood", Hex("#7A5230"), 0f, 0.2f);

            Part(head, "Helmet", PrimitiveType.Sphere, new Vector3(0f, 0.2f, -0.01f), new Vector3(0.5f, 0.34f, 0.5f), steel);
            Part(head, "HelmetRim", PrimitiveType.Cylinder, new Vector3(0f, 0.17f, -0.01f), new Vector3(0.54f, 0.015f, 0.54f), steel);
            Part(head, "Plume", PrimitiveType.Cube, new Vector3(0f, 0.4f, -0.05f), new Vector3(0.05f, 0.14f, 0.3f), tunic);
            Part(body, "Tunic", PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.56f, 0.2f, 0.48f), tunic);
            Part(body, "Belt", PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.54f, 0.03f, 0.46f), wood);
            Part(body, "Buckle", PrimitiveType.Cube, new Vector3(0f, 0.3f, 0.23f), new Vector3(0.08f, 0.07f, 0.02f), gold);
            Part(body, "Breastplate", PrimitiveType.Sphere, new Vector3(0f, 0.42f, 0.12f), new Vector3(0.42f, 0.34f, 0.24f), steel);

            var hand = body.Find("ShoulderR");
            if (hand != null)
            {
                var spear = Node(hand, "Spear", new Vector3(0f, -0.43f, 0.05f), new Vector3(35f, 0f, 0f));
                Part(spear, "Shaft", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(0.04f, 1.05f, 0.04f), wood);
                Part(spear, "Tip", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), new Vector3(0.09f, 0.16f, 0.02f), steel, new Vector3(0f, 0f, 45f));
            }
            var left = body.Find("ShoulderL");
            if (left != null)
                Part(left, "Shield", PrimitiveType.Cylinder, new Vector3(-0.05f, -0.3f, 0.12f), new Vector3(0.42f, 0.02f, 0.42f), tunic, new Vector3(90f, 0f, 90f));
        }

        // ---------------------------------------------------------------- throne

        private static void BuildThronePrefab()
        {
            var wood = Mat("M_Throne_Wood", Hex("#7A4E2A"), 0f, 0.3f);
            var woodLight = Mat("M_Throne_WoodLight", Hex("#C58B52"), 0f, 0.25f);
            var red = Mat("M_Royal_Red", Hex("#A51C2A"), 0f, 0.35f);
            var gold = Mat("M_Gold", Hex("#FFC21A"), 1f, 0.75f);

            var root = new GameObject("PF_RoyalThrone");
            // Platform faces +Z (stairs in front).
            var platform = Part(root.transform, "Platform", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(4.2f, 0.9f, 3.6f), woodLight);
            platform.AddComponent<BoxCollider>();
            Part(root.transform, "PlatformTrim", PrimitiveType.Cube, new Vector3(0f, 0.86f, 0f), new Vector3(4.3f, 0.08f, 3.7f), wood);
            for (int i = 0; i < 3; i++)
            {
                float h = 0.3f * (i + 1);
                var step = Part(root.transform, "Step" + i, PrimitiveType.Cube,
                    new Vector3(0f, h * 0.5f, 1.8f + 0.35f * (3 - i) - 0.175f), new Vector3(1.8f, h, 0.35f), wood);
                step.AddComponent<BoxCollider>();
            }
            Part(root.transform, "Carpet", PrimitiveType.Cube, new Vector3(0f, 0.905f, 0.6f), new Vector3(1.2f, 0.01f, 2.4f), red);

            var throne = Node(root.transform, "Throne", new Vector3(0f, 0.9f, -0.7f));
            var seat = Part(throne, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(1.3f, 0.2f, 1.0f), wood);
            seat.AddComponent<BoxCollider>();
            Part(throne, "Cushion", PrimitiveType.Cube, new Vector3(0f, 0.63f, 0.02f), new Vector3(1.15f, 0.08f, 0.9f), red);
            var back = Part(throne, "Back", PrimitiveType.Cube, new Vector3(0f, 1.45f, -0.45f), new Vector3(1.3f, 1.9f, 0.16f), wood);
            back.AddComponent<BoxCollider>();
            Part(throne, "BackCloth", PrimitiveType.Cube, new Vector3(0f, 1.35f, -0.36f), new Vector3(1.0f, 1.4f, 0.03f), red);
            Part(throne, "ArmL", PrimitiveType.Cube, new Vector3(-0.62f, 0.85f, 0.05f), new Vector3(0.14f, 0.5f, 0.95f), wood);
            Part(throne, "ArmR", PrimitiveType.Cube, new Vector3(0.62f, 0.85f, 0.05f), new Vector3(0.14f, 0.5f, 0.95f), wood);
            Part(throne, "Base", PrimitiveType.Cube, new Vector3(0f, 0.2f, 0f), new Vector3(1.2f, 0.4f, 0.9f), wood);
            Part(throne, "KnobL", PrimitiveType.Sphere, new Vector3(-0.6f, 2.45f, -0.45f), Vector3.one * 0.2f, gold);
            Part(throne, "KnobR", PrimitiveType.Sphere, new Vector3(0.6f, 2.45f, -0.45f), Vector3.one * 0.2f, gold);
            Part(throne, "TopBanana", PrimitiveType.Capsule, new Vector3(0f, 2.55f, -0.45f), new Vector3(0.16f, 0.32f, 0.16f), gold, new Vector3(0f, 0f, 70f));

            var petra = Monkey("Petra", Role.King, true);
            petra.transform.SetParent(throne, false);
            petra.transform.localPosition = new Vector3(0f, 0.68f, -0.05f);

            for (int side = -1; side <= 1; side += 2)
            {
                var guard = Monkey(side < 0 ? "GuardL" : "GuardR", Role.Guard, false);
                guard.transform.SetParent(root.transform, false);
                guard.transform.localPosition = new Vector3(1.55f * side, 0.9f, 0.6f);
                guard.transform.localEulerAngles = new Vector3(0f, 12f * side, 0f);
                // flag poles behind
                var pole = Part(root.transform, "Pole" + side, PrimitiveType.Cylinder, new Vector3(1.8f * side, 2.4f, -1.5f), new Vector3(0.08f, 1.5f, 0.08f), wood);
                pole.AddComponent<CapsuleCollider>();
                Part(root.transform, "Flag" + side, PrimitiveType.Cube, new Vector3(1.8f * side + 0.45f * side, 3.4f, -1.5f), new Vector3(0.85f, 0.6f, 0.03f), red);
                Part(root.transform, "FlagBanana" + side, PrimitiveType.Capsule, new Vector3(1.8f * side + 0.45f * side, 3.4f, -1.47f), new Vector3(0.12f, 0.2f, 0.05f), gold, new Vector3(0f, 0f, 60f * side));
            }

            Sign(root.transform, "BANANAPETRİA\n<size=60%>Muz Kralı Petra</size>", new Vector3(0f, 3.75f, -1.35f), new Vector3(2.6f, 0.6f, 0.08f), 0f);

            Save(root, PrefabDir + "/PF_RoyalThrone.prefab");
        }

        // ---------------------------------------------------------------- pit

        private static void BuildPitPrefab()
        {
            var stone = Mat("M_Pit_Stone", Hex("#8A8478"), 0f, 0.15f);
            var stoneDark = Mat("M_Pit_StoneDark", Hex("#3A3631"), 0f, 0.1f);
            var abyss = Mat("M_Pit_Abyss", Hex("#050403"), 0f, 0f, true);

            const float inner = 1.6f, outer = 2.2f, height = 0.75f;
            var rimMesh = RingMesh(inner, outer, height, 28);
            string meshPath = MeshDir + "/SM_PitRim.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (old != null) { old.Clear(); EditorUtility.CopySerialized(rimMesh, old); rimMesh = old; }
            else AssetDatabase.CreateAsset(rimMesh, meshPath);

            var root = new GameObject("PF_RoyalPit");
            var rim = new GameObject("Rim");
            rim.transform.SetParent(root.transform, false);
            rim.AddComponent<MeshFilter>().sharedMesh = rimMesh;
            rim.AddComponent<MeshRenderer>().sharedMaterials = new[] { stone, stoneDark };
            rim.AddComponent<MeshCollider>().sharedMesh = rimMesh;

            // Opaque black disc a little under the rim top: bananas vanish into it, the sell trigger is below.
            var hole = Part(root.transform, "Abyss", PrimitiveType.Cylinder, new Vector3(0f, 0.5f, 0f),
                new Vector3(inner * 2f + 0.05f, 0.005f, inner * 2f + 0.05f), abyss);
            hole.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var trigger = new GameObject("PitTrigger");
            trigger.transform.SetParent(root.transform, false);
            trigger.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(inner * 1.9f, 0.7f, inner * 1.9f);
            trigger.AddComponent<SellBox>();

            Sign(root.transform, "KRALİYET ÇUKURU\n<size=55%>Muz at, özgür ol!*</size>", new Vector3(0f, 1.6f, outer + 0.15f), new Vector3(2.4f, 0.7f, 0.08f), 180f);

            Save(root, PrefabDir + "/PF_RoyalPit.prefab");
        }

        /// <summary>Open ring wall: outer side, top, inner side (submesh 1 = darker inner face).</summary>
        private static Mesh RingMesh(float inner, float outer, float height, int segments)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var outerTris = new List<int>();
            var innerTris = new List<int>();
            float lip = height - 0.3f; // the top slopes inward so bananas never rest on the rim
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f, a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                // outer wall (faces out), slightly tapered for a stone-wall look
                Quad(v, n, outerTris, d0 * outer, d1 * outer, d1 * (outer - 0.1f) + Vector3.up * height, d0 * (outer - 0.1f) + Vector3.up * height, ((d0 + d1) * 0.5f).normalized);
                // top
                Quad(v, n, outerTris, d0 * (outer - 0.1f) + Vector3.up * height, d1 * (outer - 0.1f) + Vector3.up * height,
                    d1 * inner + Vector3.up * lip, d0 * inner + Vector3.up * lip, Vector3.up);
                // inner wall (faces in), goes below ground so the hole looks deep
                Quad(v, n, innerTris, d0 * inner + Vector3.up * lip, d1 * inner + Vector3.up * lip,
                    d1 * inner + Vector3.down * 0.3f, d0 * inner + Vector3.down * 0.3f, -((d0 + d1) * 0.5f).normalized);
            }
            var m = new Mesh { name = "SM_PitRim" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.subMeshCount = 2;
            m.SetTriangles(outerTris, 0);
            m.SetTriangles(innerTris, 1);
            m.RecalculateBounds();
            return m;
        }

        private static void Quad(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int k = 0; k < 4; k++) n.Add(normal);
            // Winding chosen so the face points along `normal`.
            Vector3 cross = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(cross, normal) > 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
        }

        // ---------------------------------------------------------------- shared

        internal static void Sign(Transform parent, string text, Vector3 pos, Vector3 size, float yaw)
        {
            var wood = Mat("M_Throne_Wood", Hex("#7A4E2A"), 0f, 0.3f);
            var cream = Hex("#FFF1D0");
            var sign = Node(parent, "Sign", pos, new Vector3(0f, yaw, 0f));
            var board = Part(sign, "Board", PrimitiveType.Cube, Vector3.zero, size, wood);
            board.AddComponent<BoxCollider>();
            if (pos.y > size.y)
            {
                var post = Part(sign, "Post", PrimitiveType.Cube, new Vector3(0f, -pos.y * 0.5f, -0.02f), new Vector3(0.12f, pos.y, 0.12f), wood);
                post.AddComponent<BoxCollider>();
            }
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(sign, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, size.z * 0.5f + 0.01f);
            textGo.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = cream;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.5f;
            tmp.fontSizeMax = 4f;
            tmp.rectTransform.sizeDelta = new Vector2(size.x * 0.92f, size.y * 0.85f);
        }

        internal static void Save(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
