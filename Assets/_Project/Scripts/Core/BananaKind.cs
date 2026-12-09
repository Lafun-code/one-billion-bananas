using System;

namespace BillionBananas.Core
{
    /// <summary>Banana kinds (Docs/Design/Oynanis.md "Muz çeşitleri"). The order is used as an index.</summary>
    public enum BananaKind
    {
        Normal = 0,
        Unripe = 1,
        Golden = 2,
        Emerald = 3,
    }

    /// <summary>
    /// Rarity and value table of the banana kinds. The pile stays one number in <see cref="EconomyState"/>; a kind is
    /// only a value multiplier decided when a banana leaves the pile (the visual pile rolls it per banana from its seed,
    /// so the banana you see is the banana you get).
    /// </summary>
    public static class BananaKinds
    {
        public const int Count = 4;

        /// <summary>Average share of green bananas (in patches in the pile: 0–2× this locally).</summary>
        public const double UnripeChance = 0.12;
        public const double GoldenChance = 1.0 / 5_000;
        public const double EmeraldChance = 1.0 / 100_000;

        public static double ValueMultiplier(BananaKind kind)
        {
            switch (kind)
            {
                case BananaKind.Unripe: return 0.5;
                case BananaKind.Golden: return 500;
                case BananaKind.Emerald: return 10_000;
                default: return 1;
            }
        }

        public static double Chance(BananaKind kind)
        {
            switch (kind)
            {
                case BananaKind.Unripe: return UnripeChance;
                case BananaKind.Golden: return GoldenChance;
                case BananaKind.Emerald: return EmeraldChance;
                default: return 1 - UnripeChance - GoldenChance - EmeraldChance;
            }
        }

        /// <summary>Mean value multiplier of a random banana (≈1.14) — used where bananas are only a count (automation).</summary>
        public static double ExpectedMultiplier
        {
            get
            {
                double sum = 0;
                for (int k = 0; k < Count; k++) sum += Chance((BananaKind)k) * ValueMultiplier((BananaKind)k);
                return sum;
            }
        }

        public static bool IsRare(BananaKind kind) => kind == BananaKind.Golden || kind == BananaKind.Emerald;

        /// <summary>
        /// Kind for a uniform roll <paramref name="u"/> in [0,1). <paramref name="unripeScale"/> scales the green share
        /// locally (pile patches; mean 1). Rare kinds ignore the scale.
        /// </summary>
        public static BananaKind Roll(double u, double unripeScale = 1)
        {
            if (u < EmeraldChance) return BananaKind.Emerald;
            u -= EmeraldChance;
            if (u < GoldenChance) return BananaKind.Golden;
            u -= GoldenChance;
            if (u < UnripeChance * Math.Max(0, unripeScale)) return BananaKind.Unripe;
            return BananaKind.Normal;
        }

        /// <summary>Turkish display name.</summary>
        public static string Name(BananaKind kind)
        {
            switch (kind)
            {
                case BananaKind.Unripe: return "Ham muz";
                case BananaKind.Golden: return "Altın muz";
                case BananaKind.Emerald: return "Zümrüt muz";
                default: return "Muz";
            }
        }
    }

    /// <summary>Banana count per kind (vacuum tank, a sold packet).</summary>
    [Serializable]
    public struct BananaCounts
    {
        public long Normal, Unripe, Golden, Emerald;

        public long this[BananaKind kind]
        {
            get
            {
                switch (kind)
                {
                    case BananaKind.Unripe: return Unripe;
                    case BananaKind.Golden: return Golden;
                    case BananaKind.Emerald: return Emerald;
                    default: return Normal;
                }
            }
            set
            {
                switch (kind)
                {
                    case BananaKind.Unripe: Unripe = value; break;
                    case BananaKind.Golden: Golden = value; break;
                    case BananaKind.Emerald: Emerald = value; break;
                    default: Normal = value; break;
                }
            }
        }

        public long Total => Normal + Unripe + Golden + Emerald;

        public static BananaCounts Of(BananaKind kind, long n)
        {
            var c = new BananaCounts();
            c[kind] = n;
            return c;
        }

        public void Add(BananaKind kind, long n) => this[kind] += n;

        public void Add(BananaCounts other)
        {
            Normal += other.Normal;
            Unripe += other.Unripe;
            Golden += other.Golden;
            Emerald += other.Emerald;
        }

        /// <summary>Sum of the value multipliers (coins at a base value of 1).</summary>
        public double ValueUnits
        {
            get
            {
                double v = 0;
                for (int k = 0; k < BananaKinds.Count; k++) v += this[(BananaKind)k] * BananaKinds.ValueMultiplier((BananaKind)k);
                return v;
            }
        }

        public override string ToString() => $"N{Normal} U{Unripe} G{Golden} E{Emerald}";
    }
}
