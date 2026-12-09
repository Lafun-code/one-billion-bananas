using System;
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
        public const string PromptVacuumSuck = "Sol tık basılı tut: muzları çek";
        public const string PromptVacuumFull = "Hazne dolu — çukura boşalt";
        public const string PromptVacuumDump = "Sol tık basılı tut: çukura boşalt";
        public const string PromptVacuumHolding = "Yığına ya da çukura nişan al  ·  E / Sağ tık: vakumu bırak";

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
        [Tooltip("Multiplier for the held-banana stack layout; match the banana prefab scale.")]
        public float HeldSpacing = 2.2f;
        [Tooltip("Held vacuum position in camera space (it is parented to the camera, nozzle along the view).")]
        public Vector3 VacuumHoldOffset = new Vector3(0.3f, -0.5f, 0.62f);
        [Tooltip("Aiming this close (degrees) to a pit within range dumps into it even if the ray finds no collider.")]
        public float PitAimAngle = 18f;

        private readonly List<Banana> _held = new List<Banana>();
        private readonly List<Banana> _spawnBuffer = new List<Banana>();
        private InputAction _grab, _drop, _interact;
        private bool _inputEnabled = true;
        private bool _charging;
        private float _chargeStart;

        /// <summary>Bananas came into hand or into the vacuum (count) — feedback only.</summary>
        public event Action<int> Grabbed;

        /// <summary>Held bananas were thrown (count, charge 0..1) — feedback only.</summary>
        public event Action<int, float> Thrown;

        public string CurrentPrompt { get; private set; } = "";
        public float Charge01 { get; private set; }
        public int HeldCount => _held.Count;
        public bool IsCharging => _charging;
        public VacuumGun HeldVacuum { get; private set; }

        /// <summary>The bulk carrier in hand (the vacuum), for the HUD; null if none.</summary>
        public ICarrier HeldCarrier => HeldVacuum;

        /// <summary>What the crosshair is on this frame (may be null).</summary>
        public RaycastHit? LookHit { get; private set; }

        /// <summary>The single pile banana under the crosshair this frame (highlighted; taken first).</summary>
        public BananaPileVisual.Pick? LookPick { get; private set; }

        [Tooltip("How fast a taken banana flies from the pile into the hand (higher = faster).")]
        public float HoldSnapSpeed = 14f;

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
                LookPick = null;
                if (Pile != null && Pile.Instances != null) Pile.Instances.SetHighlight(null);
            }
        }

        private void OnDisable()
        {
            LookPick = null;
            if (Pile != null && Pile.Instances != null) Pile.Instances.SetHighlight(null);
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
            if (LookHit.HasValue)
            {
                var col = LookHit.Value.collider;
                var b = col.attachedRigidbody != null ? col.attachedRigidbody.GetComponent<Banana>() : null;
                if (b != null && !b.IsHeld && !b.IsSold) lookBanana = b;
                lookPile = col.GetComponentInParent<BananaPile>();
                lookInteractable = col.GetComponentInParent<IInteractable>();
            }

            // Exact pile banana under the crosshair: in front of anything else the ray hits (loose bananas, props),
            // but may lie past the pile collider, which sits a little under the visible bananas.
            LookPick = null;
            var visual = Pile != null ? Pile.Instances : null;
            if (visual != null && lookBanana == null && HeldVacuum == null)
            {
                bool hitPile = LookHit.HasValue && lookPile != null;
                float maxDist = LookHit.HasValue && !hitPile ? LookHit.Value.distance : Reach;
                if (visual.TryPick(camT.position, camT.forward, maxDist, out var pick))
                {
                    LookPick = pick;
                    lookPile = Pile;
                    lookInteractable = null; // the aimed banana is in front of whatever the ray hit
                }
            }
            if (visual != null) visual.SetHighlight(_held.Count < CarryCapacity ? LookPick : null);

            if (HeldVacuum != null)
            {
                UpdateWithVacuum(camT, lookInteractable);
                return;
            }

            bool hasRoom = _held.Count < CarryCapacity;

            if (_interact.WasPressedThisFrame() && lookInteractable != null)
                lookInteractable.Interact(this);

            if (_grab.WasPressedThisFrame())
            {
                if (hasRoom && lookBanana != null) { Hold(lookBanana); Grabbed?.Invoke(1); }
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

        private void UpdateWithVacuum(Transform camT, IInteractable lookInteractable)
        {
            Charge01 = 0f;
            _charging = false;
            var vac = HeldVacuum;
            bool otherInteractable = lookInteractable != null && !(lookInteractable is VacuumGun);

            // The vacuum reaches further than the hands: its own ray for the pile.
            BananaPile aimPile = null;
            Vector3 aimPoint = default;
            SellBox aimPit = null;
            if (Physics.Raycast(camT.position, camT.forward, out RaycastHit hit, vac.Range, InteractMask,
                    QueryTriggerInteraction.Ignore))
            {
                aimPile = hit.collider.GetComponentInParent<BananaPile>();
                aimPoint = hit.point;
                aimPit = hit.collider.GetComponentInParent<SellBox>();
                if (aimPit == null) aimPit = hit.collider.transform.root.GetComponentInChildren<SellBox>();
            }
            if (aimPit == null) aimPit = PitInSight(camT, vac.Range);
            if (aimPit != null) aimPile = null; // the pit wins: it sits right at the foot of the pile

            if (_interact.WasPressedThisFrame())
            {
                if (otherInteractable) lookInteractable.Interact(this);
                else DropVacuum();
            }
            else if (_drop.WasPressedThisFrame()) DropVacuum();
            else if (_grab.IsPressed())
            {
                if (aimPit != null) vac.Dump(aimPit, Time.deltaTime);
                else
                {
                    if (aimPile != null && vac.Room > 0)
                    {
                        long n = vac.Suck(Session, aimPile.Instances, aimPoint, Time.deltaTime);
                        if (n > 0) _suckedSinceEvent += n;
                    }
                    int loose = vac.PullLoose(Pile != null ? Pile.Pool : null, camT.position, camT.forward, Time.deltaTime);
                    _suckedSinceEvent += loose;
                }
                _grabEventTimer += Time.deltaTime;
                if (_grabEventTimer >= 0.3f) FlushGrabEvent();
            }
            else
            {
                vac.StopUsing();
                FlushGrabEvent();
            }

            if (HeldVacuum == null) { CurrentPrompt = ""; return; }
            if (aimPit != null)
                CurrentPrompt = vac.Count > 0 ? PromptVacuumDump : PromptVacuumHolding;
            else if (aimPile != null)
                CurrentPrompt = Session != null && Session.Economy.PileRemaining == 0 ? PromptPileEmpty
                    : vac.IsFull ? PromptVacuumFull : PromptVacuumSuck;
            else if (otherInteractable) CurrentPrompt = lookInteractable.Prompt;
            else CurrentPrompt = vac.IsFull ? PromptVacuumFull : PromptVacuumHolding;
        }

        private long _suckedSinceEvent;
        private float _grabEventTimer;
        private SellBox[] _pits;

        /// <summary>Grabbed feedback for the vacuum in packets (not every frame).</summary>
        private void FlushGrabEvent()
        {
            _grabEventTimer = 0f;
            if (_suckedSinceEvent <= 0) return;
            int n = (int)Math.Min(_suckedSinceEvent, int.MaxValue);
            _suckedSinceEvent = 0;
            Grabbed?.Invoke(n);
        }

        /// <summary>A pit whose centre lies within <paramref name="range"/> and close to the crosshair.</summary>
        private SellBox PitInSight(Transform camT, float range)
        {
            if (_pits == null) _pits = FindObjectsByType<SellBox>(FindObjectsInactive.Exclude);
            float cos = Mathf.Cos(PitAimAngle * Mathf.Deg2Rad);
            foreach (var pit in _pits)
            {
                if (pit == null || !pit.isActiveAndEnabled) continue;
                Vector3 to = pit.transform.position - camT.position;
                float d = to.magnitude;
                if (d <= range + 2f && d > 0.01f && Vector3.Dot(to / d, camT.forward) >= cos) return pit;
            }
            return null;
        }

        /// <summary>Picks up the vacuum; bananas in hand are dropped first.</summary>
        public void PickUpVacuum(VacuumGun vac)
        {
            if (vac == null || HeldVacuum != null || vac.IsHeld) return;
            DropAll();
            HeldVacuum = vac;
            Transform parent = Cam != null ? Cam.transform : HoldAnchor;
            vac.SetHeld(true, parent);
            vac.transform.localPosition = VacuumHoldOffset;
            // Nozzle slightly inwards so the stream meets the crosshair a few metres ahead.
            vac.transform.localRotation = Quaternion.Euler(-2f, -5f, 0f);
        }

        /// <summary>Puts the held vacuum down in front of the player; it keeps its contents.</summary>
        public void DropVacuum()
        {
            var vac = HeldVacuum;
            if (vac == null) return;
            HeldVacuum = null;
            FlushGrabEvent();
            // Keep the drop point in front of any wall so the vacuum is not pushed out of the map.
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            float distance = 0.9f;
            if (Physics.SphereCast(origin, 0.3f, transform.forward, out RaycastHit hit, distance, InteractMask,
                    QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0f, hit.distance - 0.05f);
            vac.SetHeld(false, null); // after the cast: re-enabled colliders must not hit themselves
            vac.transform.SetPositionAndRotation(origin + transform.forward * distance,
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
            int taken = LookPick.HasValue && pile == Pile ? pile.Take(room, _spawnBuffer, LookPick.Value)
                : LookHit.HasValue ? pile.Take(room, _spawnBuffer, LookHit.Value.point)
                : pile.Take(room, _spawnBuffer);
            foreach (var b in _spawnBuffer) Hold(b);
            _spawnBuffer.Clear();
            if (taken > 0) Grabbed?.Invoke(taken);
            return taken;
        }

        private void Hold(Banana b)
        {
            b.SetHeld(true);
            b.transform.SetParent(HoldAnchor, true);
            _held.Add(b); // LateUpdate eases it into its hand slot: it visibly flies there from the pile
        }

        private void LateUpdate()
        {
            if (_held.Count == 0) return;
            float k = 1f - Mathf.Exp(-HoldSnapSpeed * Time.deltaTime);
            for (int i = 0; i < _held.Count; i++)
            {
                if (_held[i] == null) continue;
                var t = _held[i].transform;
                var pos = new Vector3((i % 3 - 1) * 0.09f, (i / 3) * 0.07f, (i % 2) * 0.03f) * HeldSpacing;
                var rot = Quaternion.Euler(0f, 0f, (i % 3 - 1) * 12f);
                t.localPosition = Vector3.Lerp(t.localPosition, pos, k);
                t.localRotation = Quaternion.Slerp(t.localRotation, rot, k);
            }
        }

        private void Throw()
        {
            float multiplier = Session != null && ThrowUpgrade != null ? Session.Upgrades.Value(ThrowUpgrade) : 1f;
            float charge = Charge01;
            int count = _held.Count;
            float speed = Mathf.Lerp(MinThrowForce, MaxThrowForce, charge) * multiplier;
            _charging = false;
            Charge01 = 0f;
            ReleaseAll(Cam.transform.forward, speed);
            if (count > 0) Thrown?.Invoke(count, charge);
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
                    dir = (direction + UnityEngine.Random.insideUnitSphere * 0.1f).normalized;
                    s *= UnityEngine.Random.Range(0.9f, 1.1f);
                }
                b.Body.linearVelocity = dir * s;
                b.Body.angularVelocity = UnityEngine.Random.insideUnitSphere * (speed > 0f ? 6f : 1f);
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
