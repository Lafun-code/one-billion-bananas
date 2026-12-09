using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BillionBananas.Tests
{
    public class CarrierVisualTests
    {
        [Test]
        public void Heap_ShowsBananasProportionalToFill()
        {
            var go = new GameObject("Heap");
            try
            {
                var heap = go.AddComponent<CarrierBananaVisual>();
                heap.MaxShown = 30;
                heap.Build();
                heap.SetFill(0, 50);
                Assert.AreEqual(0, heap.Shown);
                heap.SetFill(1, 50);
                Assert.AreEqual(1, heap.Shown, "one banana is always visible");
                heap.SetFill(25, 50);
                Assert.AreEqual(15, heap.Shown);
                heap.SetFill(50, 50);
                Assert.AreEqual(30, heap.Shown);
                heap.SetFill(500, 50);
                Assert.AreEqual(30, heap.Shown, "never more than MaxShown");
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        [Test]
        public void Vacuum_SuckAndDump_UpdateHeap()
        {
            var rig = TestRig.Create(2);
            try
            {
                var go = rig.Own(new GameObject("Vacuum"));
                var heap = new GameObject("Heap").AddComponent<CarrierBananaVisual>();
                heap.transform.SetParent(go.transform, false);
                var vac = go.AddComponent<VacuumGun>();
                vac.Heap = heap;
                vac.Capacity = 50;
                vac.Power = 50f;
                vac.Suck(rig.Session, null, Vector3.zero, 1f);
                Assert.AreEqual(heap.MaxShown, heap.Shown);

                var box = rig.Own(new GameObject("Box")).AddComponent<SellBox>();
                box.Session = rig.Session;
                vac.Dump(box, 1f); // 2 × power per second → the whole tank
                Assert.AreEqual(0, heap.Shown);
                Assert.AreEqual(50L, rig.Session.Economy.BananasSold);
            }
            finally
            {
                rig.Destroy();
            }
        }
    }
}
