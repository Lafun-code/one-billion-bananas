using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    public class MonkeyTierTests
    {
        [Test]
        public void Ultra_CastsThreeTimesTheWizard() =>
            Assert.AreEqual(3f * MonkeyTiers.CastRate(MonkeyTier.Wizard), MonkeyTiers.CastRate(MonkeyTier.Ultra), 1e-4f);

        [Test]
        public void Helper_TakesAnything_WizardSkipsUnripe_UltraPrefersRares()
        {
            foreach (BananaKind k in System.Enum.GetValues(typeof(BananaKind)))
                Assert.AreEqual(0, MonkeyTiers.Priority(MonkeyTier.Helper, k), "helper " + k);
            Assert.AreEqual(-1, MonkeyTiers.Priority(MonkeyTier.Wizard, BananaKind.Unripe));
            Assert.AreEqual(0, MonkeyTiers.Priority(MonkeyTier.Wizard, BananaKind.Golden), "wizard is not choosy about rares");
            Assert.AreEqual(-1, MonkeyTiers.Priority(MonkeyTier.Ultra, BananaKind.Unripe));
            Assert.Greater(MonkeyTiers.Priority(MonkeyTier.Ultra, BananaKind.Emerald), MonkeyTiers.Priority(MonkeyTier.Ultra, BananaKind.Golden));
            Assert.Greater(MonkeyTiers.Priority(MonkeyTier.Ultra, BananaKind.Golden), MonkeyTiers.Priority(MonkeyTier.Ultra, BananaKind.Normal));
        }

        [Test]
        public void Upgrades_AddUp_AndUltraIsTheTop()
        {
            Assert.AreEqual(0, MonkeyTiers.UpgradesSpent(MonkeyTier.Helper));
            Assert.AreEqual(MonkeyTiers.UpgradeCost(MonkeyTier.Wizard), MonkeyTiers.UpgradesSpent(MonkeyTier.Wizard));
            Assert.AreEqual(MonkeyTiers.UpgradeCost(MonkeyTier.Wizard) + MonkeyTiers.UpgradeCost(MonkeyTier.Ultra),
                MonkeyTiers.UpgradesSpent(MonkeyTier.Ultra));
            Assert.IsTrue(MonkeyTiers.CanUpgrade(MonkeyTier.Wizard));
            Assert.IsFalse(MonkeyTiers.CanUpgrade(MonkeyTier.Ultra));
        }

        [Test]
        public void EveryMonkey_CostsMoreThanTheLast()
        {
            var b = new BuildState();
            double first = b.NextPrice(BuildFamily.Monkey);
            Assert.AreEqual(20_000, first);
            var eco = new EconomyState();
            eco.AddMoney(1_000_000);
            Assert.IsTrue(b.TryBuy(BuildFamily.Monkey, eco));
            Assert.Greater(b.NextPrice(BuildFamily.Monkey), first);
        }
    }
}
