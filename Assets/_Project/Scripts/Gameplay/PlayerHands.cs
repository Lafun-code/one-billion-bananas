using System.Collections.Generic;
using BillionBananas.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BillionBananas.Gameplay
{
    /// <summary>Raycast interaction: take from pile, pick up, hold, charge-throw, drop, use interactables.</summary>
    public sealed class PlayerHands : MonoBehaviour
    {
        public const string PromptTakePile = "Sol tık: yığından muz al";
        public const string PromptPickUp = "Sol tık: muzu al";
        public const string PromptHolding = "Sol tık basılı tut: fırlat  ·  Sağ tık: bırak";
        public const string PromptCharging = "Bırak: fırlat!";
        public const string PromptPileEmpty = "Yığın bitti!";
        public const string PromptBucketFill = "Sol tık: kovayı doldur";
        public const string PromptBucketFull = "Kova dolu — tezgâha götür";
        public const string PromptBucketEmpty = "Sol tık: kovayı tezgâha boşalt";
        public const string PromptBucketHolding = "E / Sağ tık: kovayı bırak";

        public InputActionAsset Actions;
        public Camera Cam;
        public Transform HoldAnchor;
        public GameSession Session;
        public BananaPile Pile;
        public float Reach = 3.5f;
        [Tooltip("Add: base 1, +1 per level → bananas carried at once.")]
        public UpgradeDefinition CarryUpgrade;
        [Tooltip("Multiply: base 1, ×1.25 per level → throw speed multiplier.")]
        public UpgradeDefinition ThrowUpgrade;
        [Tooltip("Throw speeds in m/s (applied as VelocityChange).")]
        public float MinThrowForce = 2f, MaxThrowForce = 12f;
        public float ChargeTime = 1f;
        public LayerMask InteractMask = Physics.DefaultRaycastLayers;
        [Tooltip("Held bucket position relative to HoldAnchor.")]
        public Vector3 BucketHoldOffset = new Vector3(0.3f, -0.62f, 0.45f);

        private readonly List<Banana> _held = new List<Banana>();
        private readonly List<Banana> _spawnBuffer = new List<Banana>();
        private InputAction _grab, _drop, _interact;
        private bool _inputEnabled = true;
        private bool _charging;
        private float _chargeStart;

        public string CurrentPrompt { get; private set; } = "";
        public float Charge01 { get; private set; }
        public int HeldCount => _held.Count;
        public bool IsCharging => _charging;
        public Bucket HeldBucket { get; private set; }

        /// <summary>What the crosshair is on this frame (may be null).</summary>
        public RaycastHit? LookHit { get; private set; }

        public int CarryCapacity =>
            Session != null && CarryUpgrade != null
                ? Mathf.Max(1, Mathf.RoundToInt(Session.Upgrades.Value(CarryUpgrade)))
                : 1;

        private void Awake()
        {
            if (Actions != null)
            {
                _grab = Actions.FindAction("Player/Grab", true);
                _drop = Actions.FindAction("Player/Drop", true);
                _interact = Actions.FindAction("Player/Interact", true);
            }
            if (Cam == null) Cam = GetComponentInChildren<Camera>();
        }

        private void OnEnable()
        {
            if (Actions != null) Actions.FindActionMap("Player", true).Enable();
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                _charging = false;
                Charge01 = 0f;
                CurrentPrompt = "";
            }
        }

        private void Update()
        {
            if (_grab == null || Cam == null) return;
            if (!_inputEnabled) return;

            Transform camT = Cam.transform;
            LookHit = Physics.Raycast(camT.position, camT.forward, out RaycastHit hit, Reach, InteractMask,
                QueryTriggerInteraction.Ignore)
                ? hit
                : (RaycastHit?)null;

            Banana lookBanana = null;
            BananaPile lookPile = null;
            IInteractable lookInteractable = null;
            SellBox lookSellBox = null;
            if (LookHit.HasValue)
            {
                var col = LookHit.Value.collider;
                var b = col.attachedRigidbody != null ? col.attachedRigidbody.GetComponent<Banana>() : null;
                if (b != null && !b.IsHeld && !b.IsSold) lookBanana = b;
                lookPile = col.GetComponentInParent<BananaPile>();
                lookInteractable = col.GetComponentInParent<IInteractable>();
                lookSellBox = col.GetComponentInParent<SellBox>();
                if (lookSellBox == null) lookSellBox = col.transform.root.GetComponentInChildren<SellBox>();
            }

            if (HeldBucket != null)
            {
                UpdateWithBucket(lookPile, lookSellBox, lookInteractable);
                return;
            }

            bool hasRoom = _held.Count < CarryCapacity;

            if (_interact.WasPressedThisFrame() && lookInteractable != null)
                lookInteractable.Interact(this);

            if (_grab.WasPressedThisFrame())
            {
                if (hasRoom && lookBanana != null) Hold(lookBanana);
                else if (hasRoom && lookPile != null) TakeFromPile(lookPile);
                else if (_held.Count > 0) { _charging = true; _chargeStart = Time.time; }
            }

            if (_charging)
            {
                Charge01 = Mathf.Clamp01((Time.time - _chargeStart) / Mathf.Max(0.01f, ChargeTime));
                if (_grab.WasReleasedThisFrame() || !_grab.IsPressed()) Throw();
            }
            else Charge01 = 0f;

            if (_drop.WasPressedThisFrame() && _held.Count > 0) ReleaseAll(Vector3.zero, 0f);

            CurrentPrompt = PickPrompt(hasRoom, lookBanana, lookPile, lookInteractable);
        }

        private void UpdateWithBucket(BananaPile lookPile, SellBox lookSellBox, IInteractable lookInteractable)
        {
            Charge01 = 0f;
            _charging = false;
            var bucket = HeldBucket;

            if (_interact.WasPressedThisFrame())
            {
                if (lookInteractable != null && !(lookInteractable is Bucket)) lookInteractable.Interact(this);
                else DropBucket();
            }
            else if (_drop.WasPressedThisFrame()) DropBucket();
            else if (_grab.WasPressedThisFrame())
            {
                if (lookPile != null) bucket.Fill(Session, bucket.Capacity - bucket.Count);
                else if (lookSellBox != null) bucket.EmptyInto(lookSellBox);
            }

            if (HeldBucket == null) { CurrentPrompt = ""; return; }
            if (lookPile != null)
                CurrentPrompt = Session != null && Session.Economy.PileRemaining == 0 ? PromptPileEmpty
                    : bucket.Count < bucket.Capacity ? PromptBucketFill : PromptBucketFull;
            else if (lookSellBox != null && bucket.Count > 0) CurrentPrompt = PromptBucketEmpty;
            else if (lookInteractable != null && !(lookInteractable is Bucket)) CurrentPrompt = lookInteractable.Prompt;
            else CurrentPrompt = PromptBucketHolding;
        }

        /// <summary>Picks up a bucket; bananas in hand are dropped first.</summary>
        public void PickUpBucket(Bucket bucket)
        {
            if (bucket == null || HeldBucket != null || bucket.IsHeld) return;
            DropAll();
            HeldBucket = bucket;
            bucket.SetHeld(true, HoldAnchor);
            bucket.transform.localPosition = BucketHoldOffset;
            bucket.transform.localRotation = Quaternion.identity;
        }

        /// <summary>Puts the held bucket down in front of the player; it keeps its contents.</summary>
        public void DropBucket()
        {
            var bucket = HeldBucket;
            if (bucket == null) return;
            HeldBucket = null;
            // Keep the drop point in front of any wall so the bucket is not pushed out of the map.
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            float distance = 0.9f;
            if (Physics.SphereCast(origin, 0.3f, transform.forward, out RaycastHit hit, distance, InteractMask,
                    QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0f, hit.distance - 0.05f);
            bucket.SetHeld(false, null); // after the cast: re-enabled colliders must not hit themselves
            bucket.transform.SetPositionAndRotation(origin + transform.forward * distance,
                Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }

        private string PickPrompt(bool hasRoom, Banana lookBanana, BananaPile lookPile, IInteractable interactable)
        {
            if (_charging) return PromptCharging;
            if (interactable != null) return interactable.Prompt;
            if (hasRoom && lookBanana != null) return PromptPickUp;
            if (hasRoom && lookPile != null)
                return Session != null && Session.Economy.PileRemaining == 0 ? PromptPileEmpty : PromptTakePile;
            if (_held.Count > 0) return PromptHolding;
            return "";
        }

        /// <summary>Takes bananas from the pile up to the free carry capacity; returns how many are now held.</summary>
        public int TakeFromPile(BananaPile pile)
        {
            if (pile == null) return 0;
            _spawnBuffer.Clear();
            int room = CarryCapacity - _held.Count;
            int taken = LookHit.HasValue
                ? pile.Take(room, _spawnBuffer, LookHit.Value.point)
                : pile.Take(room, _spawnBuffer);
            foreach (var b in _spawnBuffer) Hold(b);
            _spawnBuffer.Clear();
            return taken;
        }

        private void Hold(Banana b)
        {
            b.SetHeld(true);
            b.transform.SetParent(HoldAnchor, true);
            _held.Add(b);
            LayoutHeld();
        }

        private void LayoutHeld()
        {
            for (int i = 0; i < _held.Count; i++)
            {
                var t = _held[i].transform;
                t.localPosition = new Vector3((i % 3 - 1) * 0.09f, (i / 3) * 0.07f, (i % 2) * 0.03f);
                t.localRotation = Quaternion.Euler(0f, 0f, (i % 3 - 1) * 12f);
            }
        }

        private void Throw()
        {
            float multiplier = Session != null && ThrowUpgrade != null ? Session.Upgrades.Value(ThrowUpgrade) : 1f;
            float speed = Mathf.Lerp(MinThrowForce, MaxThrowForce, Charge01) * multiplier;
            _charging = false;
            Charge01 = 0f;
            ReleaseAll(Cam.transform.forward, speed);
        }

        /// <summary>Lets go of every held banana; with more than one, adds ±10% scatter.</summary>
        private void ReleaseAll(Vector3 direction, float speed)
        {
            Transform poolRoot = Pile != null && Pile.Pool != null ? Pile.Pool.transform : null;
            bool scatter = _held.Count > 1 && speed > 0f;
            foreach (var b in _held)
            {
                if (b == null) continue;
                b.transform.SetParent(poolRoot, true);
                b.SetHeld(false);
                Vector3 dir = direction;
                float s = speed;
                if (scatter)
                {
                    dir = (direction + Random.insideUnitSphere * 0.1f).normalized;
                    s *= Random.Range(0.9f, 1.1f);
                }
                b.Body.linearVelocity = dir * s;
                b.Body.angularVelocity = Random.insideUnitSphere * (speed > 0f ? 6f : 1f);
            }
            _held.Clear();
        }

        /// <summary>Drops whatever bananas are in hand (used before picking up tools).</summary>
        public void DropAll()
        {
            _charging = false;
            Charge01 = 0f;
            if (_held.Count > 0) ReleaseAll(Vector3.zero, 0f);
        }
    }
}
