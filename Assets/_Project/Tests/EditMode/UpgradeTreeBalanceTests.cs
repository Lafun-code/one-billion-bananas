using System;
using System.Collections.Generic;
using BillionBananas.Core;
using NUnit.Framework;
using UnityEditor;

namespace BillionBananas.Tests
{
    /// <summary>
    /// Structure of the real upgrade tree (Data/Upgrades) and a greedy economy simulation that
    /// guards the balance table in Docs/Design/Ekonomi.md.
    /// </summary>
    public class UpgradeTreeBalanceTests
    {
        private Dictionary<string, UpgradeDefinition> _defs;

        [SetUp]
        public void Load()
        {
            _defs = new Dictionary<string, UpgradeDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { "Assets/_Project/Data/Upgrades" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                _defs[def.Id] = def;
            }
        }

        [Test]
        public void Tree_IdsUnique_CellsUnique_PrereqsResolve()
        {
            Assert.GreaterOrEqual(_defs.Count, 18);
            var cells = new HashSet<string>();
            foreach (var d in _defs.Values)
            {
                Assert.IsTrue(cells.Add(d.Branch + "/" + d.Tier), "two upgrades share a tree cell: " + d.Id);
                if (d.Requires == null) continue;
                Assert.IsTrue(_defs.ContainsKey(d.Requires.Id), d.Id + " requires a missing upgrade");
                Assert.LessOrEqual(d.RequiresLevel, d.Requires.MaxLevel, d.Id + " requires an unreachable level");
                // No cycles: walking up the chain must end.
                var seen = new HashSet<UpgradeDefinition>();
                for (var p = d; p != null; p = p.Requires) Assert.IsTrue(seen.Add(p), "cycle at " + d.Id);
            }
        }

        [Test]
        public void Simulation_ReachesEveryTierInOrder_AndFinishesInTargetTime()
        {
            var sim = new Sim(_defs);
            var firstBought = sim.Run();
            string[] order = { "vacuum", "conveyor", "monkey_team", "cannon", "pipeline" };
            double prev = -1;
            foreach (string id in order)
            {
                Assert.IsTrue(firstBought.ContainsKey(id), id + " never bought");
                Assert.Greater(firstBought[id], prev, id + " bought out of order");
                prev = firstBought[id];
            }
            double hours = sim.Time / 3600.0;
            // An optimal greedy bot; real players are slower (walking, aiming), so 3–6 h here ≈ 5–8 h of play.
            Assert.That(hours, Is.InRange(3.0, 6.0), "finish time " + hours.ToString("0.0") + " h");
            Assert.Less(firstBought["vacuum"] / 60.0, 12.0, "vacuum within the first ~10 minutes");
            Assert.That(firstBought["conveyor"] / 60.0, Is.InRange(40.0, 110.0), "conveyor around the 1 h mark");
        }

        /// <summary>Greedy bot: buys the cheapest available upgrade, moves bananas at a modelled rate.</summary>
        private sealed class Sim
        {
            private readonly Dictionary<string, UpgradeDefinition> _defs;
            private readonly Dictionary<string, int> _lv = new Dictionary<string, int>();
            public double Time;

            public Sim(Dictionary<string, UpgradeDefinition> defs)
            {
                _defs = defs;
                foreach (var k in defs.Keys) _lv[k] = 0;
            }

            private double V(string id) => _defs.ContainsKey(id) ? _defs[id].ValueAt(_lv[id]) : 0;
            private int L(string id) => _lv.ContainsKey(id) ? _lv[id] : 0;

            private double Rate()
            {
                // Hands: 0,3/s per carried banana. Vacuum: one cycle = suck a tank (power), dump it (2 × power),
                // plus walking/aiming between pile and pit (shorter with a longer hose).
                double body = Math.Sqrt(V("run_speed") / 5.0) * Math.Min(1.5, Math.Sqrt(V("throw_power")));
                double manual = 0.3 * V("carry") * body;
                if (L("vacuum") > 0)
                {
                    double cap = V("vacuum_capacity"), power = V("vacuum_power");
                    double walk = 6.0 * 5.0 / Math.Max(1.0, V("vacuum_range"));
                    manual = Math.Max(manual, cap / (cap / power + cap / (2 * power) + walk / Math.Sqrt(V("run_speed") / 5.0)));
                }
                return manual
                       + V("conveyor") * V("conveyor_speed")
                       + V("monkey_team") * V("monkey_whistle")
                       + V("cannon") * V("cannon_powder")
                       + V("pipeline") * V("pipeline_valve");
            }

            private double Value()
            {
                double v = 1;
                foreach (var d in _defs.Values)
                    if (d.Branch == UpgradeBranch.Value && d.Mode == ValueMode.Multiply) v *= d.ValueAt(_lv[d.Id]);
                return v;
            }

            public Dictionary<string, double> Run()
            {
                var first = new Dictionary<string, double>();
                double sold = 0, money = 0;
                while (sold < EconomyState.TotalBananas && Time < 20 * 3600)
                {
                    while (true)
                    {
                        UpgradeDefinition best = null;
                        double bestCost = double.MaxValue;
                        foreach (var d in _defs.Values)
                        {
                            int l = _lv[d.Id];
                            if (l >= d.MaxLevel) continue;
                            if (d.Requires != null && _lv[d.Requires.Id] < d.RequiresLevel) continue;
                            double c = d.CostForLevel(l);
                            if (c < bestCost) { bestCost = c; best = d; }
                        }
                        if (best == null || bestCost > money) break;
                        money -= bestCost;
                        if (_lv[best.Id]++ == 0) first[best.Id] = Time;
                    }
                    double step = Time < 3600 ? 1 : 10;
                    double moved = Rate() * step;
                    sold += moved;
                    money += moved * Value();
                    Time += step;
                }
                return first;
            }
        }
    }
}
