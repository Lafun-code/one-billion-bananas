using BillionBananas.Core;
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
        [Tooltip("Materials / crystal mesh of the special kinds; empty = every kind looks normal.")]
        public BananaKindArt KindArt;

        /// <summary>Kind (value multiplier) of this banana; set with <see cref="SetKind"/>.</summary>
        public BananaKind Kind { get; private set; }

        private Collider _collider;
        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Mesh _normalMesh;
        private Material _normalBody, _normalTip;
        private readonly Material[] _mats = new Material[2];

        private void Awake()
        {
            if (Body == null) Body = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<MeshRenderer>(true);
                _filter = _renderer != null ? _renderer.GetComponent<MeshFilter>() : null;
                if (_filter != null) _normalMesh = _filter.sharedMesh;
                if (_renderer != null)
                {
                    var shared = _renderer.sharedMaterials;
                    _normalBody = shared.Length > 0 ? shared[0] : null;
                    _normalTip = shared.Length > 1 ? shared[1] : null;
                }
            }
        }

        /// <summary>Gives the banana a kind and swaps its peel material (and the crystal mesh for emerald).</summary>
        public void SetKind(BananaKind kind)
        {
            if (_renderer == null) Awake();
            Kind = kind;
            if (_renderer == null) return;
            Material body = KindArt != null ? KindArt.Body(kind) : null;
            Material tip = kind == BananaKind.Emerald && KindArt != null && KindArt.EmeraldTip != null ? KindArt.EmeraldTip : _normalTip;
            Mesh mesh = KindArt != null ? KindArt.MeshFor(kind, true) : null;
            _mats[0] = body != null ? body : _normalBody;
            _mats[1] = tip;
            _renderer.sharedMaterials = _normalTip != null || tip != null ? _mats : new[] { _mats[0] };
            if (_filter != null) _filter.sharedMesh = mesh != null ? mesh : _normalMesh;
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

        [Tooltip("Below this speed (m/s) a banana touching the ground brakes hard and settles, instead of rolling on.")]
        public float SettleSpeed = 0.8f;
        [Tooltip("How fast a slow, grounded banana loses its roll (1/s).")]
        public float RollBrake = 6f;

        private float _lastContactTime = -1f;

        private void OnCollisionStay(Collision collision) => _lastContactTime = Time.time;
        private void OnCollisionEnter(Collision collision) => _lastContactTime = Time.time;

        /// <summary>The capsule collider rolls with no resistance; brake it while it lies on something and is slow.</summary>
        private void FixedUpdate()
        {
            if (IsHeld || Body == null || Body.isKinematic || Body.IsSleeping()) return;
            if (Time.time - _lastContactTime > 0.1f) return; // in the air: keep the throw
            float speed = Body.linearVelocity.magnitude;
            if (speed > SettleSpeed) return;
            float k = Mathf.Exp(-RollBrake * Time.fixedDeltaTime);
            Body.angularVelocity *= k;
            Vector3 v = Body.linearVelocity;
            Body.linearVelocity = new Vector3(v.x * k, v.y, v.z * k);
            if (speed < 0.05f && Body.angularVelocity.sqrMagnitude < 0.01f) Body.Sleep();
        }

        internal void ResetForSpawn()
        {
            IsSold = false;
            if (Kind != BananaKind.Normal) SetKind(BananaKind.Normal);
            SetHeld(false);
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            SpawnTime = Time.time;
        }
    }
}
