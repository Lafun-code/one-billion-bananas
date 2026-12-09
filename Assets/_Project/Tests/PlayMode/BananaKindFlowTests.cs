using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BillionBananas.Tests
{
    /// <summary>Banana kinds through sale, vacuum and stats (Docs/Design/Oynanis.md "Muz çeşitleri").</summary>
    public class BananaKindFlowTests
    {
        private TestRig _rig;
        private SellBox _box;

        [SetUp]
        public void SetUp()
        {
            _rig = TestRig.Create(10);
            _box = _rig.Own(new GameObject("TestSellBox")).AddComponent<SellBox>();
            _box.Session = _rig.Session;
            _box.Pool = _rig.Pool;
        }

        [TearDown]
        public void TearDown() => _rig.Destroy();

        [Test]
        public void Sell_MixedPacket_PaysEachKindItsMultiplier_AndCountsRares()
        {
            var s = _rig.Session;
            s.RequestTake(5);
            BananaKind rareKind = BananaKind.Normal;
            long rareCount = 0;
            s.RareSold += (k, n) => { rareKind = k; rareCount += n; };
            _box.SellBulk(new BananaCounts { Normal = 2, Unripe = 2, Golden = 1 });
            Assert.AreEqual(5L, s.Economy.BananasSold);
            Assert.AreEqual(2 + 1 + 500, s.Economy.Money, 1e-9);
            Assert.AreEqual(1L, s.Stats.Golden);
            Assert.AreEqual(BananaKind.Golden, rareKind);
            Assert.AreEqual(1L, rareCount);
        }

        [Test]
        public void Sell_Emerald_IsWorthTenThousand()
        {
            var s = _rig.Session;
            s.RequestTake(1);
            s.RequestSell(BananaKind.Emerald);
            Assert.AreEqual(10_000.0, s.Economy.Money, 1e-9);
            Assert.AreEqual(1L, s.Stats.Emerald);
        }

        [Test]
        public void Sell_ShortInFlight_KeepsTheRareOnes()
        {
            var s = _rig.Session;
            s.RequestTake(1); // only one banana is really in flight
            s.RequestSell(new BananaCounts { Normal = 3, Golden = 1 });
            Assert.AreEqual(1L, s.Economy.BananasSold);
            Assert.AreEqual(500.0, s.Economy.Money, 1e-9, "the golden one is sold first");
        }

        [Test]
        public void Vacuum_AbsorbedGoldenBanana_IsSoldAsGolden()
        {
            var vac = _rig.Own(new GameObject("TestVacuum")).AddComponent<VacuumGun>();
            vac.Capacity = 60;
            vac.Power = 20f;
            var list = new System.Collections.Generic.List<Banana>();
            _rig.Session.RequestTake(1);
            var b = _rig.Pool.Spawn(new Vector3(0f, 50f, 0f), Quaternion.identity);
            b.SetKind(BananaKind.Golden);
            Assert.IsTrue(vac.Absorb(b, _rig.Pool));
            Assert.AreEqual(1L, vac.Kinds.Golden, "the tank remembers the kind");
            vac.Dump(_box, 10f);
            vac.FlushSell();
            Assert.AreEqual(1L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(500.0, _rig.Session.Economy.Money, 1e-9);
            Assert.AreEqual(0L, vac.Kinds.Total);
        }

        [Test]
        public void Vacuum_Suck_FillsTheTankWithRolledKinds()
        {
            var vac = _rig.Own(new GameObject("TestVacuum")).AddComponent<VacuumGun>();
            vac.Capacity = 5000;
            vac.Power = 5000f;
            Assert.AreEqual(5000L, vac.Suck(_rig.Session, null, Vector3.zero, 1f));
            var k = vac.Kinds;
            Assert.AreEqual(5000L, k.Total);
            Assert.That(k.Unripe, Is.InRange(450, 750), "≈12% green: " + k);
        }

        [Test]
        public void MachineSales_CountAsMachineInTheStats()
        {
            var s = _rig.Session;
            s.RequestTake(3);
            s.RequestSell(BananaCounts.Of(BananaKind.Golden, 1), byMachine: true);
            s.RequestSell(BananaCounts.Of(BananaKind.Normal, 2));
            Assert.AreEqual(1, s.Stats.ByMachine);
            Assert.AreEqual(2, s.Stats.ByHand);
            Assert.AreEqual(502.0, s.Economy.Money, 1e-6);
        }

        [Test]
        public void CarrierVisual_ShowsTheRareBananasOnTop()
        {
            var go = _rig.Own(new GameObject("Heap"));
            var heap = go.AddComponent<CarrierBananaVisual>();
            heap.MaxShown = 10;
            heap.SetFill(50, 50);
            heap.SetKinds(new BananaCounts { Normal = 40, Unripe = 9, Golden = 1 });
            Assert.AreEqual(10, heap.Shown);
            Assert.AreEqual(BananaKind.Golden, heap.ShownKind(9), "golden on top of the glass tank");
            int green = 0;
            for (int i = 0; i < 9; i++) if (heap.ShownKind(i) == BananaKind.Unripe) green++;
            Assert.AreEqual(2, green, "9/50 of 10 shown ≈ 2 green");
        }
    }
}
