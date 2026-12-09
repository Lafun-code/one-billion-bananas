using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    public class StoryTests
    {
        [Test]
        public void EveryStageAfterTheFirst_HasLines()
        {
            for (int stage = 1; stage <= PileStages.LastBanana; stage++)
            {
                var lines = StoryScript.ForStage(stage);
                Assert.IsNotEmpty(lines, "stage " + stage);
                foreach (var l in lines)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(l.Text));
                    Assert.Greater(l.Duration, 1f);
                }
            }
            Assert.IsEmpty(StoryScript.ForStage(0));
            Assert.IsEmpty(StoryScript.ForStage(PileStages.Empty), "the empty pile is the finale's job");
        }

        [Test]
        public void EveryNewTier_HasAPetraLine()
        {
            foreach (var id in new[] { "vacuum", "vacuum_power", "conveyor", "monkey_team", "cannon", "pipeline" })
            {
                Assert.IsTrue(StoryScript.TryForUpgrade(id, out StoryLine line), id);
                Assert.AreEqual(StoryScript.Petra, line.Speaker);
            }
            Assert.IsFalse(StoryScript.TryForUpgrade("run_speed", out _));
            Assert.IsFalse(StoryScript.TryForUpgrade(null, out _));
        }

        [Test]
        public void Intro_MentionsLegendsAfterPrestige()
        {
            Assert.AreEqual(StoryScript.Petra, StoryScript.Intro(0)[0].Speaker);
            bool mentions = false;
            foreach (var l in StoryScript.Intro(3)) mentions |= l.Text.Contains("3 köle");
            Assert.IsTrue(mentions);
        }

        [Test]
        public void Finale_HasTheBrokenPromise()
        {
            Assert.AreEqual("1.000.000.000 muz. 1 köle.", StoryScript.FinaleCard);
            Assert.AreEqual(StoryScript.You, StoryScript.FinaleOpening[2].Speaker);
        }

        [Test]
        public void RunStats_Duration()
        {
            Assert.AreEqual("4 dk 05 sn", RunStats.Duration(245));
            Assert.AreEqual("3 sa 12 dk", RunStats.Duration(3 * 3600 + 12 * 60 + 40));
            Assert.AreEqual("0 dk 00 sn", RunStats.Duration(-5));
        }

        [Test]
        public void EconomyReset_FullPileNoMoney()
        {
            var e = new EconomyState(10, 5, 99);
            int changed = 0;
            e.Changed += () => changed++;
            e.Reset();
            Assert.AreEqual(EconomyState.TotalBananas, e.PileRemaining);
            Assert.AreEqual(0L, e.BananasSold);
            Assert.AreEqual(0.0, e.Money);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void StageTracker_ForgetHighest_CelebratesAgain()
        {
            var t = new PileStageTracker();
            t.Update(0, out _, out _);
            t.Update(3, out _, out bool first);
            Assert.IsTrue(first);
            t.Update(0, out _, out _);
            t.ForgetHighest();
            t.Update(1, out _, out first);
            Assert.IsTrue(first, "after a new run stage 1 is new again");
        }
    }
}
