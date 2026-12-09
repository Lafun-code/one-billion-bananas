using System.Collections.Generic;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BillionBananas.Tests
{
    public class BananaVisualTests
    {
        private TestRig _rig;
        private readonly List<Object> _assets = new List<Object>();

        [SetUp]
        public void SetUp() => _rig = TestRig.Create(10);

        [TearDown]
        public void TearDown()
        {
            _rig.Destroy();
            foreach (var a in _assets) if (a != null) Object.Destroy(a);
            _assets.Clear();
        }

        private static int Triangles(Mesh m)
        {
            int t = 0;
            for (int i = 0; i < m.subMeshCount; i++) t += (int)m.GetIndexCount(i) / 3;
            return t;
        }

        [Test]
        public void BananaMesh_Lod0_FitsPolyBudget()
        {
            var mesh = ProceduralBananaMesh.Build(ProceduralBananaMesh.Lod0Segments);
            _assets.Add(mesh);
            int tris = Triangles(mesh);
            Assert.That(tris, Is.InRange(100, 160), "Art Design LOD0 budget");
            Assert.AreEqual(2, mesh.subMeshCount, "body + tips");
            Assert.Greater(mesh.bounds.size.x, 0.18f, "banana is ~0.2 m long along X");
            Assert.Greater(mesh.bounds.size.y, mesh.bounds.size.z * 0.9f, "curved in the XY plane");
        }

        [Test]
        public void BananaMesh_Lod1_IsCheaper()
        {
            var lod1 = ProceduralBananaMesh.Build(ProceduralBananaMesh.Lod1Segments);
            _assets.Add(lod1);
            Assert.That(Triangles(lod1), Is.InRange(40, 80), "Art Design LOD1 budget");
        }

#if UNITY_EDITOR
        [Test]
        public void BananaMeshAssets_FromBlender_FitBudgetAndLayout()
        {
            // SM_Banana_LOD0/LOD1 are modelled in Blender (Docs/Tech/Muz Modeli.md); the code-built mesh is only a fallback.
            var lod0 = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Meshes/SM_Banana_LOD0.asset");
            var lod1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Meshes/SM_Banana_LOD1.asset");
            Assert.IsNotNull(lod0); Assert.IsNotNull(lod1);
            Assert.That(Triangles(lod0), Is.InRange(100, 160), "Art Design LOD0 budget");
            Assert.That(Triangles(lod1), Is.InRange(40, 60), "Art Design LOD1 budget");
            foreach (var m in new[] { lod0, lod1 })
            {
                Assert.AreEqual(2, m.subMeshCount, "peel + stem/tip caps");
                Assert.That(m.bounds.size.x, Is.InRange(0.2f, 0.26f), "~0.21 m body along X");
                Assert.Greater(m.bounds.center.y, 0f, "bends up (+Y) like the procedural mesh");
                Assert.Less(m.bounds.center.x, 0f, "stem on -X like the procedural mesh");
            }
        }
#endif

        private BananaPileVisual MakeVisual()
        {
            var go = _rig.Own(new GameObject("PileVisual"));
            go.transform.position = new Vector3(0f, 0f, 50f);
            var v = go.AddComponent<BananaPileVisual>();
            v.Radius = 3f;
            v.Height = 1.5f;
            v.GridStep = 0.25f;
            v.Rebuild();
            return v;
        }

        private static Vector3 Top(BananaPileVisual v) => v.transform.position + Vector3.up * v.PeakHeight;

        [Test]
        public void PileVisual_BuildsMountainFieldSkinAndCollider()
        {
            var v = MakeVisual();
            Assert.IsNotNull(v.Field);
            Assert.That(v.PeakHeight, Is.InRange(0.9f, 2.4f), "peak ≈ Height (summits from the lobes)");
            Assert.That(v.FootRadius, Is.InRange(2f, 4.6f), "foot ≈ Radius");
            Assert.Greater(v.SkinChunkCount, 0);
            Assert.IsNotNull(v.ColliderRoot, "play mode builds the walkable collider");
            Assert.IsTrue(Physics.Raycast(v.transform.position + Vector3.up * 10f, Vector3.down, out var hit, 20f));
            Assert.AreEqual(v.SurfaceHeight(hit.point) - v.ColliderInset, hit.point.y, 0.08f, "collider follows the surface");
        }

        [Test]
        public void PileVisual_TryRemoveNearest_RemovesClosestInstance()
        {
            var v = MakeVisual();
            var probe = Top(v);
            Assert.IsTrue(v.TryFindNearest(probe, out Pose expected));
            Assert.IsTrue(v.TryRemoveNearest(probe, out Pose pose));
            Assert.Less(Vector3.Distance(pose.position, expected.position), 1e-4f, "the removed banana was the nearest one");
            Assert.IsTrue(v.TryFindNearest(probe, out Pose next));
            Assert.Greater(Vector3.Distance(next.position, pose.position), 1e-3f, "a taken banana is gone");
        }

        [Test]
        public void PileVisual_Digging_RemovesForGood_AndLeavesACrater()
        {
            var v = MakeVisual();
            var probe = Top(v);
            float before = v.SurfaceHeight(probe);
            v.TryFindNearest(probe, out Pose first);
            var taken = new List<Vector3>();
            for (int i = 0; i < 120; i++)
            {
                Assert.IsTrue(v.TryRemoveNearest(probe, out Pose p));
                // A taken banana stays gone in the top layers; it may come back only once the height field puts it
                // deeper than that (the volume there is still bananas), never as a hole-free top banana.
                foreach (var q in taken)
                    if (Vector3.Distance(q, p.position) < 1e-4f)
                        Assert.Less(p.position.y, v.SurfaceHeight(p.position) - v.TakenHiddenDepth + 0.06f,
                            "a taken banana only comes back below the top layers");
                taken.Add(p.position);
            }
            Assert.Less(v.SurfaceHeight(probe), before - 0.3f, "the dug spot is a crater in the height field (skin + collider)");
            Assert.AreEqual(120 * v.BananaVolume, v.Field.DugVolume, 120 * v.BananaVolume * 0.05f, "volume per banana");
            Assert.IsTrue(v.TryFindNearest(probe, out Pose deeper), "the crater is lined with deeper bananas");
            Assert.Less(deeper.position.y, first.position.y - 0.2f);
        }

        [Test]
        public void PileTake_RemovesVisualInstanceAndSpawnsThere()
        {
            var v = MakeVisual();
            var pileGo = _rig.Own(new GameObject("Pile"));
            var pile = pileGo.AddComponent<BananaPile>();
            pile.Session = _rig.Session;
            pile.Pool = _rig.Pool;
            pile.Instances = v;
            var near = Top(v) + new Vector3(0f, 0f, -0.5f);
            Assert.IsTrue(v.TryFindNearest(near, out Pose expected));
            var spawned = new List<Banana>();
            Assert.AreEqual(1, pile.Take(1, spawned, near));
            Assert.Less(Vector3.Distance(spawned[0].transform.position, expected.position), 0.001f);
            Assert.IsTrue(v.TryFindNearest(near, out Pose next));
            Assert.Greater(Vector3.Distance(next.position, expected.position), 1e-3f);
        }

        [Test]
        public void MountainShape_IsClimbableAndRightSized()
        {
            var field = new PileHeightField(new PileShape(4242, 0.28f), 60f, 40f, 1f);
            Assert.That(field.Peak, Is.InRange(34f, 56f), "≈ 40 m mountain");
            Assert.That(field.FootRadius, Is.InRange(50f, 95f), "≈ 60 m footprint");
            int land = 0, steep = 0;
            for (int j = 1; j < field.Size - 1; j++)
                for (int i = 1; i < field.Size - 1; i++)
                {
                    if (field.VertexHeight(i, j) <= 0.2f) continue;
                    land++;
                    if (Vector3.Angle(field.VertexNormal(i, j), Vector3.up) > 55f) steep++;
                }
            Assert.Greater(land, 1000);
            Assert.Less(steep, land * 0.03f, "almost all of the mountain is walkable at the player's slope limit");
        }
            // ---------------------------------------------------------------- banana kinds

        private BananaKindArt MakeKindArt()
        {
            var art = ScriptableObject.CreateInstance<BananaKindArt>();
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            art.Unripe = new Material(lit) { name = "U" };
            art.Golden = new Material(lit) { name = "G" };
            art.Emerald = new Material(lit) { name = "E" };
            art.EmeraldTip = art.Golden;
            art.EmeraldMesh = ProceduralBananaMesh.Build(ProceduralBananaMesh.Lod1Segments);
            return art;
        }

        [Test]
        public void KindGroups_PutKindsAfterTheNormalTints()
        {
            var art = MakeKindArt();
            var tip = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var normal = new Mesh();
            var g = new KindGroups(new Material[3], art);
            Assert.AreEqual(6, g.Count, "3 normal tints + unripe, golden, emerald");
            Assert.AreEqual(BananaKind.Normal, g.KindOf(2));
            Assert.AreEqual(BananaKind.Unripe, g.KindOf(3));
            Assert.AreEqual(4, g.GroupOf(BananaKind.Golden, 7));
            Assert.AreEqual(1, g.GroupOf(BananaKind.Normal, 7), "normals keep their tint variant");
            Assert.AreSame(art.Golden, g.Body(4, new Material[3]));
            Assert.AreSame(art.EmeraldMesh, g.MeshFor(5, normal), "emerald draws the crystal mesh");
            Assert.AreSame(normal, g.MeshFor(4, normal));
            Assert.AreSame(art.EmeraldTip, g.Tip(5, tip));
            Assert.AreSame(tip, g.Tip(4, tip));
            Assert.AreEqual(3, new KindGroups(new Material[3], null).Count, "no art = no kind groups");
        }

        [Test]
        public void PileVisual_WithKindArt_HasGreenPatchesAndMostlyNormalBananas()
        {
            var go = _rig.Own(new GameObject("KindPile"));
            go.transform.position = new Vector3(0f, 0f, 80f);
            var v = go.AddComponent<BananaPileVisual>();
            v.Radius = 8f;
            v.Height = 3f;
            v.GridStep = 0.25f;
            v.BodyMaterials = new[] { new Material(Shader.Find("Universal Render Pipeline/Lit")) };
            v.KindArt = MakeKindArt();
            v.Rebuild();
            var c = v.CountKinds(8f);
            Assert.Greater(c.Total, 5000);
            double green = (double)c.Unripe / c.Total;
            Assert.That(green, Is.InRange(0.03, 0.3), "≈12% green on average, in patches: " + c);
            Assert.Greater(c.Normal, c.Total / 2);
            Assert.LessOrEqual(c.Golden, c.Total / 500 + 5, "golden is rare: " + c);

            var probe = v.transform.position + Vector3.up * v.PeakHeight;
            Assert.IsTrue(v.TryRemoveNearest(probe, out _, out BananaKind kind));
            Assert.That((int)kind, Is.InRange(0, BananaKinds.Count - 1));
        }

        [Test]
        public void Banana_SetKind_SwapsPeelAndCrystalMesh_AndSpawnResetsIt()
        {
            var art = MakeKindArt();
            var go = _rig.Own(new GameObject("KindBanana"));
            go.AddComponent<Rigidbody>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var normalMesh = new Mesh();
            visual.AddComponent<MeshFilter>().sharedMesh = normalMesh;
            var r = visual.AddComponent<MeshRenderer>();
            var peel = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var tip = new Material(peel);
            r.sharedMaterials = new[] { peel, tip };
            var b = go.AddComponent<Banana>();
            b.KindArt = art;

            b.SetKind(BananaKind.Golden);
            Assert.AreEqual(BananaKind.Golden, b.Kind);
            Assert.AreSame(art.Golden, r.sharedMaterials[0]);
            Assert.AreSame(normalMesh, visual.GetComponent<MeshFilter>().sharedMesh);

            b.SetKind(BananaKind.Emerald);
            Assert.AreSame(art.Emerald, r.sharedMaterials[0]);
            Assert.AreSame(art.EmeraldTip, r.sharedMaterials[1]);
            Assert.AreSame(art.EmeraldMesh, visual.GetComponent<MeshFilter>().sharedMesh);

            b.SetKind(BananaKind.Normal);
            Assert.AreSame(peel, r.sharedMaterials[0]);
            Assert.AreSame(tip, r.sharedMaterials[1]);
            Assert.AreSame(normalMesh, visual.GetComponent<MeshFilter>().sharedMesh);
        }

#if UNITY_EDITOR
        [Test]
        public void KindArtAsset_IsWired_AndEmeraldIsABlenderCrystal()
        {
            var art = UnityEditor.AssetDatabase.LoadAssetAtPath<BananaKindArt>("Assets/_Project/Data/BananaKindArt.asset");
            Assert.IsNotNull(art);
            Assert.IsNotNull(art.Unripe); Assert.IsNotNull(art.Golden); Assert.IsNotNull(art.Emerald);
            Assert.IsTrue(art.Golden.IsKeywordEnabled("_EMISSION"), "golden glows (Art Design §3)");
            Assert.IsTrue(art.Emerald.IsKeywordEnabled("_EMISSION"), "emerald glows lightly");
            Assert.IsTrue(art.Golden.enableInstancing && art.Emerald.enableInstancing && art.Unripe.enableInstancing);
            foreach (var m in new[] { art.EmeraldMesh, art.EmeraldMeshLod1 })
            {
                Assert.IsNotNull(m);
                Assert.AreEqual(2, m.subMeshCount, "gem body + stem stub");
                Assert.LessOrEqual(Triangles(m), 160, "LOD0 budget");
                Assert.That(m.bounds.size.x, Is.InRange(0.2f, 0.26f), "same ~0.21 m layout as the banana");
                Assert.Greater(m.bounds.center.y, 0f, "bends up (+Y)");
            }
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<Banana>("Assets/_Project/Prefabs/Banana.prefab");
            Assert.AreSame(art, prefab.KindArt, "physics bananas can show their kind");
        }
#endif
    }
}
