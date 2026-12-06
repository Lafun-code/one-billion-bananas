using System.Collections.Generic;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>The visual pile and "take from here" target. The pile itself is a number in EconomyState.</summary>
    public sealed class BananaPile : MonoBehaviour
    {
        public GameSession Session;
        public BananaPool Pool;
        [Tooltip("Core mesh / collider (raycast target).")]
        public Transform Visual;
        public Transform SpawnPoint;
        [Tooltip("Instanced surface bananas; the nearest one is plucked when taking.")]
        public BananaPileVisual Instances;

        /// <summary>RequestTake + Pool.Spawn near the spawn point; returns how many were taken and spawned.</summary>
        public int Take(int count, List<Banana> spawned) =>
            Take(count, spawned, SpawnPoint != null ? SpawnPoint.position : transform.position);

        /// <summary>
        /// RequestTake + Pool.Spawn. Each physics banana replaces the visual instance nearest to
        /// <paramref name="near"/> so it looks plucked from the pile. Returns how many were actually taken.
        /// </summary>
        public int Take(int count, List<Banana> spawned, Vector3 near)
        {
            if (count <= 0 || Session == null || Pool == null) return 0;
            long taken = Session.RequestTake(count);
            Vector3 origin = SpawnPoint != null ? SpawnPoint.position : transform.position;
            int made = 0;
            for (; made < taken; made++)
            {
                Vector3 pos;
                Quaternion rot;
                if (Instances != null && Instances.TryRemoveNearest(near, out Pose pose))
                {
                    pos = pose.position;
                    rot = pose.rotation;
                }
                else
                {
                    pos = origin + Random.insideUnitSphere * 0.15f;
                    rot = Random.rotation;
                }
                var b = Pool.Spawn(pos, rot);
                if (b == null) break;
                spawned?.Add(b);
            }
            if (made < taken) Session.RequestReturn(taken - made); // could not spawn → back to pile
            return made;
        }
    }
}
