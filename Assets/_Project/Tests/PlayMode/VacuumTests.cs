using BillionBananas.Core;
using BillionBananas.Gameplay;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    public class VacuumTests
    {
        private TestRig _rig;
        private VacuumGun _vac;
        private SellBox _box;

        [SetUp]
        public void SetUp()
        {
            _rig = TestRig.Create(10);
            _vac = _rig.Own(new GameObject("TestVacuum")).AddComponent<VacuumGun>();
            _vac.Capacity = 60;
            _vac.Power = 20f;
            _box = _rig.Own(new GameObject("TestSellBox")).AddComponent<SellBox>();
            _box.Session = _rig.Session;
            _box.Pool = _rig.Pool;
        }

        [TearDown]
        public void TearDown() => _rig.Destroy();

        [Test]
        public void Suck_TakesPowerTimesTime_AsInFlight()
        {
            Assert.AreEqual(10L, _vac.Suck(_rig.Session, null, Vector3.zero, 0.5f));
            Assert.AreEqual(10L, _vac.Count);
            Assert.AreEqual(10L, _rig.Session.Economy.InFlight);
            Assert.AreEqual(EconomyState.TotalBananas - 10, _rig.Session.Economy.PileRemaining);
        }

        [Test]
        public void Suck_CarriesFractionsAcrossFrames()
        {
            long total = 0;
            for (int i = 0; i < 60; i++) total += _vac.Suck(_rig.Session, null, Vector3.zero, 1f / 60f);
            Assert.AreEqual(20L, total, "20/s for one second in 60 frames");
        }

        [Test]
        public void Suck_StopsAtCapacity()
        {
            _vac.Suck(_rig.Session, null, Vector3.zero, 100f);
            Assert.AreEqual(60L, _vac.Count);
            Assert.IsTrue(_vac.IsFull);
            Assert.AreEqual(0L, _vac.Suck(_rig.Session, null, Vector3.zero, 1f));
            Assert.AreEqual(60L, _rig.Session.Economy.InFlight);
        }

        [Test]
        public void Suck_WhenPileShort_TakesRemaining()
        {
            _rig.Session.RequestTake(EconomyState.TotalBananas - 5);
            Assert.AreEqual(5L, _vac.Suck(_rig.Session, null, Vector3.zero, 10f));
            Assert.AreEqual(0L, _rig.Session.Economy.PileRemaining);
        }

        [Test]
        public void Dump_SellsAtDoubleRate_InPackets()
        {
            _vac.Suck(_rig.Session, null, Vector3.zero, 100f); // 60
            _vac.Dump(_box, 0.1f); // 40/s × 0.1 = 4 out, still pending (packet interval 0.25 s)
            Assert.AreEqual(56L, _vac.Count);
            Assert.AreEqual(0L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(60L, _rig.Session.Economy.InFlight, "pending bananas are still in flight");
            _vac.Dump(_box, 0.2f); // 8 more, packet due → all 12 sold
            Assert.AreEqual(48L, _vac.Count);
            Assert.AreEqual(12L, _rig.Session.Economy.BananasSold);
            _vac.Dump(_box, 0.05f); // 2 more pending
            _vac.StopUsing();
            Assert.AreEqual(14L, _rig.Session.Economy.BananasSold, "stopping sells what is pending");
            Assert.AreEqual(46L, _rig.Session.Economy.InFlight);
        }

        [Test]
        public void Dump_EmptyTank_DoesNothing()
        {
            Assert.AreEqual(0L, _vac.Dump(_box, 1f));
            Assert.AreEqual(0L, _rig.Session.Economy.BananasSold);
        }

        [Test]
        public void Absorb_LooseBanana_GoesIntoTankWithoutEconomyChange()
        {
            var list = new System.Collections.Generic.List<Banana>();
            var pile = _rig.Own(new GameObject("Pile")).AddComponent<BananaPile>();
            pile.Session = _rig.Session;
            pile.Pool = _rig.Pool;
            Assert.AreEqual(1, pile.Take(1, list));
            long inFlight = _rig.Session.Economy.InFlight;
            Assert.IsTrue(_vac.Absorb(list[0], _rig.Pool));
            Assert.AreEqual(1L, _vac.Count);
            Assert.AreEqual(inFlight, _rig.Session.Economy.InFlight);
            Assert.AreEqual(0, _rig.Pool.ActiveCount);
            Assert.IsFalse(_vac.Absorb(list[0], _rig.Pool), "an absorbed banana is not counted twice");
        }

        [Test]
        public void Upgrades_SetCapacityPowerRange()
        {
            var cap = Def("vacuum_capacity", ValueMode.Multiply, 60, 1.6f);
            var pow = Def("vacuum_power", ValueMode.Multiply, 20, 1.55f);
            var rng = Def("vacuum_range", ValueMode.Add, 5, 1.5f);
            _rig.Session.Catalog = new[] { cap, pow, rng };
            _vac.Session = _rig.Session;
            _vac.CapacityUpgrade = cap;
            _vac.PowerUpgrade = pow;
            _vac.RangeUpgrade = rng;
            _vac.enabled = false;
            _vac.enabled = true; // subscribes + syncs
            _rig.Session.Economy.AddMoney(1e9);
            Assert.IsTrue(_rig.Session.RequestBuyUpgrade(cap));
            Assert.IsTrue(_rig.Session.RequestBuyUpgrade(pow));
            Assert.IsTrue(_rig.Session.RequestBuyUpgrade(rng));
            Assert.AreEqual(96L, _vac.Capacity);
            Assert.AreEqual(31f, _vac.Power, 0.01f);
            Assert.AreEqual(6.5f, _vac.Range, 0.01f);
            Object.DestroyImmediate(cap);
            Object.DestroyImmediate(pow);
            Object.DestroyImmediate(rng);
        }

        [UnityTest]
        public IEnumerator FallenVacuum_ReturnsHomeAndKeepsCount()
        {
            var home = new Vector3(200f, 0f, 0f);
            var go = _rig.Own(new GameObject("FallingVacuum"));
            go.SetActive(false);
            go.transform.position = home;
            go.AddComponent<Rigidbody>();
            go.AddComponent<BoxCollider>();
            var vac = go.AddComponent<VacuumGun>();
            go.SetActive(true);
            vac.Suck(_rig.Session, null, Vector3.zero, 1f);
            long count = vac.Count;
            go.transform.position = home + Vector3.down * 50f;
            go.GetComponent<Rigidbody>().position = go.transform.position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Less(Vector3.Distance(go.transform.position, home), 1f);
            Assert.AreEqual(count, vac.Count);
        }

        private static UpgradeDefinition Def(string id, ValueMode mode, float baseValue, float per)
        {
            var d = ScriptableObject.CreateInstance<UpgradeDefinition>();
            d.Id = id;
            d.Mode = mode;
            d.BaseValue = baseValue;
            d.PerLevel = per;
            d.MaxLevel = 5;
            d.BaseCost = 1;
            d.CostMultiplier = 1;
            return d;
        }
    }
}
