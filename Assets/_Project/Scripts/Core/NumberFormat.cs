using System;
using System.Globalization;

namespace BillionBananas.Core
{
    /// <summary>
    /// Turkish-style number formatting with fixed rules (thousands '.', decimal ',')
    /// so builds don't depend on the tr-TR culture being available.
    /// </summary>
    public static class NumberFormat
    {
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi" };

        /// <summary>1000000000 → "1.000.000.000".</summary>
        public static string Grouped(long v)
        {
            return v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
        }

        /// <summary>1500 → "1,5K", 2000000 → "2M"; at most 2 decimals, trailing zeros trimmed.</summary>
        public static string Short(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "0";
            string sign = v < 0 ? "-" : "";
            double a = Math.Abs(v);
            int i = 0;
            while (a >= 1000 && i < Suffixes.Length - 1) { a /= 1000; i++; }
            a = Math.Round(a, 2, MidpointRounding.AwayFromZero);
            if (a >= 1000 && i < Suffixes.Length - 1) { a /= 1000; i++; }
            return sign + Decimal(a, "0.##") + Suffixes[i];
        }

        /// <summary>Muz Coin short suffix used everywhere money is shown.</summary>
        public const string CoinSuffix = " MC";

        /// <summary>12.5 → "12,50 MC"; 1500 → "1,5K MC"; whole numbers under 1000 drop the decimals.</summary>
        public static string Money(double v)
        {
            string sign = v < 0 ? "-" : "";
            double a = Math.Abs(v);
            if (a < 1000)
                return sign + Decimal(a, Math.Abs(a - Math.Round(a)) < 1e-9 ? "0" : "0.00") + CoinSuffix;
            return sign + Short(a) + CoinSuffix;
        }

        /// <summary>Bananas per second: 0,5 → "0,5/sn"; 2000 → "2K/sn".</summary>
        public static string Rate(double perSecond) =>
            (perSecond < 1000 ? Decimal(perSecond, "0.#") : Short(perSecond)) + "/sn";

        private static string Decimal(double v, string format) =>
            v.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',');
    }
}
