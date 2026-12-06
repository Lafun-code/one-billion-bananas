using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    [TestFixture]
    public class PileStagesTests
    {
        private const long T = EconomyState.TotalBananas;

        [Test]
        public void FullPile_IsStageZero() => Assert.AreEqual(0, PileStages.StageFor(T, 0, 0));

        [TestCase(900_000_001L, 0)]
        [TestCase(900_000_000L, 1)]
        [TestCase(750_000_000L, 2)]
        [TestCase(500_000_000L, 3)]
        [TestCase(250_000_000L, 4)]
        [TestCase(100_000_000L, 5)]
        [TestCase(10_000_001L, 5)]
        [TestCase(10_000_000L, 6)]
        [TestCase(2L, 6)]
        [TestCase(1L, PileStages.LastBanana)]
        [TestCase(0L, PileStages.Empty)]
        public void Stage_ByUnsoldCount(long unsold, int expected) =>
            Assert.AreEqual(expected, PileStages.StageFor(unsold, 0, T - unsold));

        [Test]
        public void InFlight_CountsAsUnsold_SoTakingDoesNotChangeStage()
        {
            // 89% in the pile but 2% in hand → 91% unsold → still the 100% stage.
            Assert.AreEqual(0, PileStages.StageFor(890_000_000, 20_000_000, 90_000_000));
        }

        [Test]
        public void LastBanana_UsesPileCount_EvenWithBananasInFlight()
        {
            Assert.AreEqual(PileStages.LastBanana, PileStages.StageFor(1, 500, T - 501));
            Assert.AreEqual(PileStages.Empty, PileStages.StageFor(0, 500, T - 500));
        }

        [Test]
        public void LinearScale_IsCubeRootOfVolume()
        {
            Assert.AreEqual(1f, PileStages.LinearScale(0), 1e-5f);
            Assert.AreEqual(0.7937f, PileStages.LinearScale(3), 1e-3f);
            Assert.AreEqual(0.2154f, PileStages.LinearScale(6), 1e-3f);
            Assert.AreEqual(0f, PileStages.LinearScale(PileStages.LastBanana));
            for (int i = 1; i < 7; i++)
                Assert.Less(PileStages.LinearScale(i), PileStages.LinearScale(i - 1));
        }

        [Test]
        public void BananasToNextStage_WalksEveryStage()
        {
            var e = new EconomyState();
            for (int expected = 1; expected < PileStages.Count; expected++)
            {
                long n = PileStages.BananasToNextStage(e.PileRemaining, e.InFlight, e.BananasSold);
                Assert.Greater(n, 0, "stage " + expected);
                e.Sell(e.TakeFromPile(n), 0);
                Assert.AreEqual(expected, PileStages.StageFor(e));
            }
            Assert.AreEqual(0, PileStages.BananasToNextStage(e.PileRemaining, e.InFlight, e.BananasSold));
            Assert.AreEqual(EconomyState.TotalBananas, e.BananasSold);
        }

        [Test]
        public void Tracker_FirstTimeOnlyForNewHighest()
        {
            var t = new PileStageTracker();
            Assert.IsTrue(t.Update(0, out int prev, out bool first));
            Assert.AreEqual(-1, prev);
            Assert.IsFalse(first, "initial stage is not a celebration");
            Assert.IsFalse(t.Update(0, out _, out _));
            Assert.IsTrue(t.Update(7, out prev, out first));
            Assert.IsTrue(first);
            Assert.AreEqual(0, prev);
            Assert.IsTrue(t.Update(8, out _, out first));
            Assert.IsTrue(first);
            Assert.IsTrue(t.Update(7, out _, out first)); // a return grows it back
            Assert.IsFalse(first);
            Assert.IsTrue(t.Update(8, out _, out first));
            Assert.IsFalse(first, "re-reaching a stage does not celebrate again");
        }

        [Test]
        public void Labels_AreDefinedForEveryStage()
        {
            for (int i = 0; i < PileStages.Count; i++) Assert.AreNotEqual("?", PileStages.Label(i));
        }
    }

    [TestFixture]
    public class PlaceholderSynthTests
    {
        [Test]
        public void EveryKind_IsNonEmptyAndWithinRange()
        {
            foreach (PlaceholderSynth.Kind kind in System.Enum.GetValues(typeof(PlaceholderSynth.Kind)))
            {
                float[] s = PlaceholderSynth.Make(kind, 22050);
                Assert.Greater(s.Length, 1000, kind.ToString());
                float peak = 0;
                foreach (float v in s)
                {
                    Assert.IsFalse(float.IsNaN(v), kind.ToString());
                    peak = System.Math.Max(peak, System.Math.Abs(v));
                }
                Assert.LessOrEqual(peak, 1f, kind.ToString());
                Assert.Greater(peak, 0.1f, kind.ToString());
            }
        }

        [Test]
        public void Deterministic() =>
            CollectionAssert.AreEqual(PlaceholderSynth.Make(PlaceholderSynth.Kind.Grab, 22050),
                PlaceholderSynth.Make(PlaceholderSynth.Kind.Grab, 22050));

        [Test]
        public void Waves_LoopsWithoutASeam()
        {
            float[] s = PlaceholderSynth.Make(PlaceholderSynth.Kind.Waves, 22050);
            float typicalStep = 0;
            for (int i = 1; i < s.Length; i++) typicalStep = System.Math.Max(typicalStep, System.Math.Abs(s[i] - s[i - 1]));
            Assert.LessOrEqual(System.Math.Abs(s[0] - s[s.Length - 1]), typicalStep * 2f);
        }
    }
}
