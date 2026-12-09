using BillionBananas.Core;
using NUnit.Framework;
using UnityEngine;

namespace BillionBananas.Tests
{
    [TestFixture]
    public class UpgradeTests
    {
        private UpgradeDefinition _def;
        private UpgradeDefinition _prereq;

        [SetUp]
        public void SetUp()
        {
            _def = ScriptableObject.CreateInstance<UpgradeDefinition>();
            _def.Id = "test";
            _def.MaxLevel = 3;
            _def.BaseCost = 10;
            _def.CostMultiplier = 2;
            _prereq = ScriptableObject.CreateInstance<UpgradeDefinition>();
            _prereq.Id = "prereq";
            _prereq.MaxLevel = 3;
            _prereq.BaseCost = 1;
            _prereq.CostMultiplier = 1;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_def);
            Object.DestroyImmediate(_prereq);
        }

        [Test]
        public void CostForLevel_GrowsGeometrically()
        {
            Assert.AreEqual(10.0, _def.CostForLevel(0), 1e-9);
            Assert.AreEqual(40.0, _def.CostForLevel(2), 1e-9);
        }

        [Test]
        public void ValueAt_Add()
        {
            _def.Mode = ValueMode.Add;
            _def.BaseValue = 1;
            _def.PerLevel = 1;
            Assert.AreEqual(5f, _def.ValueAt(4), 1e-5f);
        }

        [Test]
        public void ValueAt_Multiply()
        {
            _def.Mode = ValueMode.Multiply;
            _def.BaseValue = 1;
            _def.PerLevel = 2;
            Assert.AreEqual(8f, _def.ValueAt(3), 1e-5f);
        }

        [Test]
        public void TryBuy_Insufficient_FailsAndKeepsMoney()
        {
            var eco = new EconomyState(money: 5);
            var ups = new UpgradeState();
            Assert.IsFalse(ups.TryBuy(_def, eco));
            Assert.AreEqual(5.0, eco.Money);
            Assert.AreEqual(0, ups.GetLevel(_def));
        }

        [Test]
        public void TryBuy_Success_DeductsAndLevelsUp()
        {
            var eco = new EconomyState(money: 100);
            var ups = new UpgradeState();
            int changed = 0;
            ups.Changed += () => changed++;
            Assert.IsTrue(ups.TryBuy(_def, eco));
            Assert.AreEqual(90.0, eco.Money);
            Assert.AreEqual(1, ups.GetLevel(_def));
            Assert.AreEqual(1, changed);
            Assert.AreEqual(1, ups.Levels["test"]);
        }

        [Test]
        public void TryBuy_AtMaxLevel_Fails()
        {
            _def.MaxLevel = 1;
            var eco = new EconomyState(money: 1000);
            var ups = new UpgradeState();
            Assert.IsTrue(ups.TryBuy(_def, eco));
            double before = eco.Money;
            Assert.IsFalse(ups.TryBuy(_def, eco));
            Assert.AreEqual(before, eco.Money);
            Assert.AreEqual(1, ups.GetLevel(_def));
        }

        [Test]
        public void TryBuy_PrereqUnmet_Fails()
        {
            _def.Requires = _prereq;
            _def.RequiresLevel = 2;
            var eco = new EconomyState(money: 1000);
            var ups = new UpgradeState();
            ups.TryBuy(_prereq, eco); // level 1 only
            double before = eco.Money;
            Assert.IsFalse(ups.CanBuy(_def, eco));
            Assert.IsFalse(ups.TryBuy(_def, eco));
            Assert.AreEqual(before, eco.Money);
        }

        [Test]
        public void TryBuy_PrereqMet_Succeeds()
        {
            _def.Requires = _prereq;
            _def.RequiresLevel = 2;
            var eco = new EconomyState(money: 1000);
            var ups = new UpgradeState();
            ups.TryBuy(_prereq, eco);
            ups.TryBuy(_prereq, eco);
            Assert.IsTrue(ups.TryBuy(_def, eco));
            Assert.AreEqual(1, ups.GetLevel(_def));
        }

        [Test]
        public void GetLevel_Unknown_IsZero_AndValueUsesLevelZero()
        {
            _def.Mode = ValueMode.Add;
            _def.BaseValue = 5;
            _def.PerLevel = 1;
            var ups = new UpgradeState();
            Assert.AreEqual(0, ups.GetLevel(_def));
            Assert.AreEqual(5f, ups.Value(_def), 1e-5f);
        }
    }
}
