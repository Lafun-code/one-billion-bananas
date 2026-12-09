using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    public class BananaKindTests
    {
        [Test]
        public void Values_FollowTheDesignTable()
        {
            Assert.AreEqual(1.0, BananaKinds.ValueMultiplier(BananaKind.Normal));
            Assert.AreEqual(0.5, BananaKinds.ValueMultiplier(BananaKind.Unripe));
            Assert.AreEqual(500.0, BananaKinds.ValueMultiplier(BananaKind.Golden));
            Assert.AreEqual(10_000.0, BananaKinds.ValueMultiplier(BananaKind.Emerald));
            Assert.AreEqual(1.0 / 5_000, BananaKinds.Chance(BananaKind.Golden), 1e-12);
            Assert.AreEqual(1.0 / 100_000, BananaKinds.Chance(BananaKind.Emerald), 1e-12);
        }

        [Test]
        public void Chances_SumToOne_AndMeanValueStaysNearOne()
        {
            double sum = 0;
            for (int k = 0; k < BananaKinds.Count; k++) sum += BananaKinds.Chance((BananaKind)k);
            Assert.AreEqual(1.0, sum, 1e-12);
            // 0.12×0.5 + 0.87979×1 + 0.0002×500 + 0.00001×10000 = 1.13979: balance barely moves.
            Assert.AreEqual(1.13979, BananaKinds.ExpectedMultiplier, 1e-9);
        }

        [Test]
        public void Roll_MapsTheUnitIntervalToKinds()
        {
            Assert.AreEqual(BananaKind.Emerald, BananaKinds.Roll(0));
            Assert.AreEqual(BananaKind.Emerald, BananaKinds.Roll(BananaKinds.EmeraldChance * 0.99));
            Assert.AreEqual(BananaKind.Golden, BananaKinds.Roll(BananaKinds.EmeraldChance * 1.01));
            Assert.AreEqual(BananaKind.Unripe, BananaKinds.Roll(0.05));
            Assert.AreEqual(BananaKind.Normal, BananaKinds.Roll(0.5));
            Assert.AreEqual(BananaKind.Normal, BananaKinds.Roll(0.05, unripeScale: 0), "no green outside green patches");
            Assert.AreEqual(BananaKind.Golden, BananaKinds.Roll(0.0001, unripeScale: 0), "rare kinds ignore the patches");
        }

        [Test]
        public void Roll_UniformSample_HitsTheShares()
        {
            const int n = 1_000_000;
            var c = new BananaCounts();
            for (int i = 0; i < n; i++) c.Add(BananaKinds.Roll((i + 0.5) / n), 1);
            Assert.AreEqual(n * BananaKinds.UnripeChance, c.Unripe, 2);
            Assert.AreEqual(n * BananaKinds.GoldenChance, c.Golden, 1);
            Assert.AreEqual(n * BananaKinds.EmeraldChance, c.Emerald, 1);
        }

        [Test]
        public void Counts_ValueUnits_SumsMultipliers()
        {
            var c = new BananaCounts { Normal = 3, Unripe = 2, Golden = 1, Emerald = 1 };
            Assert.AreEqual(7L, c.Total);
            Assert.AreEqual(3 + 1 + 500 + 10_000, c.ValueUnits, 1e-9);
        }

        [Test]
        public void CarrierLoad_TracksKinds_AndRemovesRarestFirst()
        {
            var load = new CarrierLoad(10);
            load.Add(5);
            load.Add(2, BananaKind.Unripe);
            load.Add(1, BananaKind.Golden);
            Assert.AreEqual(2L, load.Add(5, BananaKind.Emerald), "only the free room is accepted");
            Assert.AreEqual(10L, load.Count);
            Assert.AreEqual(load.Count, load.Kinds.Total);

            Assert.AreEqual(4L, load.Remove(4, out var taken));
            Assert.AreEqual(2L, taken.Emerald);
            Assert.AreEqual(1L, taken.Golden);
            Assert.AreEqual(1L, taken.Unripe);
            Assert.AreEqual(0L, taken.Normal);

            Assert.AreEqual(6L, load.TakeAll(out var rest));
            Assert.AreEqual(5L, rest.Normal);
            Assert.AreEqual(1L, rest.Unripe);
            Assert.AreEqual(0L, load.Kinds.Total);
        }
    }
}
