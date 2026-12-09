using System;

namespace BillionBananas.Core
{
    /// <summary>Things the player places in build mode. Pieces of one family share a price ladder.</summary>
    public enum Buildable { BeltStraight = 0, BeltCurveLeft = 1, BeltCurveRight = 2, BeltEndStop = 3, Monkey = 4 }

    public enum BuildFamily { Belt = 0, Monkey = 1 }

    /// <summary>
    /// Prices of placed things (Docs/Plans/2026-12-09-buyu-kitabi-otomasyon.md): every copy of a family costs a bit
    /// more than the last; taking one away refunds exactly what the last copy cost, so moving things is free.
    /// </summary>
    public sealed class BuildState
    {
        public const int FamilyCount = 2;

        public static readonly double[] BasePrice = { 5_000, 20_000 };
        public static readonly double[] Growth = { 1.02, 1.15 };

        private readonly int[] _owned = new int[FamilyCount];

        public event Action Changed;

        public static BuildFamily FamilyOf(Buildable b) => b == Buildable.Monkey ? BuildFamily.Monkey : BuildFamily.Belt;

        public static BeltKind BeltKindOf(Buildable b) => b switch
        {
            Buildable.BeltCurveLeft => BeltKind.CurveLeft,
            Buildable.BeltCurveRight => BeltKind.CurveRight,
            Buildable.BeltEndStop => BeltKind.EndStop,
            _ => BeltKind.Straight,
        };

        public int Owned(BuildFamily f) => _owned[(int)f];

        /// <summary>Price of copy number <paramref name="index"/> (0-based) of a family.</summary>
        public static double PriceOf(BuildFamily f, int index) => Math.Round(BasePrice[(int)f] * Math.Pow(Growth[(int)f], index));

        public double NextPrice(BuildFamily f) => PriceOf(f, _owned[(int)f]);

        public double RefundPrice(BuildFamily f) => _owned[(int)f] > 0 ? PriceOf(f, _owned[(int)f] - 1) : 0;

        public bool TryBuy(BuildFamily f, EconomyState economy)
        {
            if (economy == null || !economy.TrySpend(NextPrice(f))) return false;
            _owned[(int)f]++;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Gives back the price of the last copy. Returns the refund.</summary>
        public double Refund(BuildFamily f, EconomyState economy)
        {
            if (_owned[(int)f] <= 0) return 0;
            double r = RefundPrice(f);
            _owned[(int)f]--;
            economy?.AddMoney(r);
            Changed?.Invoke();
            return r;
        }

        public void Reset()
        {
            Array.Clear(_owned, 0, _owned.Length);
            Changed?.Invoke();
        }
    }
}
