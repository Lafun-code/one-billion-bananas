using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BillionBananas.Tests
{
    public class BucketTests
    {
        private TestRig _rig;
        private Bucket _bucket;
        private SellBox _box;

        [SetUp]
        public void SetUp()
        {
            _rig = TestRig.Create(10);
            _bucket = _rig.Own(new GameObject("TestBucket")).AddComponent<Bucket>();
            _bucket.Capacity = 50;
            _box = _rig.Own(new GameObject("TestSellBox")).AddComponent<SellBox>();
            _box.Session = _rig.Session;
            _box.Pool = _rig.Pool;
        }

        [TearDown]
        public void TearDown() => _rig.Destroy();

        [Test]
        public void Fill_ClampsToCapacity()
        {
            Assert.AreEqual(50L, _bucket.Fill(_rig.Session, 80));
            Assert.AreEqual(50L, _bucket.Count);
            Assert.AreEqual(50L, _rig.Session.Economy.InFlight);
            Assert.AreEqual(0L, _bucket.Fill(_rig.Session, 10), "full bucket takes nothing");
            Assert.AreEqual(50L, _rig.Session.Economy.InFlight);
        }

        [Test]
        public void Fill_WhenPileShort_TakesRemaining()
        {
            _rig.Session.RequestTake(EconomyState.TotalBananas - 10);
            Assert.AreEqual(10L, _bucket.Fill(_rig.Session, 50));
            Assert.AreEqual(10L, _bucket.Count);
            Assert.AreEqual(0L, _rig.Session.Economy.PileRemaining);
        }

        [Test]
        public void EmptyInto_SellsAll()
        {
            _bucket.Fill(_rig.Session, 50);
            Assert.AreEqual(50L, _bucket.EmptyInto(_box));
            Assert.AreEqual(50L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(0L, _bucket.Count);
            Assert.AreEqual(0L, _rig.Session.Economy.InFlight);
        }
    }
}
