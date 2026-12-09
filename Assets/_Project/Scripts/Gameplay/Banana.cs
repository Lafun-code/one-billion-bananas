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
