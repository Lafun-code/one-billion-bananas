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
        public void Bucket_FillAndEmpty_UpdateHeap()
        {
            var rig = TestRig.Create(2);
            try
            {
                var go = rig.Own(new GameObject("Bucket"));
                go.AddComponent<BoxCollider>();
                var heap = new GameObject("Heap").AddComponent<CarrierBananaVisual>();
                heap.transform.SetParent(go.transform, false);
                var bucket = go.AddComponent<Bucket>();
                bucket.Heap = heap;
                bucket.Capacity = 50;
                bucket.Fill(rig.Session, 50);
                Assert.AreEqual(heap.MaxShown, heap.Shown);

                var boxGo = rig.Own(new GameObject("Box"));
                var box = boxGo.AddComponent<SellBox>();
                box.Session = rig.Session;
                Assert.AreEqual(50, bucket.EmptyInto(box));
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
