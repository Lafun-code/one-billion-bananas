using System.Collections.Generic;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>The visual pile and "take from here" target. The pile itself is a number in EconomyState.</summary>
    public sealed class BananaPile : MonoBehaviour
    {
        public GameSession Session;
        public BananaPool Pool;
        public Transform Visual;
        public Transform SpawnPoint;

        /// <summary>RequestTake + Pool.Spawn; returns how many bananas were actually taken and spawned.</summary>
        public int Take(int count, List<Banana> spawned)
        {
            if (count <= 0 || Session == null || Pool == null) return 0;
            long taken = Session.RequestTake(count);
            Vector3 origin = SpawnPoint != null ? SpawnPoint.position : transform.position;
            int made = 0;
            for (; made < taken; made++)
            {
                Vector3 offset = Random.insideUnitSphere * 0.15f;
                var b = Pool.Spawn(origin + offset, Random.rotation);
                if (b == null) break;
                spawned?.Add(b);
            }
            if (made < taken) Session.RequestReturn(taken - made); // could not spawn → back to pile
            return made;
        }
    }
}
