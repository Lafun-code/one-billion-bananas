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
        [Tooltip("Multiply-mode upgrade → banana value multiplier (×1 if null).")]
        public UpgradeDefinition PriceUpgrade;

        private EconomyState _economy;
        private UpgradeState _upgrades;

        public EconomyState Economy => _economy ??= new EconomyState();
        public UpgradeState Upgrades => _upgrades ??= new UpgradeState();

        public double CurrentBananaValue =>
            BaseBananaValue * (PriceUpgrade != null ? Upgrades.Value(PriceUpgrade) : 1.0);

        public long RequestTake(long count) => Economy.TakeFromPile(count);

        public void RequestReturn(long count) => Economy.ReturnToPile(count);

        public void RequestSell(long count) => Economy.Sell(count, CurrentBananaValue);

        public bool RequestBuyUpgrade(UpgradeDefinition def) => Upgrades.TryBuy(def, Economy);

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
