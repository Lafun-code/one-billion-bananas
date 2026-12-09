using UnityEngine;

namespace BillionBananas.Core
{
    public enum ValueMode { Add, Multiply }

    /// <summary>Upgrade tree column (Docs/Design/Oynanis.md "Upgrade ağacı").</summary>
    public enum UpgradeBranch { Transport, Slave, Value, Automation }

    [CreateAssetMenu(menuName = "Billion Bananas/Upgrade")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public UpgradeBranch Branch;
        [Tooltip("Row inside the branch column (0 = top).")]
        public int Tier;
        [TextArea] public string Description;
        public int MaxLevel = 1;
        public double BaseCost = 10;
        public double CostMultiplier = 2;
        public ValueMode Mode;
        public float BaseValue;
        public float PerLevel;
        public UpgradeDefinition Requires;
        public int RequiresLevel = 1;

        /// <summary>Cost to buy the next level when currently at <paramref name="currentLevel"/>.</summary>
        public double CostForLevel(int currentLevel) => BaseCost * System.Math.Pow(CostMultiplier, currentLevel);
        public float ValueAt(int level) =>
            Mode == ValueMode.Add ? BaseValue + PerLevel * level : BaseValue * Mathf.Pow(PerLevel, level);
    }
}
