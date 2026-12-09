using System;
using System.Collections.Generic;

namespace BillionBananas.Core
{
    /// <summary>Grid direction. North = +Z, East = +X (Unity world axes).</summary>
    public enum Dir4 { North = 0, East = 1, South = 2, West = 3 }

    public static class Dirs
    {
        public static Dir4 Rotate(Dir4 d, int quarterTurnsClockwise) => (Dir4)((((int)d + quarterTurnsClockwise) % 4 + 4) % 4);
        public static Dir4 Opposite(Dir4 d) => Rotate(d, 2);
        public static Dir4 Left(Dir4 d) => Rotate(d, -1);
        public static Dir4 Right(Dir4 d) => Rotate(d, 1);
        public static int Dx(Dir4 d) => d == Dir4.East ? 1 : d == Dir4.West ? -1 : 0;
        public static int Dz(Dir4 d) => d == Dir4.North ? 1 : d == Dir4.South ? -1 : 0;
        /// <summary>Yaw in degrees (0 = North / +Z, 90 = East / +X).</summary>
        public static float Yaw(Dir4 d) => (int)d * 90f;
    }

    /// <summary>One 1 × 1 m grid cell.</summary>
    public readonly struct Cell : IEquatable<Cell>, IComparable<Cell>
    {
        public readonly int X, Z;
        public Cell(int x, int z) { X = x; Z = z; }
        public Cell Step(Dir4 d) => new Cell(X + Dirs.Dx(d), Z + Dirs.Dz(d));
        public bool Equals(Cell o) => X == o.X && Z == o.Z;
        public override bool Equals(object obj) => obj is Cell c && Equals(c);
        public override int GetHashCode() => (X * 73856093) ^ (Z * 19349663);
        public int CompareTo(Cell o) => X != o.X ? X.CompareTo(o.X) : Z.CompareTo(o.Z);
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public override string ToString() => $"({X},{Z})";
    }

    /// <summary>Belt pieces of the Cartoon 3D Factory pack. Goods enter at the back and leave at the front
    /// (straight), the left side (curve left) or the right side (curve right). End stop holds them.</summary>
    public enum BeltKind { Straight = 0, CurveLeft = 1, CurveRight = 2, EndStop = 3 }

    /// <summary>A banana (or a bundle of <see cref="Count"/> bananas of one kind) riding a belt.</summary>
    public struct BeltItem
    {
        public BananaKind Kind;
        public int Count;
        /// <summary>Metres travelled along the current piece's path.</summary>
        public float Progress;
        /// <summary>Metres moved in the last fixed step (for smooth drawing between steps; may span a piece change).</summary>
        public float Moved;
        /// <summary>Stable per-item number given on insert (drawing variety that does not change while it rides).</summary>
        public int Id;

        public BeltItem(BananaKind kind, int count) { Kind = kind; Count = count; Progress = 0; Moved = 0; Id = 0; }
    }

    public sealed class BeltPiece
    {
        public const float CurveRadius = 0.5f;
        public static readonly float CurveLength = (float)(Math.PI * CurveRadius / 2);

        public readonly Cell Cell;
        /// <summary>Direction goods travel when they enter (from the back).</summary>
        public readonly Dir4 Facing;
        public readonly BeltKind Kind;
        /// <summary>Front item first.</summary>
        public readonly List<BeltItem> Items = new List<BeltItem>();

        internal int Order;

        public BeltPiece(Cell cell, Dir4 facing, BeltKind kind) { Cell = cell; Facing = facing; Kind = kind; }

        public bool HasOutput => Kind != BeltKind.EndStop;

        public Dir4 OutDir =>
            Kind == BeltKind.CurveLeft ? Dirs.Left(Facing) :
            Kind == BeltKind.CurveRight ? Dirs.Right(Facing) : Facing;

        public Cell OutCell => Cell.Step(OutDir);

        public float Length => Kind == BeltKind.CurveLeft || Kind == BeltKind.CurveRight ? CurveLength : 1f;

        /// <summary>Where an item coming in through side <paramref name="side"/> (direction from this piece to the
        /// sender) starts on this piece, or −1 when that side does not take goods.</summary>
        public float EntryProgress(Dir4 side)
        {
            if (side == Dirs.Opposite(Facing)) return 0f;
            bool straightish = Kind == BeltKind.Straight || Kind == BeltKind.EndStop;
            if (straightish && (side == Dirs.Left(Facing) || side == Dirs.Right(Facing))) return Length * 0.5f;
            return -1f;
        }

        public long BananaCount
        {
            get
            {
                long n = 0;
                foreach (var it in Items) n += it.Count;
                return n;
            }
        }

        /// <summary>Position on the piece in cell-local metres (cell centre = 0, +z = facing, +x = right of facing)
        /// and travel heading in degrees relative to the facing.</summary>
        public static void LocalPath(BeltKind kind, float progress, out float x, out float z, out float headingDeg)
        {
            switch (kind)
            {
                case BeltKind.CurveLeft:
                case BeltKind.CurveRight:
                {
                    float t = Math.Max(0f, Math.Min(progress / CurveRadius, (float)Math.PI / 2)); // swept angle
                    float side = kind == BeltKind.CurveLeft ? -1f : 1f;
                    // Pivot on the back corner of the turning side; start at the back edge centre.
                    x = side * 0.5f - side * CurveRadius * (float)Math.Cos(t);
                    z = -0.5f + CurveRadius * (float)Math.Sin(t);
                    headingDeg = side * t * (180f / (float)Math.PI);
                    return;
                }
                default:
                    x = 0f;
                    z = -0.5f + Math.Max(0f, Math.Min(progress, 1f));
                    headingDeg = 0f;
                    return;
            }
        }
    }

    /// <summary>
    /// Every placed belt and the bananas riding them. Pure, deterministic, fixed-step (host-authoritative later):
    /// items keep <see cref="Spacing"/> apart, wait when the way ahead is full, hop to the piece the front opens
    /// into, and are delivered when a piece opens into a sink cell (the pit). Nothing is ever lost: removing a piece
    /// hands its items back to the caller.
    /// </summary>
    public sealed class BeltNetwork
    {
        public const float Step = 0.05f;

        public float Speed = 1f;
        public float Spacing = 0.25f;

        /// <summary>True for cells that swallow goods (the pit).</summary>
        public Func<Cell, bool> IsSink;

        /// <summary>(last piece, delivered item) — the item fell into a sink.</summary>
        public event Action<BeltPiece, BeltItem> Delivered;
        public event Action Changed;

        private readonly Dictionary<Cell, BeltPiece> _pieces = new Dictionary<Cell, BeltPiece>();
        private readonly List<BeltPiece> _order = new List<BeltPiece>();
        private bool _orderDirty;
        private float _pending;
        private int _nextId;

        public int PieceCount => _pieces.Count;
        public IEnumerable<BeltPiece> Pieces => _pieces.Values;

        public bool TryGet(Cell cell, out BeltPiece piece) => _pieces.TryGetValue(cell, out piece);

        public long BananasOnBelts
        {
            get
            {
                long n = 0;
                foreach (var p in _pieces.Values) n += p.BananaCount;
                return n;
            }
        }

        public BeltPiece Add(Cell cell, Dir4 facing, BeltKind kind)
        {
            if (_pieces.ContainsKey(cell)) throw new InvalidOperationException($"Cell {cell} already has a belt.");
            var p = new BeltPiece(cell, facing, kind);
            _pieces.Add(cell, p);
            _orderDirty = true;
            Changed?.Invoke();
            return p;
        }

        /// <summary>Removes the piece; its riding items are copied to <paramref name="returned"/> (may be null).</summary>
        public bool Remove(Cell cell, List<BeltItem> returned)
        {
            if (!_pieces.TryGetValue(cell, out var p)) return false;
            returned?.AddRange(p.Items);
            _pieces.Remove(cell);
            _orderDirty = true;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Puts an item onto the belt in <paramref name="cell"/>, coming in through <paramref name="side"/>
        /// (direction from that belt to the sender). False when there is no belt, the side is closed or it is full.</summary>
        public bool TryInsert(Cell cell, Dir4 side, BeltItem item)
        {
            if (!_pieces.TryGetValue(cell, out var p)) return false;
            float e = p.EntryProgress(side);
            if (e < 0 || !HasRoom(p, e)) return false;
            item.Progress = e;
            item.Moved = 0f;
            item.Id = ++_nextId;
            InsertSorted(p, item);
            return true;
        }

        /// <summary>
        /// How far (0..1) the clock is into the next fixed step. Draw an item at
        /// <c>Progress − Moved × (1 − Interpolation)</c> so it glides every frame instead of hopping at 20 Hz.
        /// </summary>
        public float Interpolation => Math.Max(0f, Math.Min(1f, _pending / Step));

        /// <summary>Whether <see cref="TryInsert"/> would succeed right now.</summary>
        public bool CanInsert(Cell cell, Dir4 side)
        {
            if (!_pieces.TryGetValue(cell, out var p)) return false;
            float e = p.EntryProgress(side);
            return e >= 0 && HasRoom(p, e);
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            _pending += Math.Min(dt, 0.5f);
            while (_pending >= Step - 1e-6f)
            {
                _pending -= Step;
                FixedStep(Step);
            }
        }

        private void FixedStep(float dt)
        {
            if (_orderDirty) RebuildOrder();
            float move = Speed * dt;
            foreach (var p in _order) Advance(p, move);
        }

        private void Advance(BeltPiece p, float move)
        {
            var items = p.Items;
            if (items.Count == 0) return;
            float len = p.Length;

            // Front item: may leave the piece.
            var front = items[0];
            float target = front.Progress + move;
            if (!p.HasOutput)
            {
                float np = Math.Max(front.Progress, Math.Min(target, len - Spacing * 0.5f));
                front.Moved = np - front.Progress;
                front.Progress = np;
                items[0] = front;
            }
            else
            {
                Cell outCell = p.OutCell;
                if (IsSink != null && IsSink(outCell))
                {
                    if (target >= len)
                    {
                        items.RemoveAt(0);
                        front.Progress = len;
                        Delivered?.Invoke(p, front);
                        AdvanceRest(p, 0, move, target); // the rest keep spacing behind the falling item
                        return;
                    }
                    front.Moved = target - front.Progress;
                    front.Progress = target;
                    items[0] = front;
                }
                else if (_pieces.TryGetValue(outCell, out var next) && next.EntryProgress(Dirs.Opposite(p.OutDir)) is float e && e >= 0)
                {
                    float gapAhead = LowestAtOrAfter(next, e) - e; // +inf when free
                    float max = len + gapAhead - Spacing;
                    bool sideClear = e - HighestBelow(next, e) >= Spacing;
                    if (!sideClear) max = Math.Min(max, len);
                    target = Math.Min(target, max);
                    if (target >= len && sideClear)
                    {
                        items.RemoveAt(0);
                        front.Moved = target - front.Progress; // the drawn path runs back across the piece edge
                        front.Progress = e + (target - len);
                        InsertSorted(next, front);
                        AdvanceRest(p, 0, move, target); // target = where the moved item is, in this piece's metres
                        return;
                    }
                    float np = Math.Max(front.Progress, Math.Min(target, len));
                    front.Moved = np - front.Progress;
                    front.Progress = np;
                    items[0] = front;
                }
                else
                {
                    // Open end: goods wait at the edge.
                    float np = Math.Max(front.Progress, Math.Min(target, len));
                    front.Moved = np - front.Progress;
                    front.Progress = np;
                    items[0] = front;
                }
            }
            AdvanceRest(p, 1, move, items[0].Progress);
        }

        /// <summary>Moves items[from..] forward, each at most <see cref="Spacing"/> behind the one ahead
        /// (<paramref name="aheadProgress"/> = progress of the item just in front of items[from]).</summary>
        private void AdvanceRest(BeltPiece p, int from, float move, float aheadProgress)
        {
            var items = p.Items;
            for (int i = from; i < items.Count; i++)
            {
                var it = items[i];
                float ahead = i == from ? aheadProgress : items[i - 1].Progress;
                float limit = ahead == float.MaxValue ? float.MaxValue : ahead - Spacing;
                float old = it.Progress;
                float np = Math.Min(it.Progress + move, limit);
                if (np > it.Progress) it.Progress = np;
                if (i == 0 && p.HasOutput) it.Progress = Math.Min(it.Progress, p.Length);
                it.Moved = Math.Max(0f, it.Progress - old);
                items[i] = it;
            }
        }

        private bool HasRoom(BeltPiece p, float e) =>
            LowestAtOrAfter(p, e) - e >= Spacing && e - HighestBelow(p, e) >= Spacing;

        private static float LowestAtOrAfter(BeltPiece p, float e)
        {
            float best = float.PositiveInfinity;
            foreach (var it in p.Items) if (it.Progress >= e && it.Progress < best) best = it.Progress;
            return best;
        }

        private static float HighestBelow(BeltPiece p, float e)
        {
            float best = float.NegativeInfinity;
            foreach (var it in p.Items) if (it.Progress < e && it.Progress > best) best = it.Progress;
            return best;
        }

        private static void InsertSorted(BeltPiece p, BeltItem item)
        {
            var items = p.Items;
            int i = 0;
            while (i < items.Count && items[i].Progress >= item.Progress) i++;
            items.Insert(i, item);
        }

        /// <summary>Downstream pieces first, so a full queue moves as one; ties by cell for determinism.</summary>
        private void RebuildOrder()
        {
            _orderDirty = false;
            _order.Clear();
            _order.AddRange(_pieces.Values);
            foreach (var p in _order)
            {
                int depth = 0;
                var cur = p;
                // Steps to the end of the chain (capped: loops are allowed).
                while (depth < 4096 && cur.HasOutput && _pieces.TryGetValue(cur.OutCell, out var nx)
                       && nx.EntryProgress(Dirs.Opposite(cur.OutDir)) >= 0)
                {
                    cur = nx;
                    depth++;
                    if (cur == p) break;
                }
                p.Order = depth;
            }
            _order.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : a.Cell.CompareTo(b.Cell));
        }
    }
}
