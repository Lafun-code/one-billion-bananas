using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>A pooled physics banana. Count bookkeeping lives in EconomyState, not here.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Banana : MonoBehaviour
    {
        public Rigidbody Body;
        public bool IsHeld;
        public bool IsSold;
        public float SpawnTime;

        private Collider _collider;

        private void Awake()
        {
            if (Body == null) Body = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
        }

        /// <summary>Held bananas are kinematic triggers: they don't block the player or fire sell triggers.</summary>
        public void SetHeld(bool held)
        {
            if (Body == null) Awake();
            IsHeld = held;
            if (held)
            {
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
            Body.isKinematic = held;
            // A held banana is moved by its parent (HoldAnchor). With interpolation on, the engine rewrites the
            // transform from the body's own lagging pose every frame and the banana stays behind, so interpolate
            // only free (simulated) bananas.
            Body.interpolation = held ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
            if (_collider != null) _collider.isTrigger = held;
        }

        internal void ResetForSpawn()
        {
            IsSold = false;
            SetHeld(false);
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            SpawnTime = Time.time;
        }
    }
}
