using System.Collections.Generic;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// At most Capacity physics bananas. When full, the oldest free (not held) banana is
    /// recycled and its count returned to the pile, so no banana is ever lost.
    /// </summary>
    public sealed class BananaPool : MonoBehaviour
    {
        public Banana Prefab;
        public int Capacity = 400;
        public GameSession Session;
        public float KillY = -10f;

        private readonly List<Banana> _active = new List<Banana>(); // oldest first
        private readonly Stack<Banana> _free = new Stack<Banana>();

        public int ActiveCount => _active.Count;

        /// <summary>Spawns a banana; returns null only if every active banana is held.</summary>
        public Banana Spawn(Vector3 pos, Quaternion rot)
        {
            if (_active.Count >= Capacity && !RecycleOldestFree()) return null;

            Banana b = _free.Count > 0 ? _free.Pop() : Instantiate(Prefab, transform);
            b.transform.SetPositionAndRotation(pos, rot);
            b.gameObject.SetActive(true);
            if (b.Body == null) b.Body = b.GetComponent<Rigidbody>();
            b.Body.position = pos;
            b.Body.rotation = rot;
            b.ResetForSpawn();
            _active.Add(b);
            return b;
        }

        /// <summary>Back to the pool; does not touch the economy count.</summary>
        public void Despawn(Banana b)
        {
            if (b == null || !_active.Remove(b)) return;
            b.SetHeld(false);
            b.gameObject.SetActive(false);
            _free.Push(b);
        }

        private bool RecycleOldestFree()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                var b = _active[i];
                if (b.IsHeld || b.IsSold) continue;
                Despawn(b);
                if (Session != null) Session.RequestReturn(1);
                return true;
            }
            return false;
        }

        private void FixedUpdate()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var b = _active[i];
                if (b.IsHeld || b.transform.position.y >= KillY) continue;
                Despawn(b);
                if (Session != null) Session.RequestReturn(1);
            }
        }
    }
}
