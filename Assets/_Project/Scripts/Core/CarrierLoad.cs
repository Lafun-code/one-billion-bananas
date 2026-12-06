using System;

namespace BillionBananas.Core
{
    /// <summary>
    /// Banana count held by a bulk carrier (bucket, wheelbarrow…). Pure bookkeeping: it never talks to
    /// the economy itself — callers take from the pile via GameSession and Add() what they got.
    /// </summary>
    public sealed class CarrierLoad
    {
        private long _capacity;
        private double _fillCarry;

        public CarrierLoad(long capacity) => Capacity = capacity;

        public long Count { get; private set; }

        /// <summary>Lowering it below Count keeps the bananas; there is just no room left.</summary>
        public long Capacity
        {
            get => _capacity;
            set => _capacity = Math.Max(0, value);
        }

        public long Room => Math.Max(0, _capacity - Count);
        public bool IsFull => Count >= _capacity;

        /// <summary>Accepts up to the free room; returns how many were accepted.</summary>
        public long Add(long n)
        {
            long accepted = Math.Min(Math.Max(0, n), Room);
            Count += accepted;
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

        public long TakeAll()
        {
            long n = Count;
            Count = 0;
            return n;
        }
    }
}
