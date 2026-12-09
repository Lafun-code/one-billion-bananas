using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    public class CarrierLoadTests
    {
        [Test]
        public void Add_ClampsToRoom()
        {
            var load = new CarrierLoad(500);
            Assert.AreEqual(300L, load.Add(300));
            Assert.AreEqual(200L, load.Add(999), "only the free room is accepted");
            Assert.AreEqual(500L, load.Count);
            Assert.IsTrue(load.IsFull);
            Assert.AreEqual(0L, load.Add(1));
            Assert.AreEqual(0L, load.Add(-5));
        }

        [Test]
        public void FillQuota_AccumulatesFractions()
        {
            var load = new CarrierLoad(500);
            long total = 0;
            for (int i = 0; i < 60; i++) total += load.FillQuota(250, 1.0 / 60.0);
            Assert.AreEqual(250L, total, 1L, "one second at 250/s gives ~250");
        }

        [Test]
        public void FillQuota_NeverExceedsRoom()
        {
            var load = new CarrierLoad(10);
            load.Add(8);
            Assert.AreEqual(2L, load.FillQuota(250, 1.0));
        }

        [Test]
        public void FillQuota_ZeroWhenFullOrInvalid()
        {
            var load = new CarrierLoad(5);
            load.Add(5);
            Assert.AreEqual(0L, load.FillQuota(250, 1.0));
            var empty = new CarrierLoad(5);
            Assert.AreEqual(0L, empty.FillQuota(0, 1.0));
            Assert.AreEqual(0L, empty.FillQuota(250, -1.0));
        }

        [Test]
        public void ResetFill_DropsStoredFraction()
        {
            var load = new CarrierLoad(500);
            Assert.AreEqual(0L, load.FillQuota(1, 0.9));
            load.ResetFill();
            Assert.AreEqual(0L, load.FillQuota(1, 0.5), "fraction from before the reset is gone");
        }

        [Test]
        public void TakeAll_EmptiesAndReturnsCount()
        {
            var load = new CarrierLoad(500);
            load.Add(123);
            Assert.AreEqual(123L, load.TakeAll());
            Assert.AreEqual(0L, load.Count);
            Assert.AreEqual(0L, load.TakeAll());
        }

        [Test]
        public void Remove_TakesUpToCount()
        {
            var load = new CarrierLoad(500);
            load.Add(10);
            Assert.AreEqual(4L, load.Remove(4));
            Assert.AreEqual(6L, load.Count);
            Assert.AreEqual(6L, load.Remove(100));
            Assert.AreEqual(0L, load.Remove(-3));
            Assert.AreEqual(0L, load.Count);
        }

        [Test]
        public void Capacity_NeverNegative_AndRoomNeverNegative()
        {
            var load = new CarrierLoad(100);
            load.Add(100);
            load.Capacity = 50;
            Assert.AreEqual(0L, load.Room, "count above a lowered capacity is kept, room is zero");
            Assert.AreEqual(100L, load.Count);
            load.Capacity = -3;
            Assert.AreEqual(0L, load.Capacity);
        }
    }
}
