using System;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Single entry point for every game-state change. MonoBehaviours call Request*;
    /// later these become ServerRpcs (Docs/Tech/Online.md). Found by scene reference, not a static.
    /// </summary>
    public sealed class GameSession : MonoBehaviour
    {
        public UpgradeDefinition[] Catalog = new UpgradeDefinition[0];
        public double BaseBananaValue = 1;
        [Tooltip("Efsane: value bonus per finished run (prestige 'Yeni Köle').")]
        public double LegendBonus = 0.25;

        private EconomyState _economy;
        private UpgradeState _upgrades;

        private readonly PileStageTracker _stage = new PileStageTracker();
        private readonly RunStats _stats = new RunStats();
        private bool _completed;

        /// <summary>Finished runs (prestige count). Each adds <see cref="LegendBonus"/> to the banana value.</summary>
        public int Legends { get; private set; }

        public RunStats Stats => _stats;

        /// <summary>The last banana went into the pit (once per run) — the finale starts.</summary>
        public event Action Completed;

        /// <summary>A new run started ("Yeni Köle").</summary>
        public event Action Prestiged;

        public EconomyState Economy
        {
            get
            {
                if (_economy == null)
                {
                    _economy = new EconomyState();
                    _economy.Changed += UpdatePileStage;
                    _economy.Changed += CheckCompleted; // after the stage events: the pile is already shown empty
                    UpdatePileStage();
                }
                return _economy;
            }
        }

        /// <summary>Current visual pile stage (see <see cref="PileStages"/>); derived from the economy.</summary>
        public int PileStage
        {
            get
            {
                _ = Economy;
                return _stage.Stage;
            }
        }

        /// <summary>(previous, current) whenever the visual stage changes, in either direction.</summary>
        public event Action<int, int> PileStageChanged;

        /// <summary>A stage reached for the first time this game — celebrate.</summary>
        public event Action<int> PileStageReached;
        public UpgradeState Upgrades => _upgrades ??= new UpgradeState();

        /// <summary>Muz Coin per banana: base × every Multiply upgrade in the Value branch.</summary>
        public double CurrentBananaValue
        {
            get
            {
                double v = BaseBananaValue * (1.0 + LegendBonus * Legends);
                if (Catalog == null) return v;
                foreach (var def in Catalog)
                    if (def != null && def.Branch == UpgradeBranch.Value && def.Mode == ValueMode.Multiply)
                        v *= Upgrades.Value(def);
                return v;
            }
        }

        public long RequestTake(long count) => Economy.TakeFromPile(count);

        public void RequestReturn(long count) => Economy.ReturnToPile(count);

        /// <summary>Sells <paramref name="count"/> normal bananas (taken from InFlight).</summary>
        public void RequestSell(long count) => RequestSell(BananaCounts.Of(BananaKind.Normal, count));

        /// <summary>Sells one banana of <paramref name="kind"/>.</summary>
        public void RequestSell(BananaKind kind) => RequestSell(BananaCounts.Of(kind, 1));

        /// <summary>Sells a mixed packet: each kind at <see cref="CurrentBananaValue"/> × its multiplier.</summary>
        public void RequestSell(BananaCounts counts)
        {
            double value = CurrentBananaValue;
            for (int k = BananaKinds.Count - 1; k >= 0; k--) // rarest first: a short InFlight never loses them
            {
                var kind = (BananaKind)k;
                long n = counts[kind];
                if (n <= 0) continue;
                long before = Economy.BananasSold;
                double each = value * BananaKinds.ValueMultiplier(kind);
                Economy.Sell(n, each);
                long sold = Economy.BananasSold - before;
                _stats.ByHand += sold;
                _stats.CoinsEarned += sold * each;
                if (kind == BananaKind.Golden) _stats.Golden += sold;
                else if (kind == BananaKind.Emerald) _stats.Emerald += sold;
                if (sold > 0 && BananaKinds.IsRare(kind)) RareSold?.Invoke(kind, sold);
            }
        }

        /// <summary>(kind, count) whenever golden / emerald bananas went into the pit (feedback).</summary>
        public event Action<BananaKind, long> RareSold;

        public bool RequestBuyUpgrade(UpgradeDefinition def) => Upgrades.TryBuy(def, Economy);

        /// <summary>Automation: takes up to <paramref name="count"/> from the pile and drops them straight into the pit.
        /// Count-based (no physics). Returns how many were moved.</summary>
        public long RequestAutoMove(long count)
        {
            long taken = Economy.TakeFromPile(count);
            if (taken <= 0) return 0;
            // Machines move a count, not single bananas: they earn the mean value of a random banana.
            double value = CurrentBananaValue * BananaKinds.ExpectedMultiplier;
            _stats.ByMachine += taken;
            _stats.CoinsEarned += taken * value;
            Economy.Sell(taken, value);
            return taken;
        }

        /// <summary>Bananas per second of one automation facility from the current upgrade levels.</summary>
        public double AutomationRate(Facility facility) => Automation.Rate(facility, UpgradeValueOrZero);

        public double TotalAutomationRate => Automation.TotalRate(UpgradeValueOrZero);

        private double UpgradeValueOrZero(string id)
        {
            var def = FindUpgrade(id);
            return def != null ? Upgrades.Value(def) : 0;
        }

        /// <summary>
        /// Debug: sells bananas straight from the pile (no money) until the next visual stage.
        /// Bound to F6 by <see cref="DebugKeys"/> and the Inspector context menu.
        /// </summary>
        [ContextMenu("Debug_NextPileStage")]
        public void RequestDebugNextPileStage()
        {
            var e = Economy;
            long n = PileStages.BananasToNextStage(e.PileRemaining, e.InFlight, e.BananasSold);
            long taken = e.TakeFromPile(n);
            e.Sell(taken, 0);
        }

        /// <summary>Prestige "Yeni Köle": only after the finale. Full pile, no coins, no upgrades, +1 Efsane.</summary>
        public bool RequestPrestige()
        {
            if (!_completed) return false;
            Legends++;
            _completed = false;
            _stats.Reset();
            Upgrades.Reset();
            Economy.Reset();       // raises PileStageChanged(Empty → full)
            _stage.ForgetHighest(); // every stage is celebrated again
            Prestiged?.Invoke();
            return true;
        }

        private void Update()
        {
            if (!_completed) _stats.Seconds += Time.deltaTime;
        }

        private void UpdatePileStage()
        {
            if (!_stage.Update(PileStages.StageFor(_economy), out int previous, out bool firstTime)) return;
            if (previous < 0) return; // initial value, nothing changed for listeners
            PileStageChanged?.Invoke(previous, _stage.Stage);
            if (firstTime) PileStageReached?.Invoke(_stage.Stage);
        }

        /// <summary>Prototype debug helper (Inspector context menu).</summary>
        /// <summary>Debug (F8): drops the whole pile but the last banana into the pit (no coins).</summary>
        [ContextMenu("Debug_AlmostFinish")]
        public void RequestDebugAlmostFinish()
        {
            var e = Economy;
            long n = e.PileRemaining - 1;
            if (n <= 0) return;
            long taken = e.TakeFromPile(n);
            e.Sell(taken, 0);
        }

        private void CheckCompleted()
        {
            if (_completed || _economy == null || !_economy.IsComplete) return;
            _completed = true;
            Completed?.Invoke();
        }

        [ContextMenu("Debug_AddMoney1000")]
        public void Debug_AddMoney1000() => Economy.AddMoney(1000);

        public UpgradeDefinition FindUpgrade(string id)
        {
            if (Catalog == null) return null;
            foreach (var def in Catalog)
                if (def != null && def.Id == id) return def;
            return null;
        }
    }
}
