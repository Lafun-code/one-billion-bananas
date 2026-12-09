using System;

namespace BillionBananas.Core
{
    /// <summary>
    /// Visual pile stages (Optimizasyon L1, Oynanış "Görsel aşamalar"): 100%, 90%, 75%, 50%, 25%, 10%, 1%,
    /// last banana, empty. Percent stages use the UNSOLD count (pile + in flight), which never grows back,
    /// so a banana dropped in the sea cannot make the pile flicker between stages. The last-banana and
    /// empty stages look at what is physically left in the pile.
    /// </summary>
    public static class PileStages
    {
        public const int LastBanana = 7;
        public const int Empty = 8;
        public const int Count = 9;

        private static readonly int[] Percents = { 100, 90, 75, 50, 25, 10, 1 };
        private static readonly string[] Labels = { "%100", "%90", "%75", "%50", "%25", "%10", "%1", "Son muz", "Bitti" };

        /// <summary>Stage for the given counts; total = pile + inFlight + sold.</summary>
        public static int StageFor(long pileRemaining, long inFlight, long sold)
        {
            if (pileRemaining <= 0) return Empty;
            if (pileRemaining == 1) return LastBanana;
            long unsold = pileRemaining + Math.Max(0, inFlight);
            long total = unsold + Math.Max(0, sold);
            int stage = 0;
            for (int i = 1; i < Percents.Length; i++)
                if (unsold * 100 <= total * Percents[i]) stage = i; // integer math: exact at 1e9
            return stage;
        }

        public static int StageFor(EconomyState e) => StageFor(e.PileRemaining, e.InFlight, e.BananasSold);

        /// <summary>Nominal remaining percentage of a percent stage (0 for last banana / empty).</summary>
        public static int Percent(int stage) => stage >= 0 && stage < Percents.Length ? Percents[stage] : 0;

        /// <summary>
        /// Linear size factor of the heap: the cube root of the remaining volume, so a 50% pile is
        /// 0.79× as wide and tall. 0 for last banana / empty (drawn specially).
        /// </summary>
        public static float LinearScale(int stage) =>
            stage >= 0 && stage < Percents.Length ? (float)Math.Pow(Percents[stage] / 100.0, 1.0 / 3.0) : 0f;

        public static string Label(int stage) => stage >= 0 && stage < Labels.Length ? Labels[stage] : "?";

        /// <summary>Bananas to sell straight from the pile to reach the next stage (debug); 0 if already empty.</summary>
        public static long BananasToNextStage(long pileRemaining, long inFlight, long sold)
        {
            int stage = StageFor(pileRemaining, inFlight, sold);
            if (stage >= Empty) return 0;
            if (stage + 1 == Empty) return pileRemaining;
            if (stage + 1 == LastBanana) return pileRemaining - 1;
            long unsold = pileRemaining + inFlight;
            long total = unsold + sold;
            long target = total * Percents[stage + 1] / 100; // largest unsold that is inside the next stage
            long n = Math.Min(pileRemaining - 1, unsold - target);
            return Math.Max(0, n);
        }
    }

    /// <summary>Remembers the current and the highest stage so a celebration fires only the first time.</summary>
    public sealed class PileStageTracker
    {
        public int Stage { get; private set; } = -1;
        public int Highest { get; private set; } = -1;

        /// <summary>New run: stages already seen are celebrated again from the current one on.</summary>
        public void ForgetHighest() => Highest = Stage;

        /// <summary>Returns true if the stage changed; <paramref name="firstTime"/> is true for a new highest stage.</summary>
        public bool Update(int stage, out int previous, out bool firstTime)
        {
            previous = Stage;
            firstTime = false;
            if (stage == Stage) return false;
            bool initial = Stage < 0;
            Stage = stage;
            if (stage > Highest)
            {
                firstTime = !initial;
                Highest = stage;
            }
            return true;
        }
    }
}
