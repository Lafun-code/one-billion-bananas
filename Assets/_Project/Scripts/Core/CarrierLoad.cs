using System;

namespace BillionBananas.Core
{
    /// <summary>
    /// Banana count held by a bulk carrier (vacuum tank…). Pure bookkeeping: it never talks to
    /// the economy itself — callers take from the pile via GameSession and Add() what they got.
    /// </summary>
    public sealed class CarrierLoad
    {
        private long _capacity;
        private double _fillCarry;
        private BananaCounts _kinds;

        public CarrierLoad(long capacity) => Capacity = capacity;

        public long Count { get; private set; }

        /// <summary>The same bananas split by kind (Kinds.Total == Count).</summary>
        public BananaCounts Kinds => _kinds;

        /// <summary>Lowering it below Count keeps the bananas; there is just no room left.</summary>
        public long Capacity
        {
            get => _capacity;
            set => _capacity = Math.Max(0, value);
        }

        public long Room => Math.Max(0, _capacity - Count);
        public bool IsFull => Count >= _capacity;

        /// <summary>Accepts up to the free room; returns how many were accepted.</summary>
        public long Add(long n) => Add(n, BananaKind.Normal);

        /// <summary>Accepts up to the free room of one kind; returns how many were accepted.</summary>
        public long Add(long n, BananaKind kind)
        {
            long accepted = Math.Min(Math.Max(0, n), Room);
            Count += accepted;
            _kinds.Add(kind, accepted);
            return accepted;
        }

        /// <summary>
        /// Whole bananas to request this tick for a continuous fill at <paramref name="ratePerSecond"/>,
        /// carrying the fractional rest to the next call. Never more than the free room.
        /// </summary>
        public long FillQuota(double ratePerSecond, double deltaTime)
        {
            if (ratePerSecond <= 0 || deltaTime <= 0 || Room == 0)
            {
                _fillCarry = 0;
                return 0;
            }
            _fillCarry += ratePerSecond * deltaTime;
            long whole = (long)Math.Floor(_fillCarry);
            _fillCarry -= whole;
            return Math.Min(whole, Room);
        }

        /// <summary>Forget the stored fraction (call when filling stops).</summary>
        public void ResetFill() => _fillCarry = 0;

        /// <summary>Takes out up to <paramref name="n"/>; returns how many came out.</summary>
        public long Remove(long n) => Remove(n, out _);

        /// <summary>Takes out up to <paramref name="n"/>, rarest kinds first (they fly out first); returns how many.</summary>
        public long Remove(long n, out BananaCounts taken)
        {
            taken = default;
            long left = Math.Min(Math.Max(0, n), Count);
            long total = left;
            for (int k = BananaKinds.Count - 1; k >= 0 && left > 0; k--)
            {
                var kind = (BananaKind)k;
                long t = Math.Min(left, _kinds[kind]);
                _kinds[kind] -= t;
                taken[kind] = t;
                left -= t;
            }
            Count -= total;
            return total;
        }

        public long TakeAll() => TakeAll(out _);

        public long TakeAll(out BananaCounts taken)
        {
            taken = _kinds;
            long n = Count;
            Count = 0;
            _kinds = default;
            return n;
        }
    }
}
