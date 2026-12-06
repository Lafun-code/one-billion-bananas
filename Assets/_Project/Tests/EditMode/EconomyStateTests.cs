using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    [TestFixture]
    public class EconomyStateTests
    {
        [Test]
        public void NewState_HasBillionInPile()
        {
            var s = new EconomyState();
            Assert.AreEqual(1_000_000_000L, s.PileRemaining);
            Assert.AreEqual(0.0, s.Money);
        }

        [Test]
        public void TakeFromPile_ClampsToRemaining()
        {
            var s = new EconomyState(3);
            Assert.AreEqual(3L, s.TakeFromPile(5));
            Assert.AreEqual(0L, s.PileRemaining);
            Assert.AreEqual(3L, s.InFlight);
        }

        [Test]
        public void TakeFromPile_WhenEmpty_ReturnsZero()
        {
            Assert.AreEqual(0L, new EconomyState(0).TakeFromPile(1));
        }

        [Test]
        public void Sell_AddsMoneyAndSold()
        {
            var s = new EconomyState();
            s.TakeFromPile(10);
            s.Sell(10, 2.0);
            Assert.AreEqual(20.0, s.Money);
            Assert.AreEqual(10L, s.BananasSold);
            Assert.AreEqual(0L, s.InFlight);
        }

        [Test]
        public void ReturnToPile_RestoresCount()
        {
            var s = new EconomyState();
            s.TakeFromPile(5);
            s.ReturnToPile(5);
            Assert.AreEqual(1_000_000_000L, s.PileRemaining);
            Assert.AreEqual(0L, s.InFlight);
        }

        [Test]
        public void Conservation_HoldsAfterMixedOps()
        {
            var s = new EconomyState();
            s.TakeFromPile(100);
            s.Sell(40, 1.0);
            s.ReturnToPile(30);
            Assert.AreEqual(EconomyState.TotalBananas, s.PileRemaining + s.BananasSold + s.InFlight);
        }

        [Test]
        public void Sell_MoreThanInFlight_ClampsToInFlight()
        {
            var s = new EconomyState();
            s.TakeFromPile(2);
            s.Sell(5, 1.0);
            Assert.AreEqual(2L, s.BananasSold);
            Assert.AreEqual(0L, s.InFlight);
            Assert.AreEqual(EconomyState.TotalBananas, s.PileRemaining + s.BananasSold + s.InFlight);
        }

        [Test]
        public void TrySpend_Insufficient_ReturnsFalseAndKeepsMoney()
        {
            var s = new EconomyState(money: 5);
            Assert.IsFalse(s.TrySpend(10));
            Assert.AreEqual(5.0, s.Money);
        }

        [Test]
        public void TrySpend_Sufficient_Deducts()
        {
            var s = new EconomyState(money: 15);
            Assert.IsTrue(s.TrySpend(10));
            Assert.AreEqual(5.0, s.Money);
        }

        [Test]
        public void Changed_FiresOnEachMutation()
        {
            var s = new EconomyState(money: 100);
            int count = 0;
            s.Changed += () => count++;
            s.TakeFromPile(10);
            s.Sell(5, 1.0);
            s.ReturnToPile(5);
            s.TrySpend(10);
            Assert.AreEqual(4, count);
            s.TrySpend(1_000_000);
            Assert.AreEqual(4, count);
        }

        [Test]
        public void AddMoney_IncreasesMoneyAndFiresChanged()
        {
            var s = new EconomyState();
            int count = 0;
            s.Changed += () => count++;
            s.AddMoney(1000);
            Assert.AreEqual(1000.0, s.Money);
            Assert.AreEqual(1, count);
            s.AddMoney(-5);
            Assert.AreEqual(1000.0, s.Money);
            Assert.AreEqual(1, count);
        }

        [Test]
        public void IsComplete_OnlyWhenPileAndInFlightZero()
        {
            var s = new EconomyState(2);
            Assert.IsFalse(s.IsComplete);
            s.TakeFromPile(2);
            Assert.IsFalse(s.IsComplete);
            s.Sell(2, 1.0);
            Assert.IsTrue(s.IsComplete);
        }
    }
}
