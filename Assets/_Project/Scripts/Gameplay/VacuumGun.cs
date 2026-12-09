using System;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Transport tool "Muz Vakumu" (Docs/Plans/2026-12-08-vakum.md). Aimed at the pile it sucks bananas in at
    /// <see cref="Power"/> per second (they visibly fly off the pile into the nozzle); aimed at the pit it blows the
    /// tank out at <see cref="DumpMultiplier"/> × Power. Loose physics bananas in the suction cone are pulled in too.
    /// The tank is a number (<see cref="CarrierLoad"/>, InFlight in the economy); capacity, power and range come from
    /// upgrades. A dropped vacuum keeps its contents; one that falls off the map goes home.
    /// </summary>
    public sealed class VacuumGun : MonoBehaviour, IInteractable, ICarrier
    {
        private const string PromptText = "E: vakumu al";
        private const string LabelText = "Vakum";

        public GameSession Session;
        [Tooltip("Value = tank capacity.")]
        public UpgradeDefinition CapacityUpgrade;
        [Tooltip("Value = bananas sucked per second.")]
        public UpgradeDefinition PowerUpgrade;
        [Tooltip("Value = reach in metres.")]
        public UpgradeDefinition RangeUpgrade;

        [Header("Defaults (no upgrade wired)")]
        [SerializeField] private long _capacity = 60;
        [SerializeField] private float _power = 25f;
        [SerializeField] private float _range = 5f;
        [Tooltip("Dump speed = Power × this.")]
        public float DumpMultiplier = 2f;

        [Header("Visual")]
        [Tooltip("Mouth of the hose: sucked bananas end here, dumped ones start here.")]
        public Transform Nozzle;
        [Tooltip("Shaken while the motor runs.")]
        public Transform Model;
        public CarrierBananaVisual Heap;
        public VacuumStreamVisual Stream;
        [Tooltip("At most this many flying bananas are launched per frame; the rest move as a number only.")]
        public int MaxLaunchPerFrame = 4;
        public float ShakeAmount = 0.008f;

        [Header("Loose bananas")]
        [Tooltip("Half angle of the suction cone for loose physics bananas.")]
        public float ConeAngle = 25f;
        public float PullAcceleration = 45f;
        [Tooltip("Loose bananas closer than this to the nozzle go into the tank.")]
        public float AbsorbDistance = 0.8f;

        [Header("Misc")]
        [Tooltip("Pending dumped bananas are sold through the pit in packets this often (keeps popups readable).")]
        public float SellInterval = 0.25f;
        [Tooltip("Below this height a dropped vacuum is returned to where it first appeared (contents kept).")]
        public float KillY = -10f;
        public AudioSource Hum;

        private readonly CarrierLoad _load = new CarrierLoad(60);
        private readonly Collider[] _overlap = new Collider[64];
        private double _dumpCarry;
        private BananaCounts _pendingSell;
        private SellBox _pendingBox;
        private float _sellTimer;
        private Rigidbody _body;
        private Collider[] _colliders;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Vector3 _modelHome;
        private float _activity, _activityTarget, _pitchTarget = 1f;

        public long Count => _load.Count;

        /// <summary>Tank contents by banana kind.</summary>
        public BananaCounts Kinds => _load.Kinds;
        public long Room => _load.Room;
        public bool IsFull => _load.IsFull;
        public bool IsHeld { get; private set; }
        public bool IsSucking { get; private set; }
        public bool IsDumping { get; private set; }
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

        /// <summary>Bananas per second sucked in.</summary>
        public float Power
        {
            get => _power;
            set => _power = Mathf.Max(0f, value);
        }

        /// <summary>Reach in metres (pile, loose bananas and the pit).</summary>
        public float Range
        {
            get => _range;
            set => _range = Mathf.Max(0.5f, value);
        }

        private void Awake()
        {
            _load.Capacity = _capacity;
            _body = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            if (Model != null) _modelHome = Model.localPosition;
            if (Hum == null) Hum = GetComponent<AudioSource>();
            if (Hum != null)
            {
                if (Hum.clip == null) Hum.clip = BuildHumClip();
                Hum.loop = true;
                Hum.playOnAwake = false;
                Hum.volume = 0f;
            }
            RefreshVisual();
        }

        private void OnEnable()
        {
            if (Session != null) Session.Upgrades.Changed += SyncUpgrades;
            SyncUpgrades();
        }

        private void OnDisable()
        {
            if (Session != null) Session.Upgrades.Changed -= SyncUpgrades;
            StopUsing();
        }

        private void SyncUpgrades()
        {
            if (Session == null) return;
            if (CapacityUpgrade != null)
            {
                long cap = (long)Math.Round(Session.Upgrades.Value(CapacityUpgrade));
                if (cap != _load.Capacity) Capacity = cap;
            }
            if (PowerUpgrade != null) Power = Session.Upgrades.Value(PowerUpgrade);
            if (RangeUpgrade != null) Range = Session.Upgrades.Value(RangeUpgrade);
        }

        // ---------------------------------------------------------------- suck

        /// <summary>
        /// One frame of suction at the pile around <paramref name="aimPoint"/>: takes Power × dt bananas (never more
        /// than the free room) via RequestTake. Up to <see cref="MaxLaunchPerFrame"/> of them are plucked out of the
        /// visual pile and fly into the nozzle. Returns how many went into the tank.
        /// </summary>
        public long Suck(GameSession s, BananaPileVisual pileVisual, Vector3 aimPoint, float deltaTime)
        {
            SetMode(sucking: true, dumping: false);
            if (s == null) return 0;
            long quota = _load.FillQuota(_power, deltaTime);
            if (quota <= 0) return 0;
            long taken = s.RequestTake(quota);
            if (taken <= 0) return 0;
            long accepted = 0;
            long launches = Stream != null ? Math.Min(taken, MaxLaunchPerFrame) : 0;
            // Launched bananas are real pile bananas and keep their kind; the rest of the quota rolls at the real odds.
            for (int i = 0; i < launches; i++)
            {
                Vector3 near = aimPoint + UnityEngine.Random.insideUnitSphere * 0.4f;
                Pose pose;
                BananaKind kind;
                if (pileVisual == null || !pileVisual.TryRemoveNearest(near, out pose, out kind))
                {
                    pose = new Pose(near, UnityEngine.Random.rotation);
                    kind = BananaKinds.Roll(UnityEngine.Random.value);
                }
                accepted += _load.Add(1, kind);
                Stream.LaunchSuck(pose, kind);
            }
            for (long i = launches; i < taken; i++) accepted += _load.Add(1, BananaKinds.Roll(UnityEngine.Random.value));
            if (accepted < taken) s.RequestReturn(taken - accepted); // never happens; keeps the count exact
            RefreshVisual();
            Changed?.Invoke();
            return accepted;
        }

        /// <summary>
        /// Pulls loose physics bananas inside the suction cone (from <paramref name="origin"/> along
        /// <paramref name="direction"/>, up to Range) towards the nozzle; close ones are absorbed. Returns how many
        /// were absorbed this frame.
        /// </summary>
        public int PullLoose(BananaPool pool, Vector3 origin, Vector3 direction, float deltaTime)
        {
            SetMode(sucking: true, dumping: false);
            if (_load.Room <= 0) return 0;
            Vector3 dir = direction.normalized;
            Vector3 mouth = Nozzle != null ? Nozzle.position : origin;
            float half = _range * 0.5f;
            int n = Physics.OverlapSphereNonAlloc(origin + dir * half, half + 0.5f, _overlap, Physics.AllLayers,
                QueryTriggerInteraction.Collide);
            int absorbed = 0;
            float cos = Mathf.Cos(ConeAngle * Mathf.Deg2Rad);
            for (int i = 0; i < n; i++)
            {
                var rb = _overlap[i].attachedRigidbody;
                var b = rb != null ? rb.GetComponent<Banana>() : null;
                if (b == null || b.IsHeld || b.IsSold || !b.gameObject.activeInHierarchy) continue;
                Vector3 to = b.transform.position - origin;
                float d = to.magnitude;
                if (d > _range || (d > 0.01f && Vector3.Dot(to / d, dir) < cos)) continue;
                if (Vector3.Distance(b.transform.position, mouth) <= AbsorbDistance)
                {
                    if (Absorb(b, pool)) absorbed++;
                    if (_load.Room <= 0) break;
                    continue;
                }
                Vector3 pull = (mouth - b.transform.position).normalized;
                b.Body.AddForce(pull * PullAcceleration + Vector3.up * 2f, ForceMode.Acceleration);
                b.Body.linearVelocity = Vector3.ClampMagnitude(b.Body.linearVelocity, 14f);
            }
            return absorbed;
        }

        /// <summary>A loose banana goes into the tank (it is already InFlight, so the economy does not change).</summary>
        public bool Absorb(Banana b, BananaPool pool)
        {
            if (b == null || b.IsHeld || b.IsSold || _load.Room <= 0) return false;
            b.IsSold = true; // no sell trigger may count it any more
            if (Stream != null) Stream.LaunchSuck(new Pose(b.transform.position, b.transform.rotation), b.Kind);
            _load.Add(1, b.Kind); // before Despawn: the pool resets the kind
            if (pool != null) pool.Despawn(b);
            else b.gameObject.SetActive(false);
            RefreshVisual();
            Changed?.Invoke();
            return true;
        }

        // ---------------------------------------------------------------- dump

        /// <summary>
        /// One frame of blowing the tank out into <paramref name="box"/> at Power × DumpMultiplier per second.
        /// The bananas are sold in packets (<see cref="SellInterval"/>); returns how many left the tank.
        /// </summary>
        public long Dump(SellBox box, float deltaTime)
        {
            SetMode(sucking: false, dumping: true);
            if (box == null || _load.Count <= 0) return 0;
            if (_pendingBox != null && _pendingBox != box) FlushSell();
            _pendingBox = box;

            _dumpCarry += _power * DumpMultiplier * deltaTime;
            long whole = (long)Math.Floor(_dumpCarry);
            _dumpCarry -= whole;
            long n = _load.Remove(whole, out var dumped);
            if (n > 0)
            {
                _pendingSell.Add(dumped);
                if (Stream != null)
                {
                    Vector3 c = PitCentre(box, out float r);
                    long launches = Math.Min(n, MaxLaunchPerFrame);
                    var show = dumped; // rarest come out first, so they are always among the shown ones
                    for (int i = 0; i < launches; i++)
                    {
                        Vector2 o = UnityEngine.Random.insideUnitCircle * r;
                        var kind = BananaKind.Normal;
                        for (int k = BananaKinds.Count - 1; k >= 0; k--)
                            if (show[(BananaKind)k] > 0) { kind = (BananaKind)k; show[kind]--; break; }
                        Stream.LaunchDump(c + new Vector3(o.x, 0f, o.y), kind);
                    }
                }
                RefreshVisual();
                Changed?.Invoke();
            }

            _sellTimer += deltaTime;
            if (_sellTimer >= SellInterval || _load.Count == 0) FlushSell();
            return n;
        }

        /// <summary>Sells every dumped banana still waiting for its packet.</summary>
        public void FlushSell()
        {
            _sellTimer = 0f;
            if (_pendingSell.Total <= 0 || _pendingBox == null) return;
            var n = _pendingSell;
            _pendingSell = default;
            _pendingBox.SellBulk(n);
        }

        /// <summary>Motor off: forget stored fractions and sell what is pending.</summary>
        public void StopUsing()
        {
            _load.ResetFill();
            _dumpCarry = 0;
            FlushSell();
            SetMode(false, false);
        }

        private static Vector3 PitCentre(SellBox box, out float radius)
        {
            var col = box.GetComponent<Collider>();
            if (col != null)
            {
                Bounds b = col.bounds;
                radius = Mathf.Min(b.extents.x, b.extents.z) * 0.6f;
                return new Vector3(b.center.x, b.min.y, b.center.z);
            }
            radius = 0.8f;
            return box.transform.position;
        }

        // ---------------------------------------------------------------- holding

        public void Interact(PlayerHands hands)
        {
            if (hands != null) hands.PickUpVacuum(this);
        }

        public void SetHeld(bool held, Transform anchor)
        {
            IsHeld = held;
            transform.SetParent(held ? anchor : null, true);
            if (_body != null)
            {
                if (held)
                {
                    _body.isKinematic = true;
                    _body.interpolation = RigidbodyInterpolation.None; // moved by the camera, not by physics
                }
                else
                {
                    _body.isKinematic = false;
                    _body.interpolation = RigidbodyInterpolation.Interpolate;
                    _body.linearVelocity = Vector3.zero;
                    _body.angularVelocity = Vector3.zero;
                }
            }
            if (_colliders != null)
                foreach (var c in _colliders)
                    if (c != null) c.enabled = !held;
            if (!held) StopUsing();
        }

        /// <summary>Puts the vacuum back at its spawn point; its contents are kept so no banana is lost.</summary>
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

        private void FixedUpdate()
        {
            if (!IsHeld && transform.position.y < KillY) ReturnHome();
        }

        // ---------------------------------------------------------------- feel

        private void SetMode(bool sucking, bool dumping)
        {
            IsSucking = sucking;
            IsDumping = dumping;
            _activityTarget = sucking || dumping ? 1f : 0f;
            if (dumping) _pitchTarget = 0.85f;
            else if (sucking) _pitchTarget = _load.Room > 0 ? 1.2f : 0.95f; // a full tank strains
        }

        private void LateUpdate()
        {
            // PlayerHands calls Suck/Dump every frame while the button is held; no call this frame = motor winds down.
            _activity = Mathf.MoveTowards(_activity, _activityTarget, Time.deltaTime * 4f);
            _activityTarget = 0f;
            if (Model != null)
                Model.localPosition = _modelHome + (_activity > 0.001f
                    ? UnityEngine.Random.insideUnitSphere * (ShakeAmount * _activity)
                    : Vector3.zero);
            if (Hum != null)
            {
                Hum.volume = 0.35f * _activity;
                Hum.pitch = Mathf.Lerp(0.6f, _pitchTarget, _activity);
                if (_activity > 0.001f && !Hum.isPlaying) Hum.Play();
                else if (_activity <= 0.001f && Hum.isPlaying) Hum.Stop();
            }
        }

        private void RefreshVisual()
        {
            if (Heap == null) return;
            Heap.SetFill(Count, Capacity);
            Heap.SetKinds(_load.Kinds); // golden / emerald bananas show in the glass tank
        }

        /// <summary>Placeholder motor hum: a low buzz plus filtered noise, seamless 1 s loop.</summary>
        private static AudioClip BuildHumClip()
        {
            const int rate = 22050;
            var data = new float[rate];
            var rng = new System.Random(5);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float buzz = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.15f;
                lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.25f;
                data[i] = (buzz + lp * 0.6f) * 0.5f;
            }
            var clip = AudioClip.Create("vacuum_hum", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
