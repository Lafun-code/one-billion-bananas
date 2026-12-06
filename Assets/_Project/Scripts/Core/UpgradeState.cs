using System;
using System.Collections.Generic;

namespace BillionBananas.Core
{
    /// <summary>Upgrade levels keyed by UpgradeDefinition.Id (serializable / network friendly).</summary>
    public sealed class UpgradeState
    {
        private readonly Dictionary<string, int> _levels = new Dictionary<string, int>();

        public event Action Changed;

        public IReadOnlyDictionary<string, int> Levels => _levels;

        public int GetLevel(UpgradeDefinition def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) return 0;
            return _levels.TryGetValue(def.Id, out int lvl) ? lvl : 0;
        }

        public float Value(UpgradeDefinition def) => def == null ? 0f : def.ValueAt(GetLevel(def));

        public bool IsMaxed(UpgradeDefinition def) => def != null && GetLevel(def) >= def.MaxLevel;

        public bool PrerequisiteMet(UpgradeDefinition def) =>
            def != null && (def.Requires == null || GetLevel(def.Requires) >= def.RequiresLevel);

        public bool CanBuy(UpgradeDefinition def, EconomyState eco)
        {
            if (def == null || eco == null || string.IsNullOrEmpty(def.Id)) return false;
            if (IsMaxed(def) || !PrerequisiteMet(def)) return false;
            return eco.Money >= def.CostForLevel(GetLevel(def));
        }

        /// <summary>Forgets every level (prestige).</summary>
        public void Reset()
        {
            if (_levels.Count == 0) return;
            _levels.Clear();
            Changed?.Invoke();
        }

        public bool TryBuy(UpgradeDefinition def, EconomyState eco)
        {
            if (!CanBuy(def, eco)) return false;
            int level = GetLevel(def);
            if (!eco.TrySpend(def.CostForLevel(level))) return false;
            _levels[def.Id] = level + 1;
            Changed?.Invoke();
            return true;
        }
    }
}
