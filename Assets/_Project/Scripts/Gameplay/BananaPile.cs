using System.Collections.Generic;
using BillionBananas.Core;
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
        public int Take(int count, List<Banana> spawned, Vector3 near) => Take(count, spawned, near, null);

        /// <summary>
        /// Like <see cref="Take(int, List{Banana}, Vector3)"/>, but the first banana is exactly the aimed one
        /// (<paramref name="aimed"/>, from <see cref="BananaPileVisual.TryPick"/>); the rest come from around it.
        /// </summary>
        public int Take(int count, List<Banana> spawned, BananaPileVisual.Pick aimed) =>
            Take(count, spawned, aimed.Pose.position, aimed);

        private int Take(int count, List<Banana> spawned, Vector3 near, BananaPileVisual.Pick? aimed)
        {
            if (count <= 0 || Session == null || Pool == null) return 0;
            long taken = Session.RequestTake(count);
            Vector3 origin = SpawnPoint != null ? SpawnPoint.position : transform.position;
            int made = 0;
            for (; made < taken; made++)
            {
                Vector3 pos;
                Quaternion rot;
                Pose pose = default;
                BananaKind kind = BananaKind.Normal;
                bool fromPile = Instances != null &&
                    ((made == 0 && aimed.HasValue && Instances.TryRemovePicked(aimed.Value, out pose, out kind))
                     || Instances.TryRemoveNearest(near, out pose, out kind));
                if (fromPile)
                {
                    pos = pose.position;
                    rot = pose.rotation;
                }
                else
                {
                    pos = origin + Random.insideUnitSphere * 0.15f;
                    rot = Random.rotation;
                    kind = BananaKinds.Roll(Random.value); // no visual banana to copy: roll at the real odds
                }
                var b = Pool.Spawn(pos, rot);
                if (b == null) break;
                b.SetKind(kind);
                spawned?.Add(b);
            }
            if (made < taken) Session.RequestReturn(taken - made); // could not spawn → back to pile
            return made;
        }
    }
}
