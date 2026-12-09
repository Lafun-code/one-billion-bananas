using System.Collections.Generic;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// A monkey worker on one build cell, facing the cell where it puts bananas on a belt
    /// (Docs/Plans/2026-12-09-buyu-kitabi-otomasyon.md):
    /// <list type="bullet">
    /// <item>Helper (Basic): walks to the nearest foot of the pile, takes an armful, walks back, puts them on the belt one by one.</item>
    /// <item>Wizard (Advanced): stays, opens its spell book; every cast a few bananas fly from the pile to it. Skips unripe.</item>
    /// <item>Ultra: golden glove, 3 × the wizard. Skips unripe, grabs golden / emerald in reach first.</item>
    /// </list>
    /// Bananas really leave the pile (count and visual). When the belt in front is full or missing they wait in a small
    /// heap on the pallet (<see cref="MonkeyTiers.BufferCapacity"/>) and the monkey stops. E upgrades it in place.
    /// </summary>
    public sealed class MonkeyStation : MonoBehaviour, IInteractable
    {
        [Tooltip("The monkey rig (root at its feet, faces +Z); joints are looked up by name.")]
        public Transform Monkey;
        [Tooltip("Shown at the wizard tier (hat, spell book), on whatever bone they sit.")]
        public GameObject[] WizardParts = new GameObject[0];
        [Tooltip("Shown at the ultra tier (golden glove...).")]
        public GameObject[] UltraParts = new GameObject[0];
        [Tooltip("Optional glow on the book / glove while casting.")]
        public Light CastLight;

        public BuildGrid Grid { get; private set; }
        public Cell Cell { get; private set; }
        public Dir4 Facing { get; private set; }
        public MonkeyTier Tier { get; private set; }

        private enum Walk { Home, ToPile, Picking, Back }

        private struct Flight
        {
            public Vector3 From;
            public Quaternion Rot;
            public float Age, Duration;
            public BananaKind Kind;
        }

        private readonly List<BananaKind> _buffer = new List<BananaKind>();
        private readonly List<BananaKind> _carried = new List<BananaKind>();
        private readonly List<Flight> _flights = new List<Flight>();
        private Walk _walk = Walk.Home;
        private Vector3 _walkTarget, _pileTarget;
        private bool _hasPile;
        private float _timer, _pileCheck, _placeTimer, _castPose, _stride;
        private string _prompt = "";
        private string _status = "";
        private Transform _body, _hipL, _hipR, _armL, _armR;
        private CarrierBananaVisual _heap;

        public int Buffered => _buffer.Count;
        public int Carried => _carried.Count;
        public int Flying => _flights.Count;
        /// <summary>Bananas taken from the pile that are not on a belt yet.</summary>
        public int Holding => _buffer.Count + _carried.Count + _flights.Count;
        public bool HasPileInReach => _hasPile;
        public string Prompt => _prompt;

        public void Init(BuildGrid grid, Cell cell, Dir4 facing)
        {
            Grid = grid;
            Cell = cell;
            Facing = facing;
            SetTier(MonkeyTier.Helper);
        }

        public void SetTier(MonkeyTier tier)
        {
            Tier = tier;
            foreach (var p in WizardParts) if (p != null) p.SetActive(tier == MonkeyTier.Wizard);
            foreach (var p in UltraParts) if (p != null) p.SetActive(tier == MonkeyTier.Ultra);
            if (CastLight != null) CastLight.color = tier == MonkeyTier.Ultra ? new Color(1f, 0.8f, 0.3f) : new Color(0.55f, 1f, 0.6f);
            _timer = 0f;
            RefreshPrompt();
        }

        private void Awake()
        {
            if (Monkey != null)
            {
                foreach (var t in Monkey.GetComponentsInChildren<Transform>(true))
                {
                    switch (t.name)
                    {
                        case "Body": _body = t; break;
                        case "HipL": _hipL = t; break;
                        case "HipR": _hipR = t; break;
                        case "ShoulderL": _armL = t; break;
                        case "ShoulderR": _armR = t; break;
                    }
                }
                _heap = Monkey.GetComponentInChildren<CarrierBananaVisual>(true);
                if (_heap != null) _heap.Build();
            }
        }

        public void Interact(PlayerHands hands)
        {
            if (Grid != null && Grid.TryUpgradeMonkey(Cell)) RefreshPrompt();
        }

        /// <summary>Hands everything it holds back to the pile count (the station is being removed).</summary>
        public long ReturnAll()
        {
            long n = Holding;
            _buffer.Clear();
            _carried.Clear();
            _flights.Clear();
            if (n > 0 && Grid != null && Grid.Session != null) Grid.Session.RequestReturn(n);
            return n;
        }

        private Vector3 Home => Grid.CellCenter(Cell);
        private Vector3 Forward => Grid.Rotation(Facing) * Vector3.forward;
        private Vector3 HandPoint => Home + Vector3.up * 1.15f + Forward * 0.25f;
        private Cell BeltCell => Cell.Step(Facing);
        private Dir4 BeltSide => Dirs.Opposite(Facing);

        private void Update()
        {
            if (Grid == null) return;
            float dt = Time.deltaTime;
            _pileCheck -= dt;
            if (_pileCheck <= 0f)
            {
                _pileCheck = 1f;
                _hasPile = FindPile(out _pileTarget);
                RefreshPrompt();
            }

            if (Grid.IsAuthority)
            {
                PushToBelt(dt);
                if (Tier == MonkeyTier.Helper) TickHelper(dt);
                else TickCaster(dt);
            }
            TickFlights(dt);
            Animate(dt);
        }

        private void PushToBelt(float dt)
        {
            _placeTimer -= dt;
            if (_buffer.Count == 0 || _placeTimer > 0f) return;
            if (Grid.TryPush(BeltCell, BeltSide, _buffer[0]))
            {
                _buffer.RemoveAt(0);
                _placeTimer = Tier == MonkeyTier.Helper ? MonkeyTiers.HelperPlaceTime : 0f;
            }
        }

        /// <summary>Nearest pile surface point within reach, walking out from the station toward the pile centre.</summary>
        private bool FindPile(out Vector3 point)
        {
            point = default;
            var pile = Grid.Pile;
            if (pile == null || pile.Field == null) return false;
            Vector3 home = Home;
            Vector3 toCentre = pile.transform.position - home;
            toCentre.y = 0f;
            float dist = toCentre.magnitude;
            if (dist < 0.01f) return false;
            Vector3 dir = toCentre / dist;
            float range = MonkeyTiers.Range(Tier);
            for (float d = 0.5f; d <= range; d += 0.5f)
            {
                Vector3 p = home + dir * d;
                Vector3 local = p - pile.transform.position;
                float h = pile.Field.Height(local.x, local.z);
                if (h > 0.25f)
                {
                    point = new Vector3(p.x, pile.transform.position.y + h, p.z);
                    return true;
                }
            }
            return false;
        }

        private bool TakeOne(Vector3 near, out Pose pose, out BananaKind kind)
        {
            pose = new Pose(near, Random.rotation);
            kind = BananaKind.Normal;
            var session = Grid.Session;
            if (session == null || session.RequestTake(1) <= 0) return false;
            var pile = Grid.Pile;
            var tier = Tier;
            if (pile == null || !pile.TryRemoveBest(near, k => MonkeyTiers.Priority(tier, k), out pose, out kind))
            {
                // No visual banana to copy (tests, empty cells): roll a kind the monkey would accept.
                kind = BananaKinds.Roll(Random.value);
                if (MonkeyTiers.Priority(tier, kind) < 0) kind = BananaKind.Normal;
                pose = new Pose(near, Random.rotation);
            }
            return true;
        }

        private void TickCaster(float dt)
        {
            _timer -= dt;
            if (_timer > 0f) return;
            int size = MonkeyTiers.CastSize(Tier);
            if (!_hasPile || Holding + size > MonkeyTiers.BufferCapacity) { _timer = 0.2f; return; }
            _timer = MonkeyTiers.CastInterval(Tier);
            _castPose = 1f;
            for (int i = 0; i < size; i++)
            {
                Vector3 near = _pileTarget + Random.insideUnitSphere * 0.8f;
                if (!TakeOne(near, out var pose, out var kind)) break;
                _flights.Add(new Flight
                {
                    From = pose.position, Rot = pose.rotation, Kind = kind,
                    Age = -i * 0.06f, Duration = 0.65f + Vector3.Distance(pose.position, HandPoint) * 0.04f,
                });
            }
        }

        private void TickFlights(float dt)
        {
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var f = _flights[i];
                f.Age += dt;
                if (f.Age >= f.Duration)
                {
                    _buffer.Add(f.Kind);
                    _flights.RemoveAt(i);
                }
                else _flights[i] = f;
            }
        }

        private void TickHelper(float dt)
        {
            Vector3 home = Home;
            switch (_walk)
            {
                case Walk.Home:
                    if (_carried.Count > 0)
                    {
                        _buffer.AddRange(_carried);
                        _carried.Clear();
                    }
                    if (_hasPile && _buffer.Count + MonkeyTiers.HelperArmful <= MonkeyTiers.BufferCapacity)
                    {
                        Vector3 flat = new Vector3(_pileTarget.x, Grid.GroundY, _pileTarget.z);
                        Vector3 back = (home - flat);
                        back.y = 0f;
                        _walkTarget = flat + back.normalized * 0.5f; // stand at the foot, not inside the pile
                        _walk = Walk.ToPile;
                    }
                    break;
                case Walk.ToPile:
                    if (StepToward(_walkTarget, dt))
                    {
                        _walk = Walk.Picking;
                        _timer = MonkeyTiers.HelperPickTime;
                    }
                    break;
                case Walk.Picking:
                    _timer -= dt;
                    if (_timer <= 0f)
                    {
                        for (int i = 0; i < MonkeyTiers.HelperArmful; i++)
                        {
                            if (!TakeOne(_pileTarget, out _, out var kind)) break;
                            _carried.Add(kind);
                        }
                        _walk = Walk.Back;
                    }
                    break;
                case Walk.Back:
                    if (StepToward(home, dt)) _walk = Walk.Home;
                    break;
            }
        }

        /// <summary>Moves the monkey toward <paramref name="target"/> on the ground; true when it got there.</summary>
        private bool StepToward(Vector3 target, float dt)
        {
            if (Monkey == null) return true;
            Vector3 pos = Monkey.position;
            Vector3 to = target - pos;
            to.y = 0f;
            float d = to.magnitude;
            float step = MonkeyTiers.HelperWalkSpeed * dt;
            if (d <= step)
            {
                Monkey.position = new Vector3(target.x, Grid.GroundY, target.z);
                return true;
            }
            Vector3 dir = to / d;
            Monkey.position = new Vector3(pos.x + dir.x * step, Grid.GroundY, pos.z + dir.z * step);
            Monkey.rotation = Quaternion.Slerp(Monkey.rotation, Quaternion.LookRotation(dir, Vector3.up), 1f - Mathf.Exp(-dt * 12f));
            return false;
        }

        private void Animate(float dt)
        {
            if (Monkey == null) return;
            bool walking = Tier == MonkeyTier.Helper && (_walk == Walk.ToPile || _walk == Walk.Back);
            if (!walking && (Tier != MonkeyTier.Helper || _walk == Walk.Home))
            {
                // At home: face the belt.
                Monkey.position = Vector3.Lerp(Monkey.position, Home, 1f - Mathf.Exp(-dt * 10f));
                Monkey.rotation = Quaternion.Slerp(Monkey.rotation, Grid.Rotation(Facing), 1f - Mathf.Exp(-dt * 8f));
            }
            _stride = walking ? _stride + dt * MonkeyTiers.HelperWalkSpeed * 4.5f : 0f;
            float s = walking ? Mathf.Sin(_stride) : 0f;
            _castPose = Mathf.Max(0f, _castPose - dt * 2.5f);
            bool loaded = _carried.Count > 0;
            if (_hipL != null) _hipL.localRotation = Quaternion.Euler(s * 32f, 0f, 0f);
            if (_hipR != null) _hipR.localRotation = Quaternion.Euler(-s * 32f, 0f, 0f);
            float cast = Tier == MonkeyTier.Helper ? 0f : Mathf.SmoothStep(0f, 1f, _castPose);
            float armL = loaded ? -70f : Tier == MonkeyTier.Helper ? s * -28f : -40f - cast * 90f;
            float armR = loaded ? -70f : Tier == MonkeyTier.Helper ? s * 28f : -60f - cast * 60f;
            if (_armL != null) _armL.localRotation = Quaternion.Euler(armL, 0f, -12f);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(armR, 0f, 12f);
            if (_body != null) _body.localRotation = Quaternion.Euler(loaded ? 8f : -cast * 6f, 0f, walking ? s * 4f : 0f);
            if (_heap != null) _heap.SetFill(_carried.Count, MonkeyTiers.HelperArmful);
            if (CastLight != null) CastLight.intensity = Tier == MonkeyTier.Helper ? 0f : 0.4f + cast * 2.5f;
        }

        private void RefreshPrompt()
        {
            if (Grid == null) return;
            _status = !_hasPile ? "Yığın menzil dışında, yaklaştır"
                : !Grid.Network.TryGet(BeltCell, out _) ? "Önüne bant kur"
                : _buffer.Count >= MonkeyTiers.BufferCapacity - 1 ? "Bant yetişmiyor (Bant Yağı)"
                : "Çalışıyor";
            string head = MonkeyTiers.Name(Tier) + " — " + _status;
            if (MonkeyTiers.CanUpgrade(Tier))
            {
                var next = (MonkeyTier)((int)Tier + 1);
                _prompt = head + "\nE: " + MonkeyTiers.Name(next) + " yap (" + NumberFormat.Money(MonkeyTiers.UpgradeCost(next)) + ")";
            }
            else _prompt = head + "\n(en üst seviye)";
        }

        /// <summary>Bananas to draw for this station: the waiting heap and the ones flying over.</summary>
        public void CollectVisuals(List<Matrix4x4> into, List<BananaKind> kinds, float scale)
        {
            if (Grid == null) return;
            Quaternion rot = Grid.Rotation(Facing);
            Vector3 home = Home;
            // Heap on the pallet's back-left corner, 3 per row.
            for (int i = 0; i < _buffer.Count; i++)
            {
                int row = i / 3, col = i % 3;
                Vector3 local = new Vector3(-0.3f + col * 0.06f, 0.18f + row * 0.07f, -0.28f + col * 0.04f);
                into.Add(Matrix4x4.TRS(home + rot * local, rot * Quaternion.Euler(90f, 20f * i, 0f), Vector3.one * scale));
                kinds.Add(_buffer[i]);
            }
            Vector3 hand = HandPoint;
            foreach (var f in _flights)
            {
                float u = Mathf.Clamp01(f.Age / f.Duration);
                if (u <= 0f) continue;
                float e = u * u * (3f - 2f * u);
                Vector3 p = Vector3.Lerp(f.From, hand, e) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 1.6f);
                into.Add(Matrix4x4.TRS(p, f.Rot * Quaternion.Euler(u * 540f, u * 220f, 0f), Vector3.one * scale));
                kinds.Add(f.Kind);
            }
        }
    }
}
