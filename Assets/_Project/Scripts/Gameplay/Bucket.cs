using System;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Carryable tool. Holds bananas as a number only (no physics bananas); the visual shows
    /// 0–8 fake bananas by fill ratio. A dropped bucket keeps its contents (they stay InFlight).
    /// </summary>
    public sealed class Bucket : MonoBehaviour, IInteractable, ICarrier
    {
        private const string PromptText = "E: kovayı al";
        private const string LabelText = "Kova";
        private const int MaxVisualBananas = 8;

        public GameSession Session;
        [Tooltip("Add-mode upgrade whose value is the capacity (base 50).")]
        public UpgradeDefinition CapacityUpgrade;
        [Tooltip("Legacy child-object bananas (optional).")]
        public Transform VisualBananas;
        [Tooltip("Instanced heap that shows the contents.")]
        public CarrierBananaVisual Heap;
        [SerializeField] private int _capacity = 50;
        [Tooltip("Below this height a dropped bucket is returned to where it first appeared (contents kept).")]
        public float KillY = -10f;

        private Rigidbody _body;
        private Collider[] _colliders;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        public long Count { get; private set; }
        public bool IsHeld { get; private set; }
        public string Prompt => PromptText;
        public string Label => LabelText;
        long ICarrier.Capacity => _capacity;
        public event Action Changed;

        public int Capacity
        {
            get => _capacity;
            set
            {
                _capacity = Mathf.Max(0, value);
                RefreshVisual();
                Changed?.Invoke();
            }
        }

        private void Awake()
        {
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

        /// <summary>Puts the bucket back at its spawn point; its contents are kept so no banana is lost.</summary>
        public void ReturnHome()
        {
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
            if (_body != null)
            {
                _body.position = _homePosition;
                _body.rotation = _homeRotation;
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
        }

        private void SyncCapacity()
        {
            if (Session == null || CapacityUpgrade == null) return;
            int cap = Mathf.RoundToInt(Session.Upgrades.Value(CapacityUpgrade));
            if (cap != _capacity) Capacity = cap;
        }

        /// <summary>Takes up to the free room from the pile via RequestTake; returns how many went in.</summary>
        public long Fill(GameSession s, long requested)
        {
            if (s == null || requested <= 0) return 0;
            long room = _capacity - Count;
            if (room <= 0) return 0;
            long taken = s.RequestTake(Math.Min(requested, room));
            if (taken <= 0) return 0;
            Count += taken;
            RefreshVisual();
            Changed?.Invoke();
            return taken;
        }

        /// <summary>Sells the whole content through the box; returns how many were sold.</summary>
        public long EmptyInto(SellBox box)
        {
            if (box == null || box.Session == null || Count <= 0) return 0;
            long n = Count;
            Count = 0;
            box.SellBulk(n);
            RefreshVisual();
            Changed?.Invoke();
            return n;
        }

        public void Interact(PlayerHands hands)
        {
            if (hands != null) hands.PickUpBucket(this);
        }

        public void SetHeld(bool held, Transform anchor)
        {
            IsHeld = held;
            transform.SetParent(held ? anchor : null, true);
            if (_body != null)
            {
                if (!held)
                {
                    _body.isKinematic = false;
                    _body.linearVelocity = Vector3.zero;
                    _body.angularVelocity = Vector3.zero;
                }
                else _body.isKinematic = true;
            }
            if (_colliders != null)
                foreach (var c in _colliders) c.enabled = !held;
        }

        private void RefreshVisual()
        {
            if (Heap != null) Heap.SetFill(Count, _capacity);
            if (VisualBananas == null) return;
            int shown = _capacity > 0 ? Mathf.CeilToInt(MaxVisualBananas * (float)Count / _capacity) : 0;
            for (int i = 0; i < VisualBananas.childCount; i++)
            {
                var child = VisualBananas.GetChild(i).gameObject;
                bool on = i < shown;
                if (child.activeSelf != on) child.SetActive(on);
            }
        }
    }
}
