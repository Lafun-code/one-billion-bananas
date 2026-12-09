using System;
using System.Collections.Generic;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// The 1 m build grid on the beach: what is placed where, the belt network it drives and the pit it feeds.
    /// Placing/removing goes through <see cref="TryPlace"/> / <see cref="TryRemove"/> (prices from
    /// <see cref="BuildState"/>). Bananas on belts were taken from the pile (InFlight) and are sold when they fall
    /// into the pit, each kind at its own value; removing a belt returns its bananas to the pile.
    /// Docs/Plans/2026-12-09-buyu-kitabi-otomasyon.md
    /// </summary>
    public sealed class BuildGrid : MonoBehaviour
    {
        public const float CellSize = 1f;

        public GameSession Session;
        [Tooltip("Pit sale (popups, sounds). Falls back to Session.RequestSell when empty.")]
        public SellBox PitSellBox;
        [Tooltip("Pit centre / rotation. The pit takes (2·PitInnerCells+1)² cells plus a ring of rim cells around them.")]
        public Transform Pit;
        [Tooltip("Pit half width in whole cells (inner 5 × 5 m pit = 2).")]
        public int PitInnerCells = 2;
        public float RimTopHeight = 0.76f;

        [Header("Belt speed")]
        [Tooltip("Upgrade whose value is the belt speed in m/s (\"Bant Yağı\"); BaseBeltSpeed when missing.")]
        public string BeltSpeedUpgradeId = "belt_speed";
        public float BaseBeltSpeed = 0.5f;
        [Tooltip("Build blocked where the pile is higher than this.")]
        public BananaPileVisual Pile;
        public float MaxPileHeight = 0.15f;
        public float GroundY = 0f;
        [Tooltip("Anything solid in these layers blocks a cell (player, props, terminal...).")]
        public LayerMask BlockMask = ~0;
        [Tooltip("Belt prefabs by BeltKind (Straight, CurveLeft, CurveRight, EndStop).")]
        public GameObject[] BeltPrefabs = new GameObject[4];
        [Tooltip("Monkey worker station (MonkeyStation on the root, faces +Z).")]
        public MonkeyStation MonkeyPrefab;
        [Tooltip("On start, turn the grid to the pit's yaw and centre the pit on a cell, so belts meet its edges square.")]
        public bool AlignToPit = true;
        [Tooltip("False on network clients (they would mirror the host).")]
        public bool IsAuthority = true;

        public readonly BeltNetwork Network = new BeltNetwork();
        public readonly BuildState Build = new BuildState();

        /// <summary>(world position at the pit edge, item) whenever a banana falls into the pit.</summary>
        /// <summary>A banana reached a port: where it left the last belt, its heading (into the pit), the item.</summary>
        public event Action<Vector3, Quaternion, BeltItem> Delivered;
        public event Action Changed;

        /// <summary>Metres every belt has run so far (drives the belt animation at the current speed).</summary>
        public static float BeltPhase { get; private set; }

        private struct Placed
        {
            public Buildable Kind;
            public Dir4 Facing;
            public GameObject Instance;
            public MonkeyStation Monkey;
        }

        private readonly Dictionary<Cell, Placed> _placed = new Dictionary<Cell, Placed>();
        private readonly List<BeltItem> _returned = new List<BeltItem>();
        private readonly Collider[] _overlap = new Collider[8];
        private readonly Dictionary<Cell, GameObject> _connectors = new Dictionary<Cell, GameObject>();
        private readonly List<Cell> _ports = new List<Cell>();
        private UpgradeDefinition _speedDef;
        private long _deliveredSinceUpdate;

        /// <summary>Bananas per second falling into the pit from belts (smoothed over a few seconds).</summary>
        public double DeliveredRate { get; private set; }

        private readonly List<MonkeyStation> _stations = new List<MonkeyStation>();

        public int PlacedCount => _placed.Count;
        public IReadOnlyList<MonkeyStation> Stations => _stations;

        public bool TryGetMonkey(Cell c, out MonkeyStation monkey)
        {
            monkey = _placed.TryGetValue(c, out var p) ? p.Monkey : null;
            return monkey != null;
        }

        private void Awake()
        {
            if (AlignToPit) AlignWithPit();
            Network.IsSink = IsSinkCell;
            Network.Delivered += OnDelivered;
            Network.Changed += RefreshConnectors;
        }

        private void Update()
        {
            Network.Speed = BeltSpeed;
            BeltPhase += Network.Speed * Time.deltaTime;
            if (IsAuthority) Network.Tick(Time.deltaTime);
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                double k = 1.0 - Math.Exp(-dt / 3.0);
                DeliveredRate += (_deliveredSinceUpdate / dt - DeliveredRate) * k;
                if (DeliveredRate < 0.01 && _deliveredSinceUpdate == 0) DeliveredRate = 0;
            }
            _deliveredSinceUpdate = 0;
        }

        /// <summary>Current belt speed (m/s) from the belt speed upgrade.</summary>
        public float BeltSpeed
        {
            get
            {
                if (Session == null) return BaseBeltSpeed;
                if (_speedDef == null || _speedDef.Id != BeltSpeedUpgradeId) _speedDef = Session.FindUpgrade(BeltSpeedUpgradeId);
                return _speedDef != null ? Mathf.Max(0.05f, Session.Upgrades.Value(_speedDef)) : BaseBeltSpeed;
            }
        }

        /// <summary>
        /// The grid frame is this transform (yaw only). Turns it to the pit's yaw and puts the pit centre in the
        /// middle of cell (0, 0). Only before anything is placed.
        /// </summary>
        public void AlignWithPit()
        {
            if (Pit == null || _placed.Count > 0) return;
            var rot = Quaternion.Euler(0f, Pit.eulerAngles.y, 0f);
            Vector3 center = Pit.position;
            center.y = GroundY;
            transform.SetPositionAndRotation(center - rot * new Vector3(0.5f, 0f, 0.5f) * CellSize, rot);
            transform.localScale = Vector3.one;
        }

        /// <summary>Grid frame rotation (yaw of this transform).</summary>
        public Quaternion GridRotation => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        public Cell CellOf(Vector3 world)
        {
            Vector3 local = Quaternion.Inverse(GridRotation) * (world - transform.position);
            return new Cell(Mathf.FloorToInt(local.x / CellSize), Mathf.FloorToInt(local.z / CellSize));
        }

        public Vector3 CellCenter(Cell c)
        {
            Vector3 p = transform.position + GridRotation * new Vector3((c.X + 0.5f) * CellSize, 0f, (c.Z + 0.5f) * CellSize);
            p.y = GroundY;
            return p;
        }

        /// <summary>World rotation of a piece facing <paramref name="facing"/> (grid directions, not world ones).</summary>
        public Quaternion Rotation(Dir4 facing) => GridRotation * Quaternion.Euler(0f, Dirs.Yaw(facing), 0f);

        /// <summary>Cell the pit's centre is in.</summary>
        public Cell PitCell => Pit != null ? CellOf(Pit.position) : default;

        /// <summary>Pit or its rim: nothing can be built here.</summary>
        public bool IsPitArea(Cell c)
        {
            if (Pit == null) return false;
            var p = PitCell;
            return Math.Abs(c.X - p.X) <= PitInnerCells + 1 && Math.Abs(c.Z - p.Z) <= PitInnerCells + 1;
        }

        /// <summary>
        /// Pit port: a rim cell on one of the four sides (corners excluded). A belt pointing straight into a port
        /// drops its bananas into the pit; anywhere else on the rim the belt just waits.
        /// </summary>
        public bool IsPort(Cell c)
        {
            if (Pit == null) return false;
            var p = PitCell;
            int dx = Math.Abs(c.X - p.X), dz = Math.Abs(c.Z - p.Z), rim = PitInnerCells + 1;
            return (dx == rim && dz <= PitInnerCells) || (dz == rim && dx <= PitInnerCells);
        }

        /// <summary>
        /// A port swallows goods only when a straight belt runs into it head-on: that belt and the port become one
        /// incline over the rim (<see cref="BeltRamp"/>). A curve into a port just waits at its end.
        /// </summary>
        public bool IsSinkCell(Cell c) => IsPort(c) && TryGetFeeder(c, out _);

        /// <summary>The straight belt that feeds <paramref name="port"/> head-on (it becomes the ramp's first half).</summary>
        public bool TryGetFeeder(Cell port, out BeltPiece feeder)
        {
            feeder = null;
            if (!IsPort(port)) return false;
            var outward = PortOutward(port);
            if (!Network.TryGet(port.Step(outward), out var p)) return false;
            if (p.Kind != BeltKind.Straight || p.Facing != Dirs.Opposite(outward)) return false;
            feeder = p;
            return true;
        }

        /// <summary>Whether <paramref name="piece"/> is the first half of a port ramp (its bananas ride up it).</summary>
        public bool IsRampFeeder(BeltPiece piece) =>
            piece.Kind == BeltKind.Straight && piece.HasOutput && TryGetFeeder(piece.OutCell, out var f) && f == piece;

        /// <summary>A belt points into the port, but not head-on with a straight piece (so it cannot go up the rim).</summary>
        public bool IsPortMisfed(Cell port)
        {
            var outward = PortOutward(port);
            return Network.TryGet(port.Step(outward), out var p) && p.HasOutput && p.OutCell == port && !TryGetFeeder(port, out _);
        }

        /// <summary>The 20 (for a 5 × 5 pit) port cells.</summary>
        public IReadOnlyList<Cell> Ports
        {
            get
            {
                _ports.Clear();
                if (Pit == null) return _ports;
                var p = PitCell;
                int r = PitInnerCells, rim = r + 1;
                for (int i = -r; i <= r; i++)
                {
                    _ports.Add(new Cell(p.X + i, p.Z - rim));
                    _ports.Add(new Cell(p.X + i, p.Z + rim));
                    _ports.Add(new Cell(p.X - rim, p.Z + i));
                    _ports.Add(new Cell(p.X + rim, p.Z + i));
                }
                return _ports;
            }
        }

        /// <summary>Direction from the pit's centre out through <paramref name="port"/> (the belt comes from there).</summary>
        public Dir4 PortOutward(Cell port)
        {
            var p = PitCell;
            int dx = port.X - p.X, dz = port.Z - p.Z;
            if (Math.Abs(dz) > Math.Abs(dx)) return dz > 0 ? Dir4.North : Dir4.South;
            return dx > 0 ? Dir4.East : Dir4.West;
        }

        /// <summary>True when a straight belt runs head-on into this port (bananas go up the ramp into the pit).</summary>
        public bool IsPortConnected(Cell port) => TryGetFeeder(port, out _);

        public bool IsOccupied(Cell c) => _placed.ContainsKey(c);

        public bool TryGetPlaced(Cell c, out Buildable kind, out Dir4 facing)
        {
            bool ok = _placed.TryGetValue(c, out var p);
            kind = p.Kind;
            facing = p.Facing;
            return ok;
        }

        /// <summary>Why a cell cannot take a new piece, or null when it can.</summary>
        public string BlockReason(Cell c)
        {
            if (_placed.ContainsKey(c)) return "Dolu";
            if (IsPitArea(c)) return "Çukurun içine kurulmaz";
            Vector3 center = CellCenter(c);
            if (Pile != null && Pile.Field != null)
            {
                Vector3 local = center - Pile.transform.position;
                if (Pile.Field.Height(local.x, local.z) > MaxPileHeight) return "Yığının üstüne kurulmaz";
            }
            int n = Physics.OverlapBoxNonAlloc(center + Vector3.up * 0.55f, new Vector3(0.45f, 0.4f, 0.45f) * CellSize,
                _overlap, GridRotation, BlockMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (_overlap[i] != null && _overlap[i].GetComponentInParent<BeltVisual>() == null) return "Engel var";
            return null;
        }

        public bool TryPlace(Buildable kind, Cell cell, Dir4 facing)
        {
            if (BlockReason(cell) != null || Session == null) return false;
            var family = BuildState.FamilyOf(kind);
            if (family == BuildFamily.Monkey && MonkeyPrefab == null) return false;
            if (!Build.TryBuy(family, Session.Economy)) return false;

            if (family == BuildFamily.Monkey)
            {
                var station = Instantiate(MonkeyPrefab, CellCenter(cell), Rotation(facing), transform);
                station.name = $"Monkey {cell}";
                station.Init(this, cell, facing);
                _stations.Add(station);
                _placed[cell] = new Placed { Kind = kind, Facing = facing, Instance = station.gameObject, Monkey = station };
                Changed?.Invoke();
                return true;
            }

            var beltKind = BuildState.BeltKindOf(kind);
            Network.Add(cell, facing, beltKind);
            GameObject go = null;
            var prefab = BeltPrefabs != null && (int)beltKind < BeltPrefabs.Length ? BeltPrefabs[(int)beltKind] : null;
            if (prefab != null)
            {
                go = Instantiate(prefab, CellCenter(cell), Rotation(facing), transform);
                go.name = $"{prefab.name} {cell}";
            }
            _placed[cell] = new Placed { Kind = kind, Facing = facing, Instance = go };
            RefreshConnectors(); // the network changed before the instance existed: hide it if it is a ramp feeder
            Changed?.Invoke();
            return true;
        }

        /// <summary>Raises the monkey on <paramref name="cell"/> one tier (pays the upgrade price).</summary>
        public bool TryUpgradeMonkey(Cell cell)
        {
            if (Session == null || !TryGetMonkey(cell, out var m) || !MonkeyTiers.CanUpgrade(m.Tier)) return false;
            var next = (MonkeyTier)((int)m.Tier + 1);
            if (!Session.Economy.TrySpend(MonkeyTiers.UpgradeCost(next))) return false;
            m.SetTier(next);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Puts a banana that was already taken from the pile onto a belt (monkeys). False when full / no belt.</summary>
        public bool TryPush(Cell cell, Dir4 side, BananaKind kind) =>
            Network.TryInsert(cell, side, new BeltItem(kind, 1));

        /// <summary>Takes the piece away: full refund of its family's last price, riding bananas back to the pile.</summary>
        public bool TryRemove(Cell cell)
        {
            if (!_placed.TryGetValue(cell, out var p)) return false;
            if (p.Monkey != null)
            {
                p.Monkey.ReturnAll();
                if (Session != null)
                {
                    Session.Economy.AddMoney(MonkeyTiers.UpgradesSpent(p.Monkey.Tier)); // moving a monkey is free too
                    Build.Refund(BuildFamily.Monkey, Session.Economy);
                }
                _stations.Remove(p.Monkey);
                Destroy(p.Monkey.gameObject);
                _placed.Remove(cell);
                Changed?.Invoke();
                return true;
            }
            _returned.Clear();
            Network.Remove(cell, _returned);
            long back = 0;
            foreach (var it in _returned) back += it.Count;
            if (back > 0 && Session != null) Session.RequestReturn(back);
            if (Session != null) Build.Refund(BuildState.FamilyOf(p.Kind), Session.Economy);
            if (p.Instance != null) Destroy(p.Instance);
            _placed.Remove(cell);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Takes <paramref name="count"/> bananas of <paramref name="kind"/> from the pile onto the belt in
        /// <paramref name="cell"/>, coming in through <paramref name="side"/>. False (nothing taken) when it is full.
        /// </summary>
        public bool TryFeed(Cell cell, Dir4 side, BananaKind kind, int count)
        {
            if (Session == null || count <= 0 || !Network.CanInsert(cell, side)) return false;
            long taken = Session.RequestTake(count);
            if (taken <= 0) return false;
            if (!Network.TryInsert(cell, side, new BeltItem(kind, (int)taken)))
            {
                Session.RequestReturn(taken);
                return false;
            }
            return true;
        }

        /// <summary>World pose of an item on a piece (item centre on the belt surface).</summary>
        public Vector3 ItemPosition(BeltPiece piece, float progress, out Quaternion heading)
        {
            BeltPiece.LocalPath(piece.Kind, Mathf.Max(0f, progress), out float x, out float z, out float h);
            Quaternion rot = Rotation(piece.Facing);
            heading = rot * Quaternion.Euler(0f, h, 0f);
            Vector3 pos = CellCenter(piece.Cell) + rot * new Vector3(x, BeltVisual.SurfaceHeight, z) * CellSize;
            // Before the start (drawing between steps, just after hopping over from the piece behind): straight back.
            if (progress < 0f) pos += heading * Vector3.forward * (progress * CellSize);
            else if (IsRampFeeder(piece))
            {
                pos += Vector3.up * (RampSlope * progress * CellSize); // first half of the pit ramp
                heading = rot * Quaternion.Euler(-RampPitch, h, 0f);
            }
            return pos;
        }

        private void RefreshConnectors()
        {
            foreach (var port in Ports)
            {
                bool on = TryGetFeeder(port, out var feeder);
                _connectors.TryGetValue(port, out var ramp);
                if (on && ramp == null) _connectors[port] = ramp = MakeConnector(port);
                else if (!on && ramp != null)
                {
                    Destroy(ramp);
                    _connectors.Remove(port);
                }
                // The ramp draws the feeder's cell too: hide the feeder's own flat model.
                if (on && _placed.TryGetValue(feeder.Cell, out var placed) && placed.Instance != null)
                    placed.Instance.SetActive(false);
            }
        }

        public bool HasConnector(Cell port) => _connectors.TryGetValue(port, out var c) && c != null;

        [Header("Pit ramp")]
        [Tooltip("Rise per metre of the incline that carries a line over the pit rim (0,33 ≈ 18°).")]
        public float RampSlope = 0.33f;
        [Tooltip("How far past the rim's inner edge the ramp reaches (bananas drop off its end).")]
        public float ConnectorOverhang = 0.35f;

        /// <summary>Run of the ramp's second half (port cell + overhang), in cells.</summary>
        public float ConnectorLength => 1f + ConnectorOverhang / CellSize;

        /// <summary>Horizontal metres a delivered banana still rides (port cell + overhang) before it falls.</summary>
        public float ConnectorRide => ConnectorLength * CellSize;

        /// <summary>Pitch of the ramp in degrees (bananas lie along it).</summary>
        public float RampPitch => Mathf.Atan(RampSlope) * Mathf.Rad2Deg;

        /// <summary>
        /// Incline over the rim: the feeding straight belt's cell plus the port cell plus the overhang, one belt rising
        /// <see cref="RampSlope"/> from the feeder's back edge, legs down to the ground (<see cref="BeltRamp"/>).
        /// </summary>
        private GameObject MakeConnector(Cell port)
        {
            Dir4 inward = Dirs.Opposite(PortOutward(port));
            Cell feederCell = port.Step(PortOutward(port));
            var prefab = BeltPrefabs != null && BeltPrefabs.Length > 0 ? BeltPrefabs[(int)BeltKind.Straight] : null;
            GameObject go;
            if (prefab != null)
            {
                go = BeltRamp.Create(prefab, RampSlope, ConnectorLength, transform); // slope is a ratio: same in cell units
                go.transform.localScale = Vector3.one * CellSize;
            }
            else
            {
                go = new GameObject();
                go.transform.SetParent(transform, false);
            }
            go.transform.SetPositionAndRotation(CellCenter(feederCell), Rotation(inward));
            go.name = "PitRamp " + port;
            return go;
        }

        private void OnDelivered(BeltPiece piece, BeltItem item)
        {
            Vector3 at = ItemPosition(piece, piece.Length, out Quaternion heading);
            var counts = BananaCounts.Of(item.Kind, item.Count);
            if (PitSellBox != null) PitSellBox.SellBulk(counts, byMachine: true);
            else Session?.RequestSell(counts, true);
            _deliveredSinceUpdate += item.Count;
            Delivered?.Invoke(at, heading, item);
        }

        /// <summary>Removes everything (prestige / tests): bananas back to the pile, prices reset, no refund.</summary>
        public void Clear()
        {
            var cells = new List<Cell>(_placed.Keys);
            foreach (var c in cells)
            {
                var m = _placed[c].Monkey;
                if (m != null)
                {
                    m.ReturnAll();
                    Destroy(m.gameObject);
                    continue;
                }
                _returned.Clear();
                Network.Remove(c, _returned);
                long back = 0;
                foreach (var it in _returned) back += it.Count;
                if (back > 0 && Session != null) Session.RequestReturn(back);
                if (_placed[c].Instance != null) Destroy(_placed[c].Instance);
            }
            _placed.Clear();
            _stations.Clear();
            foreach (var c in _connectors.Values) if (c != null) Destroy(c);
            _connectors.Clear();
            Build.Reset();
            Changed?.Invoke();
        }
    }
}
