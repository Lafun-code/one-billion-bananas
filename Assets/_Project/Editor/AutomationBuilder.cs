using BillionBananas.Gameplay;
using BillionBananas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using B = BillionBananas.EditorTools.BananapetriaBuilder;

namespace BillionBananas.EditorTools
{
    /// <summary>
    /// Builds the automation facilities (tiers 5–8) into the open scene from primitives, between the pile and the
    /// Royal Pit: conveyor (NE), monkey crew (NW), banana cannon (W), secret pipeline (E). Rebuilds the "Automation"
    /// root each run. Also adds the AutomationDriver to the GameSession and wires the HUD.
    /// </summary>
    public static class AutomationBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Story";

        private static Mesh _banana;
        private static Material[] _bodies;
        private static BananaKindArt _kindArt;
        private static Material _tip;

        [MenuItem("Billion Bananas/Build Automation In Scene")]
        public static void Build()
        {
            var session = Object.FindAnyObjectByType<GameSession>();
            var pitRoot = GameObject.Find("RoyalPit");
            if (session == null || pitRoot == null) { Debug.LogError("[AutomationBuilder] GameSession / RoyalPit missing."); return; }
            LoadBananaLook();

            var driver = session.GetComponent<AutomationDriver>();
            if (driver == null) driver = Undo.AddComponent<AutomationDriver>(session.gameObject);
            driver.Session = session;
            EditorUtility.SetDirty(driver);
            foreach (var hud in Object.FindObjectsByType<Hud>(FindObjectsInactive.Include))
            {
                hud.Automation = driver;
                EditorUtility.SetDirty(hud);
            }

            var old = GameObject.Find("Automation");
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject("Automation");
            Undo.RegisterCreatedObjectUndo(root, "Build automation");

            var pitTf = pitRoot.transform.Find("PF_RoyalPit");
            Vector3 pit = (pitTf != null ? pitTf : pitRoot.transform).position;

            BuildConveyor(root.transform, driver, AtFoot(new Vector3(8.5f, 0f, -12.3f), 0.8f), pit);
            BuildCrew(root.transform, driver, AtFoot(new Vector3(-9.5f, 0f, -11.5f), 0.3f), pit);
            BuildCannon(root.transform, driver, AtFoot(new Vector3(-15.5f, 0f, -6f), 2.2f), pit);
            BuildPipeline(root.transform, driver, AtFoot(new Vector3(13f, 0f, -7.5f), 0.8f), pit);

            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("[AutomationBuilder] Automation facilities built.");
        }

        /// <summary>
        /// Mountain pile (2026-12): slides a facility's pile-side point (given for the old r = 15 m heap) south along
        /// its x until it stands <paramref name="clearance"/> m outside the mountain's foot.
        /// </summary>
        private static Vector3 AtFoot(Vector3 oldPoint, float clearance)
        {
            var visual = Object.FindAnyObjectByType<BananaPileVisual>();
            if (visual == null || visual.Field == null) return oldPoint;
            Vector3 p = oldPoint;
            while (p.z > -400f && visual.BaseSurfaceHeight(p) > 0.25f) p.z -= 0.25f;
            p.z -= clearance;
            p.y = 0f;
            return p;
        }

        private static void LoadBananaLook()
        {
            var vacuum = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Vacuum.prefab");
            var heap = vacuum != null ? vacuum.GetComponentInChildren<CarrierBananaVisual>(true) : null;
            _banana = heap != null ? heap.BananaMesh : null;
            _bodies = heap != null ? heap.BodyMaterials : new Material[0];
            _tip = heap != null ? heap.TipMaterial : null;
            _kindArt = AssetDatabase.LoadAssetAtPath<BananaKindArt>("Assets/_Project/Data/BananaKindArt.asset");
        }

        private static BananaFlowVisual Flow(Transform parent, string name, Vector3[] points, bool arc, float arcHeight,
            int max, float rateForFull, float speed, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<BananaFlowVisual>();
            f.BananaMesh = _banana;
            f.BodyMaterials = _bodies;
            f.TipMaterial = _tip;
            f.KindArt = _kindArt;
            f.Points = points;
            f.Arc = arc;
            f.ArcHeight = arcHeight;
            f.MaxShown = max;
            f.RateForFull = rateForFull;
            f.Speed = speed;
            f.BananaScale = scale;
            return f;
        }

        private static AutomationFacility MakeFacility(Transform root, string name, Core.Facility kind, AutomationDriver driver,
            out Transform visual)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var fac = go.AddComponent<AutomationFacility>();
            fac.Driver = driver;
            fac.Kind = kind;
            var v = new GameObject("Visual");
            v.transform.SetParent(go.transform, false);
            fac.Visual = v;
            visual = v.transform;
            return fac;
        }

        // ------------------------------------------------------------------ tier 5: conveyor

        private static void BuildConveyor(Transform root, AutomationDriver driver, Vector3 start, Vector3 pit)
        {
            var metal = B.Mat("M_Machine_Metal", B.Hex("#7D858C"), 0.7f, 0.45f);
            var rubber = B.Mat("M_Belt_Rubber", B.Hex("#2B2622"), 0f, 0.2f);
            var wood = B.Mat("M_Throne_Wood", B.Hex("#7A4E2A"), 0f, 0.3f);
            var gold = B.Mat("M_Gold", B.Hex("#FFC21A"), 1f, 0.75f);

            var fac = MakeFacility(root, "Conveyor", Core.Facility.Conveyor, driver, out var v);
            Vector3 flat = new Vector3(pit.x - start.x, 0f, pit.z - start.z);
            float total = flat.magnitude;
            fac.transform.position = start;
            fac.transform.rotation = Quaternion.LookRotation(flat.normalized);
            float len = total - 1.0f;         // the belt ends over the pit hole
            const float y0 = 0.7f, y1 = 1.55f; // rises over the 0.75 m rim
            float pitch = Mathf.Atan2(y1 - y0, len) * Mathf.Rad2Deg;
            float slope = Mathf.Sqrt(len * len + (y1 - y0) * (y1 - y0));

            var belt = B.Node(v, "Belt", new Vector3(0f, (y0 + y1) * 0.5f, len * 0.5f), new Vector3(-pitch, 0f, 0f));
            var bed = B.Part(belt, "Bed", PrimitiveType.Cube, Vector3.zero, new Vector3(1.0f, 0.12f, slope), rubber);
            bed.AddComponent<BoxCollider>();
            B.Part(belt, "RailL", PrimitiveType.Cube, new Vector3(-0.56f, 0.1f, 0f), new Vector3(0.08f, 0.26f, slope), metal);
            B.Part(belt, "RailR", PrimitiveType.Cube, new Vector3(0.56f, 0.1f, 0f), new Vector3(0.08f, 0.26f, slope), metal);
            var spinners = new System.Collections.Generic.List<Transform>();
            int rollers = Mathf.Max(2, Mathf.FloorToInt(slope / 1.1f));
            for (int i = 0; i <= rollers; i++)
            {
                float z = -slope * 0.5f + slope * i / rollers;
                var r = B.Part(belt, "Roller" + i, PrimitiveType.Cylinder, new Vector3(0f, -0.1f, z), new Vector3(0.14f, 0.5f, 0.14f), metal, new Vector3(0f, 0f, 90f));
                spinners.Add(r.transform);
            }
            int legs = Mathf.Max(2, Mathf.FloorToInt(len / 2.2f));
            for (int i = 0; i <= legs; i++)
            {
                float z = len * i / legs;
                float h = Mathf.Lerp(y0, y1, z / len) - 0.08f;
                for (int side = -1; side <= 1; side += 2)
                    B.Part(v, "Leg" + i + (side < 0 ? "L" : "R"), PrimitiveType.Cube, new Vector3(0.45f * side, h * 0.5f, z), new Vector3(0.1f, h, 0.1f), wood);
            }
            // Hopper at the pile end and a little gold crown plaque (it is a ROYAL conveyor).
            var hopper = B.Node(v, "Hopper", new Vector3(0f, y0 + 0.35f, -0.2f));
            B.Part(hopper, "Back", PrimitiveType.Cube, new Vector3(0f, 0f, -0.55f), new Vector3(1.4f, 0.8f, 0.08f), metal, new Vector3(-20f, 0f, 0f));
            B.Part(hopper, "SideL", PrimitiveType.Cube, new Vector3(-0.68f, 0f, 0f), new Vector3(0.08f, 0.8f, 1.1f), metal, new Vector3(0f, 0f, -15f));
            B.Part(hopper, "SideR", PrimitiveType.Cube, new Vector3(0.68f, 0f, 0f), new Vector3(0.08f, 0.8f, 1.1f), metal, new Vector3(0f, 0f, 15f));
            B.Part(v, "Plaque", PrimitiveType.Cube, new Vector3(0.62f, y0 + 0.35f, 1.2f), new Vector3(0.04f, 0.3f, 0.5f), gold);

            fac.Spinners = spinners.ToArray();
            fac.SpinDegreesPerSecond = 420f;
            var flow = Flow(v, "BeltFlow", new[]
            {
                new Vector3(0f, y0 + 0.5f, -0.3f), new Vector3(0f, y0 + 0.14f, 0.3f), new Vector3(0f, y1 + 0.12f, len),
                new Vector3(0f, y1 - 0.2f, len + 0.5f), new Vector3(0f, 0.45f, total),
            }, false, 0f, 70, 9000f, 2.4f, 2.2f);
            fac.Flows = new[] { flow };
            v.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ tier 6: monkey crew

        private static void BuildCrew(Transform root, AutomationDriver driver, Vector3 pile, Vector3 pit)
        {
            var worker = BuildWorkerPrefab();
            var fac = MakeFacility(root, "MonkeyCrew", Core.Facility.MonkeyTeams, driver, out var v);
            var crewGo = new GameObject("Crew");
            crewGo.transform.SetParent(v, false);
            var crew = crewGo.AddComponent<MonkeyWorkerCrew>();
            crew.WorkerPrefab = worker;
            Vector3 toPile = new Vector3(pile.x - pit.x, 0f, pile.z - pit.z).normalized;
            crew.PilePoint = pile;
            crew.PitPoint = new Vector3(pit.x, 0f, pit.z) + toPile * 2.6f;
            crew.MaxWorkers = 12;
            crew.RatePerWorker = 2500f;
            fac.Crew = crew;

            // Foreman's whistle post at the pit end (the upgrade "Ustabaşı Düdüğü").
            var wood = B.Mat("M_Throne_Wood", B.Hex("#7A4E2A"), 0f, 0.3f);
            var red = B.Mat("M_Royal_Red", B.Hex("#A51C2A"), 0f, 0.35f);
            Vector3 post = crew.PitPoint + toPile * 1.5f + Vector3.Cross(Vector3.up, toPile) * 2.2f;
            B.Part(v, "ForemanPost", PrimitiveType.Cube, post + Vector3.up * 1.1f, new Vector3(0.14f, 2.2f, 0.14f), wood);
            B.Part(v, "ForemanFlag", PrimitiveType.Cube, post + new Vector3(0.35f, 1.95f, 0f), new Vector3(0.6f, 0.4f, 0.03f), red);
            v.gameObject.SetActive(false);
        }

        private static GameObject BuildWorkerPrefab()
        {
            var monkey = B.Monkey("PF_MonkeyWorker", B.Role.Worker, false);
            Transform body = null;
            foreach (var t in monkey.GetComponentsInChildren<Transform>()) if (t.name == "Body") body = t;
            var heapGo = new GameObject("Heap");
            heapGo.transform.SetParent(body != null ? body : monkey.transform, false);
            heapGo.transform.localPosition = new Vector3(0f, 0.3f, 0.42f);
            var heap = heapGo.AddComponent<CarrierBananaVisual>();
            heap.BananaMesh = _banana;
            heap.BodyMaterials = _bodies;
            heap.TipMaterial = _tip;
            heap.KindArt = _kindArt;
            heap.MaxShown = 9;
            heap.HalfSize = new Vector2(0.16f, 0.16f);
            heap.FloorCenter = Vector3.zero;
            heap.FillHeight = 0.12f;
            heap.MoundHeight = 0.2f;
            heap.BananaScale = 1.8f;
            heap.CastShadows = false;
            string path = PrefabDir + "/PF_MonkeyWorker.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(monkey, path);
            Object.DestroyImmediate(monkey);
            return prefab;
        }

        // ------------------------------------------------------------------ tier 7: banana cannon

        private static void BuildCannon(Transform root, AutomationDriver driver, Vector3 pos, Vector3 pit)
        {
            var iron = B.Mat("M_Cannon_Iron", B.Hex("#2E2F33"), 0.8f, 0.4f);
            var wood = B.Mat("M_Throne_Wood", B.Hex("#7A4E2A"), 0f, 0.3f);
            var gold = B.Mat("M_Gold", B.Hex("#FFC21A"), 1f, 0.75f);

            var fac = MakeFacility(root, "BananaCannon", Core.Facility.Cannon, driver, out var v);
            Vector3 flat = new Vector3(pit.x - pos.x, 0f, pit.z - pos.z);
            fac.transform.position = pos;
            fac.transform.rotation = Quaternion.LookRotation(flat.normalized);

            B.Part(v, "Platform", PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0f), new Vector3(3.4f, 0.15f, 3.4f), wood).AddComponent<CapsuleCollider>();
            B.Part(v, "Carriage", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f), new Vector3(1.3f, 0.9f, 1.8f), wood).AddComponent<BoxCollider>();
            for (int side = -1; side <= 1; side += 2)
                for (int fb = -1; fb <= 1; fb += 2)
                    B.Part(v, "Wheel" + side + fb, PrimitiveType.Cylinder, new Vector3(0.72f * side, 0.55f, 0.55f * fb), new Vector3(0.9f, 0.08f, 0.9f), iron, new Vector3(0f, 0f, 90f));

            var recoil = B.Node(v, "Recoil", Vector3.zero);
            var barrel = B.Node(recoil, "BarrelPivot", new Vector3(0f, 1.35f, 0.1f), new Vector3(-38f, 0f, 0f));
            B.Part(barrel, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0f, 1.0f), new Vector3(0.75f, 1.3f, 0.75f), iron, new Vector3(90f, 0f, 0f));
            B.Part(barrel, "Muzzle", PrimitiveType.Cylinder, new Vector3(0f, 0f, 2.3f), new Vector3(0.95f, 0.12f, 0.95f), gold, new Vector3(90f, 0f, 0f));
            B.Part(barrel, "Breech", PrimitiveType.Sphere, new Vector3(0f, 0f, -0.3f), new Vector3(0.85f, 0.85f, 0.85f), iron);
            B.Part(barrel, "Crown", PrimitiveType.Cylinder, new Vector3(0f, 0.42f, 0.2f), new Vector3(0.35f, 0.08f, 0.35f), gold);
            // Ammunition: a crate of bananas (instanced heap, always full).
            var crate = B.Part(v, "AmmoCrate", PrimitiveType.Cube, new Vector3(-1.35f, 0.5f, -0.6f), new Vector3(0.9f, 0.6f, 0.9f), wood);
            var heapGo = new GameObject("AmmoHeap");
            heapGo.transform.SetParent(v, false);
            heapGo.transform.localPosition = new Vector3(-1.35f, 0.75f, -0.6f);
            var heap = heapGo.AddComponent<CarrierBananaVisual>();
            heap.BananaMesh = _banana; heap.BodyMaterials = _bodies; heap.TipMaterial = _tip; heap.KindArt = _kindArt;
            heap.MaxShown = 18; heap.Round = false; heap.HalfSize = new Vector2(0.36f, 0.36f);
            heap.FloorCenter = Vector3.zero; heap.FillHeight = 0.05f; heap.MoundHeight = 0.3f; heap.BananaScale = 2f;
            var fill = heapGo.AddComponent<CarrierAlwaysFull>();
            fill.Heap = heap;
            crate.name = "AmmoCrate";

            fac.Recoil = recoil;
            fac.RecoilDistance = 0.3f;
            fac.ShotsPerSecond = 2.5f;

            // Arc from the muzzle to the pit centre, in world space under the facility root.
            var tmpPivot = barrel; // muzzle position in world
            Vector3 muzzle = tmpPivot.TransformPoint(new Vector3(0f, 0f, 2.45f));
            var flow = Flow(fac.transform, "CannonArc", new[]
            {
                fac.transform.InverseTransformPoint(muzzle),
                fac.transform.InverseTransformPoint(new Vector3(pit.x, 0.45f, pit.z)),
            }, true, 7f, 80, 300000f, 16f, 2.6f);
            flow.Spin = 540f;
            flow.Jitter = 0.5f;
            flow.transform.SetParent(v, true);
            fac.Flows = new[] { flow };
            v.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ tier 8: secret pipeline

        private static void BuildPipeline(Transform root, AutomationDriver driver, Vector3 intake, Vector3 pit)
        {
            var copper = B.Mat("M_Pipe_Copper", B.Hex("#B8733A"), 0.85f, 0.5f);
            var gold = B.Mat("M_Gold", B.Hex("#FFC21A"), 1f, 0.75f);
            var dark = B.Mat("M_Pit_Abyss", B.Hex("#050403"), 0f, 0f, true);

            var fac = MakeFacility(root, "SecretPipeline", Core.Facility.Pipeline, driver, out var v);
            // Buried pipe ("secret"): intake funnel at the pile, hatches along the route, a riser on the pit's east side.
            Vector3 riser = new Vector3(pit.x + 2.65f, 0f, pit.z);
            Vector3 flat = riser - new Vector3(intake.x, 0f, intake.z);
            float len = flat.magnitude;
            fac.transform.position = intake;
            fac.transform.rotation = Quaternion.LookRotation(flat.normalized);

            var funnel = B.Node(v, "Funnel", new Vector3(0f, 1.3f, -0.4f), new Vector3(-30f, 0f, 0f));
            B.Part(funnel, "Mouth", PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.2f, 0.3f, 2.2f), copper);
            B.Part(funnel, "MouthDark", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(1.85f, 0.16f, 1.85f), dark);
            B.Part(funnel, "Neck", PrimitiveType.Cylinder, new Vector3(0f, -0.6f, 0f), new Vector3(1.0f, 0.5f, 1.0f), copper);
            fac.Pulse = funnel;
            fac.PulseAmount = 0.05f;
            B.Part(v, "DownPipe", PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0.55f), new Vector3(0.9f, 0.7f, 0.9f), copper, new Vector3(55f, 0f, 0f))
                .AddComponent<CapsuleCollider>();

            int hatches = Mathf.Max(2, Mathf.FloorToInt(len / 3f));
            for (int i = 1; i < hatches; i++)
            {
                float z = len * i / hatches;
                B.Part(v, "Hatch" + i, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, z), new Vector3(1.1f, 0.02f, 1.1f), copper);
                B.Part(v, "HatchRim" + i, PrimitiveType.Cylinder, new Vector3(0f, 0.015f, z), new Vector3(1.3f, 0.015f, 1.3f), gold);
            }
            // Petra's valve on the middle hatch (spins while it flows).
            float vz = len * (hatches / 2) / hatches;
            B.Part(v, "ValveStem", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, vz), new Vector3(0.12f, 0.35f, 0.12f), gold);
            var wheel = B.Node(v, "ValveWheelPivot", new Vector3(0f, 0.72f, vz), new Vector3(0f, 0f, 90f));
            B.Part(wheel, "ValveWheel", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.8f, 0.04f, 0.8f), gold);
            B.Part(wheel, "Spoke1", PrimitiveType.Cube, Vector3.zero, new Vector3(0.05f, 0.05f, 0.78f), gold);
            B.Part(wheel, "Spoke2", PrimitiveType.Cube, Vector3.zero, new Vector3(0.05f, 0.78f, 0.05f), gold);
            fac.Spinners = new[] { wheel };
            fac.SpinDegreesPerSecond = 90f;

            // Riser + spout beside the pit, facing the hole.
            var spoutRoot = B.Node(v, "Riser", Vector3.zero);
            spoutRoot.position = riser;
            spoutRoot.rotation = Quaternion.LookRotation(new Vector3(pit.x - riser.x, 0f, pit.z - riser.z).normalized);
            B.Part(spoutRoot, "Column", PrimitiveType.Cylinder, new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 0.75f, 0.8f), copper)
                .AddComponent<CapsuleCollider>();
            B.Part(spoutRoot, "Collar", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(1.1f, 0.05f, 1.1f), gold);
            B.Part(spoutRoot, "Elbow", PrimitiveType.Sphere, new Vector3(0f, 1.5f, 0f), Vector3.one * 0.85f, copper);
            B.Part(spoutRoot, "Spout", PrimitiveType.Cylinder, new Vector3(0f, 1.55f, 0.45f), new Vector3(0.65f, 0.35f, 0.65f), copper, new Vector3(75f, 0f, 0f));

            B.Sign(v, "GİZLİ DEĞİL\n<size=55%>Kraliyet boru hattı</size>", new Vector3(1.4f, 1.3f, 1.6f), new Vector3(1.6f, 0.5f, 0.06f), 90f);

            var suck = Flow(v, "IntakeFlow", new[]
            {
                new Vector3(0f, 2.6f, -5.5f), new Vector3(0f, 2.0f, -2.2f), new Vector3(0f, 1.4f, -0.4f),
            }, false, 0f, 40, 2000000f, 7f, 2.2f);
            suck.Spin = 720f;
            suck.Jitter = 1.2f;
            var gush = Flow(spoutRoot, "SpoutFlow", new[]
            {
                new Vector3(0f, 1.6f, 0.75f), new Vector3(0f, 1.35f, 1.5f), new Vector3(0f, 0.45f, 2.65f),
            }, false, 0f, 30, 2000000f, 6f, 2.2f);
            gush.Spin = 400f;
            gush.Jitter = 0.5f;
            fac.Flows = new[] { suck, gush };
            v.gameObject.SetActive(false);
        }
    }
}
