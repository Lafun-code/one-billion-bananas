using System.Collections;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    /// <summary>
    /// Monkey workers in a scene-less rig: a small pile north of a 1-cell pit, a monkey at the pile's foot facing a
    /// 2-cell belt that runs south into the pit.
    /// </summary>
    public class MonkeyStationTests
    {
        private TestRig _rig;
        private BuildGrid _grid;
        private static readonly Vector3 PitPos = new Vector3(1000.5f, 0f, 4.5f);
        private static readonly Cell MonkeyCell = new Cell(1000, 8);

        [SetUp]
        public void SetUp()
        {
            _rig = TestRig.Create(4);
            var pit = _rig.Own(new GameObject("TestPit"));
            pit.transform.position = PitPos;

            var pileGo = _rig.Own(new GameObject("TestPile"));
            pileGo.transform.position = new Vector3(1000.5f, 0f, 12.5f);
            var pile = pileGo.AddComponent<BananaPileVisual>();
            pile.Radius = 3f;
            pile.Height = 1.5f;
            pile.GridStep = 0.25f;
            pile.Rebuild();

            var template = _rig.Own(new GameObject("MonkeyTemplate"));
            template.transform.position = new Vector3(0f, -100f, 0f);
            var rig = new GameObject("Monkey");
            rig.transform.SetParent(template.transform, false);
            var station = template.AddComponent<MonkeyStation>();
            station.Monkey = rig.transform;

            var go = _rig.Own(new GameObject("TestGrid"));
            _grid = go.AddComponent<BuildGrid>();
            _grid.Session = _rig.Session;
            _grid.Pit = pit.transform;
            _grid.PitInnerCells = 0;
            _grid.BeltPrefabs = new GameObject[4];
            _grid.MonkeyPrefab = station;
            _grid.Pile = pile;
            _rig.Session.Economy.AddMoney(10_000_000);
        }

        [TearDown]
        public void TearDown() => _rig.Destroy();

        private MonkeyStation BuildLine()
        {
            Assert.IsTrue(_grid.TryPlace(Buildable.BeltStraight, new Cell(1000, 7), Dir4.South));
            Assert.IsTrue(_grid.TryPlace(Buildable.BeltStraight, new Cell(1000, 6), Dir4.South));
            Assert.IsTrue(_grid.TryPlace(Buildable.Monkey, MonkeyCell, Dir4.South), _grid.BlockReason(MonkeyCell));
            Assert.IsTrue(_grid.TryGetMonkey(MonkeyCell, out var m));
            return m;
        }

        private void AssertConserved()
        {
            var eco = _rig.Session.Economy;
            Assert.AreEqual(EconomyState.TotalBananas, eco.PileRemaining + eco.BananasSold + eco.InFlight);
            long holding = 0;
            foreach (var s in _grid.Stations) holding += s.Holding;
            Assert.AreEqual(eco.InFlight, _grid.Network.BananasOnBelts + holding, "every taken banana is on a belt or with a monkey");
        }

        [UnityTest]
        public IEnumerator Helper_WalksToThePile_AndItsBananasReachThePit()
        {
            BuildLine();
            var eco = _rig.Session.Economy;
            float end = Time.time + 25f;
            while (eco.BananasSold < 3 && Time.time < end)
            {
                AssertConserved();
                yield return null;
            }
            Assert.GreaterOrEqual(eco.BananasSold, 3);
            Assert.Greater(_rig.Session.Stats.ByMachine, 0);
            AssertConserved();
        }

        [UnityTest]
        public IEnumerator Ultra_FillsItsBuffer_WhenThereIsNoBelt_AndStops()
        {
            Assert.IsTrue(_grid.TryPlace(Buildable.Monkey, MonkeyCell, Dir4.South));
            Assert.IsTrue(_grid.TryUpgradeMonkey(MonkeyCell));
            Assert.IsTrue(_grid.TryUpgradeMonkey(MonkeyCell));
            _grid.TryGetMonkey(MonkeyCell, out var m);
            Assert.AreEqual(MonkeyTier.Ultra, m.Tier);
            float end = Time.time + 4f;
            while (Time.time < end) yield return null;
            Assert.Greater(m.Holding, 0, "it casts");
            Assert.LessOrEqual(m.Holding, MonkeyTiers.BufferCapacity, "and stops when the heap is full");
            AssertConserved();
        }

        [Test]
        public void Upgrade_Pays_AndRemove_RefundsEverything()
        {
            var eco = _rig.Session.Economy;
            double before = eco.Money;
            BuildLine();
            double beforeUpgrades = eco.Money;
            Assert.IsTrue(_grid.TryUpgradeMonkey(MonkeyCell));
            Assert.IsTrue(_grid.TryUpgradeMonkey(MonkeyCell));
            Assert.IsFalse(_grid.TryUpgradeMonkey(MonkeyCell), "ultra is the top");
            Assert.AreEqual(MonkeyTiers.UpgradesSpent(MonkeyTier.Ultra), beforeUpgrades - eco.Money, 1e-6);
            Assert.IsTrue(_grid.TryRemove(MonkeyCell));
            Assert.IsTrue(_grid.TryRemove(new Cell(1000, 6)));
            Assert.IsTrue(_grid.TryRemove(new Cell(1000, 7)));
            Assert.AreEqual(before, eco.Money, 1e-6, "moving monkeys is free");
            Assert.AreEqual(0, _grid.Stations.Count);
        }

        [Test]
        public void Upgrade_FailsWithoutMoney()
        {
            BuildLine();
            var eco = _rig.Session.Economy;
            eco.TrySpend(eco.Money);
            Assert.IsFalse(_grid.TryUpgradeMonkey(MonkeyCell));
            _grid.TryGetMonkey(MonkeyCell, out var m);
            Assert.AreEqual(MonkeyTier.Helper, m.Tier);
        }
    }
}
