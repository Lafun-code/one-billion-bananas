using System.Collections.Generic;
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
                foreach (var q in taken) Assert.Greater(Vector3.Distance(q, p.position), 1e-4f, "taken bananas are not refilled");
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
    }
}
