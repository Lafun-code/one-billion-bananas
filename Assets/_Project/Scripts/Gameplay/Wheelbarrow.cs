using System;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Transport tier 4. Pushed by the player (E), filled at the pile over time (hold LMB), sold in one go
    /// when it rolls into a <see cref="SellRamp"/>. Bananas are a number only (Optimizasyon L4); the visual
    /// shows the VisualBananas children by fill ratio. Falling off the map sends it home with its contents.
    /// </summary>
    public sealed class Wheelbarrow : MonoBehaviour, IInteractable, ICarrier
    {
        private const string PromptText = "E: el arabasını tut";
        private const string LabelText = "El arabası";

        public GameSession Session;
        [Tooltip("Add-mode upgrade whose value is the capacity (base 500).")]
        public UpgradeDefinition CapacityUpgrade;
        public Transform VisualBananas;
        [Tooltip("Instanced heap that shows the contents.")]
        public CarrierBananaVisual Heap;
        [Tooltip("Bananas per second while filling at the pile.")]
        public float FillRate = 250f;
        [SerializeField] private long _capacity = 500;
        [Tooltip("Below this height the wheelbarrow is returned to where it first appeared (contents kept).")]
        public float KillY = -10f;

        private readonly CarrierLoad _load = new CarrierLoad(500);
        private Rigidbody _body;
        private Collider[] _colliders;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        public long Count => _load.Count;
        public bool IsFull => _load.IsFull;
        public bool IsHeld { get; private set; }
        public string Prompt => PromptText;
        public string Label => LabelText;
        public event Action Changed;

        public long Capacity
        {
            get => _load.Capacity;
            set
            {
                _load.Capacity = value;
                _capacity = _load.Capacity;
                RefreshVisual();
                Changed?.Invoke();
            }
        }

        private void Awake()
        {
            _load.Capacity = _capacity;
            _body = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            RefreshVisual();
        }

        private void OnEnable()
        {
            if (Session != null) Session.Upgrades.Changed += SyncCapacity;
            SyncCapacity();
        }

        private void OnDisable()
        {
            if (Session != null) Session.Upgrades.Changed -= SyncCapacity;
        }

        private void FixedUpdate()
        {
            if (!IsHeld && transform.position.y < KillY) ReturnHome();
        }

        private void SyncCapacity()
        {
            if (Session == null || CapacityUpgrade == null) return;
            long cap = (long)Math.Round(Session.Upgrades.Value(CapacityUpgrade));
            if (cap != _load.Capacity) Capacity = cap;
        }

        /// <summary>Puts it back at its spawn point; its contents are kept so no banana is lost.</summary>
        public void ReturnHome()
        {
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
            if (_body == null) return;
            _body.position = _homePosition;
            _body.rotation = _homeRotation;
            if (_body.isKinematic) return;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }

        /// <summary>Takes up to <paramref name="requested"/> (and the free room) from the pile via RequestTake.</summary>
        public long Fill(GameSession s, long requested)
        {
            if (s == null || requested <= 0) return 0;
            long ask = Math.Min(requested, _load.Room);
            if (ask <= 0) return 0;
            long taken = s.RequestTake(ask);
            if (taken <= 0) return 0;
            long accepted = _load.Add(taken);
            if (accepted < taken) s.RequestReturn(taken - accepted); // never happens; keeps the count exact
            RefreshVisual();
            Changed?.Invoke();
            return accepted;
        }

        /// <summary>Continuous fill for one frame at FillRate; returns how many went in.</summary>
        public long FillFor(GameSession s, float deltaTime)
        {
            long quota = _load.FillQuota(FillRate, deltaTime);
            return quota > 0 ? Fill(s, quota) : 0;
        }

        /// <summary>Call when the player stops filling so a stored fraction does not leak into the next fill.</summary>
        public void StopFilling() => _load.ResetFill();

        /// <summary>Sells the whole content through the box; returns how many were sold.</summary>
        public long EmptyInto(SellBox box)
        {
            if (box == null || box.Session == null || _load.Count <= 0) return 0;
            long n = _load.TakeAll();
            box.SellBulk(n);
            RefreshVisual();
            Changed?.Invoke();
            return n;
        }

        public void Interact(PlayerHands hands)
        {
            if (hands != null) hands.PickUpWheelbarrow(this);
        }

        /// <summary>
        /// Held = kinematic child of <paramref name="parent"/> with only trigger colliders live (the player's
        /// CharacterController must not bump into it; the sensor still reaches the sell ramp).
        /// </summary>
        public void SetHeld(bool held, Transform parent)
        {
            IsHeld = held;
            transform.SetParent(held ? parent : null, true);
            if (_body != null)
            {
                if (held)
                {
                    _body.isKinematic = true;
                    _body.interpolation = RigidbodyInterpolation.None;
                }
                else
                {
                    _body.isKinematic = false;
                    _body.linearVelocity = Vector3.zero;
                    _body.angularVelocity = Vector3.zero;
                }
            }
            if (_colliders != null)
                foreach (var c in _colliders)
                    if (c != null) c.enabled = !held || c.isTrigger;
            if (!held) StopFilling();
        }

        private void RefreshVisual()
        {
            if (Heap != null) Heap.SetFill(Count, Capacity);
            if (VisualBananas == null) return;
            int max = VisualBananas.childCount;
            long cap = _load.Capacity;
            int shown = cap > 0 ? Mathf.CeilToInt(max * (float)((double)_load.Count / cap)) : 0;
            for (int i = 0; i < max; i++)
            {
                var child = VisualBananas.GetChild(i).gameObject;
                bool on = i < shown;
                if (child.activeSelf != on) child.SetActive(on);
            }
        }
    }
}
