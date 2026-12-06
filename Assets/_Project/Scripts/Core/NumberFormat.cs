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

        /// <summary>12.5 → "$12,50"; 1500 → "$1,5K".</summary>
        public static string Money(double v)
        {
            if (Math.Abs(v) < 1000) return (v < 0 ? "-$" : "$") + Decimal(Math.Abs(v), "0.00");
            return (v < 0 ? "-$" : "$") + Short(Math.Abs(v));
        }

        private static string Decimal(double v, string format) =>
            v.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',');
    }
}
