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

        private BananaPileVisual MakeVisual(int count)
        {
            var go = _rig.Own(new GameObject("PileVisual"));
            go.transform.position = new Vector3(0f, 0f, 50f);
            var v = go.AddComponent<BananaPileVisual>();
            v.Count = count;
            v.Radius = 3f;
            v.Height = 1.5f;
            v.Rebuild();
            return v;
        }

        [Test]
        public void PileVisual_BuildsRequestedInstanceCount()
        {
            var v = MakeVisual(500);
            Assert.AreEqual(500, v.InstanceCount);
        }

        [Test]
        public void PileVisual_TryRemoveNearest_RemovesClosestInstance()
        {
            var v = MakeVisual(500);
            var probe = v.transform.position + new Vector3(0f, 1.5f, 0f); // top of the dome
            Assert.IsTrue(v.TryRemoveNearest(probe, out Pose pose));
            Assert.AreEqual(499, v.InstanceCount);
            float removedDist = Vector3.Distance(pose.position, probe);
            Assert.IsFalse(v.TryFindNearest(probe, out Pose next) && Vector3.Distance(next.position, probe) < removedDist - 1e-4f,
                "the removed instance must have been the nearest one");
        }

        [Test]
        public void PileTake_RemovesVisualInstanceAndSpawnsThere()
        {
            var v = MakeVisual(500);
            var pileGo = _rig.Own(new GameObject("Pile"));
            var pile = pileGo.AddComponent<BananaPile>();
            pile.Session = _rig.Session;
            pile.Pool = _rig.Pool;
            pile.Instances = v;
            var near = v.transform.position + new Vector3(0f, 1.5f, -0.5f);
            Assert.IsTrue(v.TryFindNearest(near, out Pose expected));
            var spawned = new List<Banana>();
            Assert.AreEqual(1, pile.Take(1, spawned, near));
            Assert.AreEqual(499, v.InstanceCount);
            Assert.Less(Vector3.Distance(spawned[0].transform.position, expected.position), 0.001f);
        }
    }
}
