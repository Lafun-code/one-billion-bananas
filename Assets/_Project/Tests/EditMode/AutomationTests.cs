using System.Collections.Generic;
using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    public class AutomationTests
    {
        [Test]
        public void Rate_BaseTimesBoost_ZeroWhenNotBuilt()
        {
            var v = new Dictionary<string, double> { { "conveyor", 2000 }, { "conveyor_speed", 1.35 }, { "cannon", 0 }, { "cannon_powder", 2 } };
            System.Func<string, double> get = id => v.ContainsKey(id) ? v[id] : 0;
            Assert.AreEqual(2700, Automation.Rate(Facility.Conveyor, get), 1e-6);
            Assert.AreEqual(0, Automation.Rate(Facility.Cannon, get), "a boost without the facility moves nothing");
            Assert.AreEqual(0, Automation.Rate(Facility.Pipeline, get));
            Assert.AreEqual(2700, Automation.TotalRate(get), 1e-6);
        }

        [Test]
        public void Rate_MissingBoostCountsAsOne()
        {
            System.Func<string, double> get = id => id == "pipeline" ? 1000000 : 0;
            Assert.AreEqual(1000000, Automation.Rate(Facility.Pipeline, get), 1e-6);
        }

        [Test]
        public void Ticker_FractionalRate_CarriesOver()
        {
            var t = new AutomationTicker();
            long moved = 0;
            var rates = new double[] { 0.5, 0, 0, 0 };
            for (int i = 0; i < 100; i++) t.Advance(0.1, rates, (f, n) => moved += n); // 10 s
            Assert.AreEqual(5, moved);
        }

        [Test]
        public void Ticker_IsDeterministic_RegardlessOfFrameSplit()
        {
            var rates = new double[] { 2700, 4000, 0, 0 };
            long a = 0, b = 0;
            var t1 = new AutomationTicker();
            for (int i = 0; i < 60; i++) t1.Advance(1.0 / 60.0, rates, (f, n) => a += n);
            var t2 = new AutomationTicker();
            for (int i = 0; i < 10; i++) t2.Advance(0.1, rates, (f, n) => b += n);
            Assert.AreEqual(b, a);
            Assert.AreEqual(6700, a);
        }

        [Test]
        public void Ticker_ClampsLongHitches()
        {
            var t = new AutomationTicker();
            long moved = 0;
            t.Advance(30.0, new double[] { 100, 0, 0, 0 }, (f, n) => moved += n);
            Assert.AreEqual(100, moved, "at most one second of catch-up");
        }
    }
}
