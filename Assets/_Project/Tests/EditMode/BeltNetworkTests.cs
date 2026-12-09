using System.Collections.Generic;
using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    public class BeltNetworkTests
    {
        private static BeltItem One => new BeltItem(BananaKind.Normal, 1);

        private static BeltNetwork Line(int length, out List<BeltItem> delivered, Dir4 facing = Dir4.North)
        {
            var net = new BeltNetwork();
            for (int i = 0; i < length; i++) net.Add(Offset(facing, i), facing, BeltKind.Straight);
            Cell sink = Offset(facing, length);
            net.IsSink = c => c == sink;
            var got = new List<BeltItem>();
            net.Delivered += (_, it) => got.Add(it);
            delivered = got;
            return net;
        }

        /// <summary>Ticks like a game loop (Tick clamps a single hitch to 0,5 s).</summary>
        private static void Run(BeltNetwork net, float seconds)
        {
            for (float t = 0; t < seconds - 1e-4f; t += 0.05f) net.Tick(0.05f);
        }

        private static Cell Offset(Dir4 d, int n) => new Cell(Dirs.Dx(d) * n, Dirs.Dz(d) * n);

        [Test]
        public void Dirs_RotateAndOffsets()
        {
            Assert.AreEqual(Dir4.East, Dirs.Right(Dir4.North));
            Assert.AreEqual(Dir4.West, Dirs.Left(Dir4.North));
            Assert.AreEqual(Dir4.South, Dirs.Opposite(Dir4.North));
            Assert.AreEqual(Dir4.North, Dirs.Rotate(Dir4.West, 1));
            Assert.AreEqual(new Cell(1, 0), new Cell(0, 0).Step(Dir4.East));
        }

        [Test]
        public void Pieces_OpenToTheRightSide()
        {
            Assert.AreEqual(Dir4.North, new BeltPiece(default, Dir4.North, BeltKind.Straight).OutDir);
            Assert.AreEqual(Dir4.West, new BeltPiece(default, Dir4.North, BeltKind.CurveLeft).OutDir);
            Assert.AreEqual(Dir4.East, new BeltPiece(default, Dir4.North, BeltKind.CurveRight).OutDir);
            Assert.IsFalse(new BeltPiece(default, Dir4.North, BeltKind.EndStop).HasOutput);
            var straight = new BeltPiece(default, Dir4.North, BeltKind.Straight);
            Assert.AreEqual(0f, straight.EntryProgress(Dir4.South));
            Assert.AreEqual(0.5f, straight.EntryProgress(Dir4.East));
            Assert.Less(straight.EntryProgress(Dir4.North), 0, "the front never takes goods");
            Assert.Less(new BeltPiece(default, Dir4.North, BeltKind.CurveLeft).EntryProgress(Dir4.East), 0, "curves take goods only from the back");
        }

        [Test]
        public void CurvePath_StartsAtTheBackAndEndsOnTheTurningSide()
        {
            BeltPiece.LocalPath(BeltKind.CurveLeft, 0, out float x0, out float z0, out float h0);
            BeltPiece.LocalPath(BeltKind.CurveLeft, BeltPiece.CurveLength, out float x1, out float z1, out float h1);
            Assert.AreEqual(0f, x0, 1e-5); Assert.AreEqual(-0.5f, z0, 1e-5); Assert.AreEqual(0f, h0, 1e-3);
            Assert.AreEqual(-0.5f, x1, 1e-5); Assert.AreEqual(0f, z1, 1e-5); Assert.AreEqual(-90f, h1, 1e-3);
            BeltPiece.LocalPath(BeltKind.CurveRight, BeltPiece.CurveLength, out float x2, out _, out float h2);
            Assert.AreEqual(0.5f, x2, 1e-5); Assert.AreEqual(90f, h2, 1e-3);
        }

        [Test]
        public void Item_TravelsDownALine_IntoTheSink_AtBeltSpeed()
        {
            var net = Line(3, out var delivered);
            Assert.IsTrue(net.TryInsert(new Cell(0, 0), Dir4.South, One));
            Run(net, 2.9f);
            Assert.AreEqual(0, delivered.Count, "3 m at 1 m/s takes 3 s");
            Run(net, 0.2f);
            Assert.AreEqual(1, delivered.Count);
            Assert.AreEqual(0, net.BananasOnBelts);
        }

        [Test]
        public void Insert_RespectsSpacing()
        {
            var net = Line(1, out _);
            Assert.IsTrue(net.TryInsert(new Cell(0, 0), Dir4.South, One));
            Assert.IsFalse(net.TryInsert(new Cell(0, 0), Dir4.South, One), "first item still at the entry");
            Run(net, 0.25f);
            Assert.IsTrue(net.TryInsert(new Cell(0, 0), Dir4.South, One));
        }

        [Test]
        public void Throughput_IsSpeedOverSpacing()
        {
            var net = Line(4, out var delivered);
            int inserted = 0;
            for (int i = 0; i < 20 * 20; i++) // 20 s
            {
                if (net.TryInsert(new Cell(0, 0), Dir4.South, One)) inserted++;
                net.Tick(0.05f);
            }
            // 1 m/s / 0.25 m = 4 items/s.
            Assert.AreEqual(80, inserted, 2);
            Assert.AreEqual(inserted, delivered.Count + (int)net.BananasOnBelts);
        }

        [Test]
        public void OpenEnd_HoldsItems_AndBlocksTheLine()
        {
            var net = new BeltNetwork();
            net.Add(new Cell(0, 0), Dir4.North, BeltKind.Straight);
            net.Add(new Cell(0, 1), Dir4.North, BeltKind.Straight);
            int inserted = 0;
            for (int i = 0; i < 400; i++)
            {
                if (net.TryInsert(new Cell(0, 0), Dir4.South, One)) inserted++;
                net.Tick(0.05f);
            }
            Assert.AreEqual(inserted, net.BananasOnBelts, "nothing lost");
            Assert.LessOrEqual(inserted, 9, "2 m of belt / 0.25 m spacing");
            Assert.IsFalse(net.CanInsert(new Cell(0, 0), Dir4.South));
            foreach (var p in net.Pieces)
                for (int i = 1; i < p.Items.Count; i++)
                    Assert.GreaterOrEqual(p.Items[i - 1].Progress - p.Items[i].Progress, net.Spacing - 1e-4f);
        }

        [Test]
        public void Curve_HandsOverToTheSideNeighbour()
        {
            var net = new BeltNetwork();
            net.Add(new Cell(0, 0), Dir4.North, BeltKind.CurveRight); // leaves East
            net.Add(new Cell(1, 0), Dir4.East, BeltKind.Straight);
            var got = new List<BeltItem>();
            net.IsSink = c => c == new Cell(2, 0);
            net.Delivered += (_, it) => got.Add(it);
            net.TryInsert(new Cell(0, 0), Dir4.South, new BeltItem(BananaKind.Golden, 1));
            Run(net, 2f);
            Assert.AreEqual(1, got.Count);
            Assert.AreEqual(BananaKind.Golden, got[0].Kind, "kind rides along");
        }

        [Test]
        public void SideFeed_MergesIntoAStraight()
        {
            var net = new BeltNetwork();
            net.Add(new Cell(0, 0), Dir4.North, BeltKind.Straight);
            net.Add(new Cell(1, 0), Dir4.West, BeltKind.Straight); // feeds (0,0) from its East side
            net.IsSink = c => c == new Cell(0, 1);
            int n = 0;
            net.Delivered += (_, it) => n += it.Count;
            net.TryInsert(new Cell(1, 0), Dir4.East, new BeltItem(BananaKind.Normal, 10));
            Run(net, 3f);
            Assert.AreEqual(10, n);
        }

        [Test]
        public void Remove_HandsBackRidingItems()
        {
            var net = Line(2, out _);
            net.TryInsert(new Cell(0, 0), Dir4.South, new BeltItem(BananaKind.Normal, 5));
            var back = new List<BeltItem>();
            Assert.IsTrue(net.Remove(new Cell(0, 0), back));
            Assert.AreEqual(1, back.Count);
            Assert.AreEqual(5, back[0].Count);
            Assert.AreEqual(1, net.PieceCount);
        }

        [Test]
        public void Loop_DoesNotHangAndKeepsItems()
        {
            var net = new BeltNetwork();
            net.Add(new Cell(0, 0), Dir4.North, BeltKind.CurveRight);
            net.Add(new Cell(1, 0), Dir4.East, BeltKind.CurveRight);
            net.Add(new Cell(1, -1), Dir4.South, BeltKind.CurveRight);
            net.Add(new Cell(0, -1), Dir4.West, BeltKind.CurveRight);
            net.TryInsert(new Cell(0, 0), Dir4.South, One);
            Run(net, 10f);
            Assert.AreEqual(1, net.BananasOnBelts);
        }

        [Test]
        public void BuildPrices_GrowAndRefundTheLastCopy()
        {
            var eco = new EconomyState(money: 10_000);
            var b = new BuildState();
            Assert.AreEqual(5000, b.NextPrice(BuildFamily.Belt));
            Assert.IsTrue(b.TryBuy(BuildFamily.Belt, eco));
            Assert.AreEqual(5100, b.NextPrice(BuildFamily.Belt));
            Assert.IsFalse(b.TryBuy(BuildFamily.Belt, eco), "5.000 left, needs 5.100");
            Assert.AreEqual(5000, b.Refund(BuildFamily.Belt, eco));
            Assert.AreEqual(10_000, eco.Money, 1e-9);
            Assert.AreEqual(BuildFamily.Monkey, BuildState.FamilyOf(Buildable.Monkey));
            Assert.AreEqual(BeltKind.CurveLeft, BuildState.BeltKindOf(Buildable.BeltCurveLeft));
        }

        [Test]
        public void DrawnPosition_GlidesEveryFrame_AcrossPieceEdges()
        {
            var net = Line(3, out _);
            net.Speed = 1f;
            Assert.IsTrue(net.TryInsert(new Cell(0, 0), Dir4.South, new BeltItem(BananaKind.Normal, 1)));
            const float frame = 1f / 60f;
            for (int f = 0; f < 3; f++) net.Tick(frame); // drawing runs one fixed step behind: a new item starts a step late
            float last = Drawn(net);
            int id = -1;
            for (int f = 0; f < 120; f++) // 2 s: crosses two piece edges
            {
                net.Tick(frame);
                float now = Drawn(net, ref id);
                Assert.AreEqual(frame, now - last, 0.004f, "frame " + f + ": the drawn banana moves the same amount every frame");
                last = now;
            }
            Assert.Greater(last, 1.9f);
        }

        /// <summary>Metres along a North line where the single item is drawn (piece z + interpolated progress).</summary>
        private static float Drawn(BeltNetwork net) { int id = -1; return Drawn(net, ref id); }

        private static float Drawn(BeltNetwork net, ref int id)
        {
            foreach (var p in net.Pieces)
                foreach (var it in p.Items)
                {
                    if (id >= 0) Assert.AreEqual(id, it.Id, "the item keeps its id");
                    id = it.Id;
                    return p.Cell.Z + it.Progress - it.Moved * (1f - net.Interpolation);
                }
            Assert.Fail("no item");
            return 0;
        }
    }
}
