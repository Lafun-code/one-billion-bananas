using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Shows Target once Upgrade reaches Level (e.g. the vacuum appears after buying "vacuum"). If the level drops
    /// again (prestige "Yeni Köle") the target is put back where it started and hidden.
    /// </summary>
    public sealed class UnlockOnUpgrade : MonoBehaviour
    {
        public GameSession Session;
        public UpgradeDefinition Upgrade;
        public int Level = 1;
        public GameObject Target;

        private Vector3 _startPos;
        private Quaternion _startRot;

        private void Start()
        {
            if (Target != null)
            {
                _startPos = Target.transform.position;
                _startRot = Target.transform.rotation;
            }
            if (Session != null) Session.Upgrades.Changed += Check;
            Check();
        }

        private void OnDestroy()
        {
            if (Session != null) Session.Upgrades.Changed -= Check;
        }

        private void Check()
        {
            if (Session == null || Upgrade == null || Target == null) return;
            bool unlocked = Session.Upgrades.GetLevel(Upgrade) >= Level;
            if (unlocked == Target.activeSelf) return;
            if (!unlocked)
            {
                var rb = Target.GetComponent<Rigidbody>();
                if (rb != null && !rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                Target.transform.SetPositionAndRotation(_startPos, _startRot);
            }
            Target.SetActive(unlocked);
        }
    }
}
