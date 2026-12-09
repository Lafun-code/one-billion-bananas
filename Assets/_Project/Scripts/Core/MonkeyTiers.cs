namespace BillionBananas.Core
{
    /// <summary>Monkey worker tiers (Docs/Plans/2026-12-09-buyu-kitabi-otomasyon.md): Basic / Advanced / Ultra.</summary>
    public enum MonkeyTier { Helper = 0, Wizard = 1, Ultra = 2 }

    /// <summary>
    /// Numbers and picking rules of the monkey workers. The helper walks to the pile and carries an armful back;
    /// the wizard and the ultra monkey stay at the belt and pull bananas over by magic (ultra = 3 × wizard).
    /// </summary>
    public static class MonkeyTiers
    {
        public const int Count = 3;
        /// <summary>Bananas a station holds while the belt in front is full or missing.</summary>
        public const int BufferCapacity = 10;

        public const int HelperArmful = 3;
        public const float HelperWalkSpeed = 2.5f;
        public const float HelperPickTime = 0.6f;
        public const float HelperPlaceTime = 0.25f;

        public static string Name(MonkeyTier t) => t switch
        {
            MonkeyTier.Wizard => "Büyücü Maymun",
            MonkeyTier.Ultra => "Ultra Maymun",
            _ => "Yardımcı Maymun",
        };

        /// <summary>Furthest the monkey reaches for the pile (helper: walks; others: magic), metres from its cell.</summary>
        public static float Range(MonkeyTier t) => t switch
        {
            MonkeyTier.Wizard => 8f,
            MonkeyTier.Ultra => 12f,
            _ => 12f,
        };

        /// <summary>Bananas per cast and seconds between casts (wizard 4/s, ultra 3 × = 12/s). Helper: 0 (it walks).</summary>
        public static int CastSize(MonkeyTier t) => t switch
        {
            MonkeyTier.Wizard => 4,
            MonkeyTier.Ultra => 6,
            _ => 0,
        };

        public static float CastInterval(MonkeyTier t) => t switch
        {
            MonkeyTier.Wizard => 1f,
            MonkeyTier.Ultra => 0.5f,
            _ => 0f,
        };

        /// <summary>Bananas/second of a casting tier (0 for the walking helper).</summary>
        public static float CastRate(MonkeyTier t) => CastInterval(t) > 0 ? CastSize(t) / CastInterval(t) : 0f;

        /// <summary>Price to upgrade a placed monkey to <paramref name="to"/> (from the tier below). Placeholder balance.</summary>
        public static double UpgradeCost(MonkeyTier to) => to switch
        {
            MonkeyTier.Wizard => 300_000,
            MonkeyTier.Ultra => 4_000_000,
            _ => 0,
        };

        /// <summary>Money spent on upgrades for a monkey at tier <paramref name="t"/> (refunded when it is removed).</summary>
        public static double UpgradesSpent(MonkeyTier t)
        {
            double s = 0;
            for (int i = 1; i <= (int)t; i++) s += UpgradeCost((MonkeyTier)i);
            return s;
        }

        public static bool CanUpgrade(MonkeyTier t) => (int)t < Count - 1;

        /// <summary>Wizard and ultra leave unripe (green) bananas in the pile.</summary>
        public static bool SkipsUnripe(MonkeyTier t) => t >= MonkeyTier.Wizard;

        /// <summary>Ultra grabs golden / emerald bananas in reach before anything else.</summary>
        public static bool RareFirst(MonkeyTier t) => t == MonkeyTier.Ultra;

        /// <summary>
        /// Pick preference of a kind for this tier: −1 = never take it, else higher wins (distance breaks ties).
        /// </summary>
        public static int Priority(MonkeyTier t, BananaKind kind)
        {
            if (kind == BananaKind.Unripe && SkipsUnripe(t)) return -1;
            if (!RareFirst(t)) return 0;
            return kind == BananaKind.Emerald ? 2 : kind == BananaKind.Golden ? 1 : 0;
        }
    }
}
