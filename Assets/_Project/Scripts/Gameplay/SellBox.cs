using System;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Sell trigger. A free (not held), not-yet-sold banana entering any trigger collider on
    /// this object is sold exactly once and returned to the pool.
    /// </summary>
    public sealed class SellBox : MonoBehaviour
    {
        public GameSession Session;
        public BananaPool Pool;

        /// <summary>(count, world position) — for HUD/feedback.</summary>
        public event Action<long, Vector3> Sold;

        private void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            var banana = body != null ? body.GetComponent<Banana>() : other.GetComponent<Banana>();
            if (banana == null || banana.IsHeld || banana.IsSold) return;

            banana.IsSold = true;
            Vector3 pos = banana.transform.position;
            if (Session != null) Session.RequestSell(banana.Kind);
            if (Pool != null) Pool.Despawn(banana);
            Sold?.Invoke(1, pos);
        }

        /// <summary>Sells bananas that are only a number (e.g. vacuum contents).</summary>
        public void SellBulk(long count) => SellBulk(BananaCounts.Of(BananaKind.Normal, count));

        /// <summary>Sells a mixed packet of count-only bananas (vacuum tank, belts with <paramref name="byMachine"/>).</summary>
        public void SellBulk(BananaCounts counts, bool byMachine = false)
        {
            long count = counts.Total;
            if (count <= 0 || Session == null) return;
            Session.RequestSell(counts, byMachine);
            Sold?.Invoke(count, transform.position);
        }
    }
}
