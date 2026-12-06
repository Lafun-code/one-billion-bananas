using System;

namespace BillionBananas.Core
{
    /// <summary>Automation facilities, tiers 5–8 (Docs/Design/Ekonomi.md).</summary>
    public enum Facility { Conveyor = 0, MonkeyTeams = 1, Cannon = 2, Pipeline = 3 }

    /// <summary>Upgrade ids and the rate formula for the automation branch.</summary>
    public static class Automation
    {
        public const int FacilityCount = 4;

        /// <summary>Per facility: the upgrade that adds bananas/second and the one that multiplies it.</summary>
        public static readonly string[] RateIds = { "conveyor", "monkey_team", "cannon", "pipeline" };
        public static readonly string[] BoostIds = { "conveyor_speed", "monkey_whistle", "cannon_powder", "pipeline_valve" };

        /// <summary>Bananas per second of one facility; <paramref name="value"/> maps an upgrade id to its current Value (0 / 1 when unknown).</summary>
        public static double Rate(Facility f, Func<string, double> value)
        {
            if (value == null) return 0;
            double r = value(RateIds[(int)f]);
            if (r <= 0) return 0;
            double boost = value(BoostIds[(int)f]);
            return r * (boost > 0 ? boost : 1);
        }

        public static double TotalRate(Func<string, double> value)
        {
            double sum = 0;
            for (int i = 0; i < FacilityCount; i++) sum += Rate((Facility)i, value);
            return sum;
        }
    }

    /// <summary>
    /// Deterministic fixed-step accumulator: feed it real time, it emits whole bananas per facility in fixed steps,
    /// carrying fractions forward so 0,5/sn still moves one banana every 2 s. Same inputs → same output on every
    /// machine, which is what a host-authoritative tick needs.
    /// </summary>
    public sealed class AutomationTicker
    {
        public const double Step = 0.1;

        private readonly double[] _fraction = new double[Automation.FacilityCount];
        private double _pending;

        /// <summary>Advance by <paramref name="dt"/> seconds. <paramref name="rates"/>[i] = bananas/s of facility i;
        /// <paramref name="emit"/>(facility, wholeBananas) is called for each fixed step that produced bananas.
        /// Returns the number of fixed steps run.</summary>
        public int Advance(double dt, double[] rates, Action<Facility, long> emit)
        {
            if (dt <= 0 || rates == null) return 0;
            _pending += Math.Min(dt, 1.0); // never catch up more than a second after a hitch
            int steps = 0;
            while (_pending >= Step - 1e-9)
            {
                _pending -= Step;
                steps++;
                for (int i = 0; i < _fraction.Length && i < rates.Length; i++)
                {
                    if (rates[i] <= 0) continue;
                    _fraction[i] += rates[i] * Step;
                    long whole = (long)Math.Floor(_fraction[i]);
                    if (whole <= 0) continue;
                    _fraction[i] -= whole;
                    if (emit != null) emit((Facility)i, whole);
                }
            }
            return steps;
        }
    }
}
