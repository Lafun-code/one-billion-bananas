using System.Collections;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    /// <summary>Belt grid in a scene-less rig, far from anything: build → feed → pit sale, refunds, conservation.</summary>
    public class BuildGridTests
    {
        private TestRig _rig;
        private BuildGrid _grid;

        // Pit centred on cell (1000, 4): a 3-cell line (1000, 0..2) facing North runs into it.
        private static readonly Vector3 PitPos = new Vector3(1000.5f, 0f, 4.5f);

        [SetUp]
        public void SetUp()
        {
            _rig = TestRig.Create(4);
            var pit = _rig.Own(new GameObject("TestPit"));
            pit.transform.position = PitPos;
            var go = _rig.Own(new GameObject("TestGrid"));
            _grid = go.AddComponent<BuildGrid>();
            _grid.Session = _rig.Session;
            _grid.Pit = pit.transform;
            _grid.PitInnerCells = 0; // a 1-cell pit at (1000, 4); its ports are the 4 cells around it
            _grid.BeltPrefabs = new GameObject[4];
            _rig.Session.Economy.AddMoney(1_000_000);
        }

        [TearDown]
        public void TearDown() => _rig.Destroy();

        private void BuildLine()
        {
            for (int z = 0; z < 3; z++)
                Assert.IsTrue(_grid.TryPlace(Buildable.BeltStraight, new Cell(1000, z), Dir4.North), "place " + z);
        }

        [UnityTest]
        public IEnumerator FedBananas_RideToThePit_AndSellAtTheirKindValue()
        {
            BuildLine();
            var eco = _rig.Session.Economy;
            double moneyBefore = eco.Money;
            Assert.IsTrue(_grid.TryFeed(new Cell(1000, 0), Dir4.South, BananaKind.Golden, 1));
            Assert.AreEqual(1, eco.InFlight);
            float end = Time.time + 10f; // 3 m at the 0,5 m/s base speed
            while (eco.BananasSold < 1 && Time.time < end) yield return null;
            Assert.AreEqual(1, eco.BananasSold);
            Assert.AreEqual(0, eco.InFlight);
            Assert.AreEqual(500.0, eco.Money - moneyBefore, 1e-6, "golden = ×500");
        }

        [UnityTest]
        public IEnumerator Bananas_AreConserved_WhileRiding()
        {
            BuildLine();
            var eco = _rig.Session.Economy;
            for (int i = 0; i < 60; i++)
            {
                _grid.TryFeed(new Cell(1000, 0), Dir4.South, BananaKind.Normal, 1);
                Assert.AreEqual(EconomyState.TotalBananas, eco.PileRemaining + eco.BananasSold + eco.InFlight);
                Assert.AreEqual(eco.InFlight, _grid.Network.BananasOnBelts);
                yield return null;
            }
        }

        [Test]
        public void Place_PaysAndRemove_RefundsAndReturnsRidingBananas()
        {
            var eco = _rig.Session.Economy;
            double before = eco.Money;
            BuildLine();
            Assert.Less(eco.Money, before);
            Assert.IsTrue(_grid.TryFeed(new Cell(1000, 1), Dir4.South, BananaKind.Normal, 7));
            Assert.AreEqual(7, eco.InFlight);
            for (int z = 0; z < 3; z++) Assert.IsTrue(_grid.TryRemove(new Cell(1000, z)));
            Assert.AreEqual(before, eco.Money, 1e-6, "moving belts is free");
            Assert.AreEqual(0, eco.InFlight);
            Assert.AreEqual(EconomyState.TotalBananas, eco.PileRemaining);
        }

        [Test]
        public void Grid_FollowsARotatedPit_AndPiecesLineUpWithIt()
        {
            _grid.Pit.rotation = Quaternion.Euler(0f, 345f, 0f);
            _grid.PitInnerCells = 2; // the real 5 × 5 pit
            _grid.AlignWithPit();
            Vector3 c00 = _grid.CellCenter(new Cell(0, 0));
            Assert.Less(Vector3.Distance(new Vector3(PitPos.x, 0f, PitPos.z), c00), 1e-3f, "pit centre = centre of cell (0, 0)");
            Assert.IsTrue(_grid.IsPort(new Cell(3, 0)));
            Assert.IsFalse(_grid.IsPort(new Cell(4, 0)));
            Assert.AreEqual(new Cell(0, -5), _grid.CellOf(_grid.CellCenter(new Cell(0, -5)) + _grid.GridRotation * new Vector3(0.4f, 0f, -0.4f)));
            Assert.AreEqual(345f, _grid.Rotation(Dir4.North).eulerAngles.y, 1e-3f, "a North piece runs parallel to the pit's edge");

            for (int z = -6; z <= -4; z++) Assert.IsTrue(_grid.TryPlace(Buildable.BeltStraight, new Cell(0, z), Dir4.North));
            Assert.IsTrue(_grid.TryFeed(new Cell(0, -6), Dir4.South, BananaKind.Normal, 1));
            for (int i = 0; i < 100; i++) _grid.Network.Tick(0.05f);
            Assert.AreEqual(1, _rig.Session.Economy.BananasSold, "the line runs straight into the pit");
        }

        [Test]
        public void Pit_HasTwentyPorts_CornersAreNotPorts_AndAConnectedPortGetsAConnectorBelt()
        {
            _grid.PitInnerCells = 2;
            var pit = _grid.PitCell;
            Assert.AreEqual(20, _grid.Ports.Count);
            Assert.IsTrue(_grid.IsPort(new Cell(pit.X + 2, pit.Z - 3)));
            Assert.IsFalse(_grid.IsPort(new Cell(pit.X - 3, pit.Z - 3)), "corner");
            Assert.IsFalse(_grid.IsPort(new Cell(pit.X, pit.Z)), "inside");
            Assert.IsNotNull(_grid.BlockReason(new Cell(pit.X - 3, pit.Z - 3)), "rim corner is pit area");

            // A belt into the corner waits; a belt into a port connects and gets a chute.
            var corner = new Cell(pit.X - 3, pit.Z - 4);
            Assert.IsTrue(_grid.TryPlace(Buildable.BeltStraight, corner, Dir4.North));
            var port = new Cell(pit.X + 1, pit.Z - 3);
            var feeder = new Cell(pit.X + 1, pit.Z - 4);
            Assert.IsFalse(_grid.IsPortConnected(port));
            Assert.IsTrue(_grid.TryPlace(Buildable.BeltStraight, feeder, Dir4.North));
            Assert.IsTrue(_grid.IsPortConnected(port));
            Assert.IsTrue(_grid.HasConnector(port));

            Assert.IsTrue(_grid.TryFeed(corner, Dir4.South, BananaKind.Normal, 1));
            Assert.IsTrue(_grid.TryFeed(feeder, Dir4.South, BananaKind.Normal, 1));
            for (int i = 0; i < 100; i++) _grid.Network.Tick(0.05f);
            Assert.AreEqual(1, _rig.Session.Economy.BananasSold, "only the port belt sells");
            Assert.AreEqual(1, _grid.Network.BananasOnBelts, "the corner belt holds its banana");

            Assert.IsTrue(_grid.TryRemove(feeder));
            Assert.IsFalse(_grid.HasConnector(port), "the connector goes with the belt");
        }

        [Test]
        public void OnlyAStraightBelt_HeadOn_ClimbsIntoThePit_AndItsBananasRiseUpTheRamp()
        {
            var port = new Cell(1000, 3);  // south port of the 1-cell pit at (1000, 4)
            var feeder = new Cell(1000, 2);

            // A curve whose exit points into the port: misfed, the banana waits at its end.
            Assert.IsTrue(_grid.TryPlace(Buildable.BeltCurveLeft, feeder, Dir4.East)); // East, turning left = North
            Assert.AreEqual(port, _grid.Network.TryGet(feeder, out var curve) ? curve.OutCell : default);
            Assert.IsTrue(_grid.IsPortMisfed(port));
            Assert.IsFalse(_grid.IsPortConnected(port));
            Assert.IsFalse(_grid.HasConnector(port));
            Assert.IsTrue(_grid.TryFeed(feeder, Dir4.West, BananaKind.Normal, 1));
            for (int i = 0; i < 100; i++) _grid.Network.Tick(0.05f);
            Assert.AreEqual(0, _rig.Session.Economy.BananasSold, "a curve cannot climb the rim");
            Assert.IsTrue(_grid.TryRemove(feeder));

            // A straight belt head-on: it becomes the first half of the ramp.
            Assert.IsTrue(_grid.TryPlace(Buildable.BeltStraight, feeder, Dir4.North));
            Assert.IsTrue(_grid.IsPortConnected(port));
            Assert.IsTrue(_grid.Network.TryGet(feeder, out var piece));
            Assert.IsTrue(_grid.IsRampFeeder(piece));
            Vector3 low = _grid.ItemPosition(piece, 0.1f, out _);
            Vector3 high = _grid.ItemPosition(piece, 0.9f, out Quaternion heading);
            Assert.AreEqual(_grid.RampSlope * 0.8f, high.y - low.y, 1e-3f, "bananas climb at the ramp's slope");
            Assert.Greater((heading * Vector3.forward).y, 0f, "and point up it");
        }

        [Test]
        public void CannotBuild_InThePit_OrTwice_OrWithoutMoney()
        {
            Assert.IsNotNull(_grid.BlockReason(new Cell(1000, 4)), "pit");
            Assert.IsTrue(_grid.TryPlace(Buildable.BeltStraight, new Cell(1000, 0), Dir4.North));
            Assert.IsFalse(_grid.TryPlace(Buildable.BeltStraight, new Cell(1000, 0), Dir4.East), "occupied");
            _rig.Session.Economy.TrySpend(_rig.Session.Economy.Money);
            Assert.IsFalse(_grid.TryPlace(Buildable.BeltStraight, new Cell(1000, -1), Dir4.North), "no money");
            Assert.AreEqual(1, _grid.PlacedCount);
        }
    }
}
