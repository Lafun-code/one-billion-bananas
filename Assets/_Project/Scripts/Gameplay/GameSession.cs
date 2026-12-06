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

        private EconomyState _economy;
        private UpgradeState _upgrades;

        private readonly PileStageTracker _stage = new PileStageTracker();

        public EconomyState Economy
        {
            get
            {
                if (_economy == null)
                {
                    _economy = new EconomyState();
                    _economy.Changed += UpdatePileStage;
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
                double v = BaseBananaValue;
                if (Catalog == null) return v;
                foreach (var def in Catalog)
                    if (def != null && def.Branch == UpgradeBranch.Value && def.Mode == ValueMode.Multiply)
                        v *= Upgrades.Value(def);
                return v;
            }
        }

        public long RequestTake(long count) => Economy.TakeFromPile(count);

        public void RequestReturn(long count) => Economy.ReturnToPile(count);

        public void RequestSell(long count) => Economy.Sell(count, CurrentBananaValue);

        public bool RequestBuyUpgrade(UpgradeDefinition def) => Upgrades.TryBuy(def, Economy);

        /// <summary>Automation: takes up to <paramref name="count"/> from the pile and drops them straight into the pit.
        /// Count-based (no physics). Returns how many were moved.</summary>
        public long RequestAutoMove(long count)
        {
            long taken = Economy.TakeFromPile(count);
            if (taken > 0) Economy.Sell(taken, CurrentBananaValue);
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

        private void UpdatePileStage()
        {
            if (!_stage.Update(PileStages.StageFor(_economy), out int previous, out bool firstTime)) return;
            if (previous < 0) return; // initial value, nothing changed for listeners
            PileStageChanged?.Invoke(previous, _stage.Stage);
            if (firstTime) PileStageReached?.Invoke(_stage.Stage);
        }

        /// <summary>Prototype debug helper (Inspector context menu).</summary>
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
