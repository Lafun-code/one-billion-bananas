using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>Activates Target once Upgrade reaches Level (e.g. the bucket appears after buying "bucket").</summary>
    public sealed class UnlockOnUpgrade : MonoBehaviour
    {
        public GameSession Session;
        public UpgradeDefinition Upgrade;
        public int Level = 1;
        public GameObject Target;

        private void Start()
        {
            if (Session != null) Session.Upgrades.Changed += Check;
            Check();
        }

        private void OnDestroy()
        {
            if (Session != null) Session.Upgrades.Changed -= Check;
        }

        private void Check()
        {
            if (Session == null || Upgrade == null || Target == null || Target.activeSelf) return;
            if (Session.Upgrades.GetLevel(Upgrade) >= Level) Target.SetActive(true);
        }
    }
}
