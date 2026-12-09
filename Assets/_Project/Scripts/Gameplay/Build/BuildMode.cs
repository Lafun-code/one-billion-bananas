using System;
using BillionBananas.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Player build tool: B toggles it; a see-through ghost of the selected piece snaps to the 1 m cell you look at
    /// (green = can build, red = cannot). R rotates, 1–4 / mouse wheel pick the piece, left click builds (pays),
    /// right click takes the piece under the crosshair away (full refund). Hands are off while building.
    /// </summary>
    public sealed class BuildMode : MonoBehaviour
    {
        public static readonly Buildable[] Palette =
            { Buildable.BeltStraight, Buildable.BeltCurveLeft, Buildable.BeltCurveRight, Buildable.BeltEndStop, Buildable.Monkey };

        public BuildGrid Grid;
        public Camera Cam;
        public PlayerHands Hands;
        public float Reach = 10f;
        [Tooltip("Transparent material for the ghost (tinted via _BaseColor).")]
        public Material GhostMaterial;
        public Color CanColor = new Color(0.3f, 1f, 0.45f, 0.45f);
        public Color CannotColor = new Color(1f, 0.3f, 0.25f, 0.45f);
        public Color RemoveColor = new Color(1f, 0.55f, 0.1f, 0.5f);
        [Tooltip("Pit port arrows while building: free / fed by a belt.")]
        public Color PortFreeColor = new Color(0.3f, 1f, 0.45f, 0.6f);
        public Color PortLinkedColor = new Color(1f, 0.8f, 0.1f, 0.75f);
        [Tooltip("A belt points into the port from a curve: it cannot climb the rim, goods wait.")]
        public Color PortMisfedColor = new Color(1f, 0.25f, 0.2f, 0.75f);
        public LayerMask AimMask = ~0;

        public bool IsActive { get; private set; }
        public Buildable Selected => Palette[_selected];
        public Dir4 Facing { get; private set; } = Dir4.North;
        public string CurrentPrompt { get; private set; } = "";
        /// <summary>Aimed cell (valid when <see cref="HasAim"/>).</summary>
        public Cell AimCell { get; private set; }
        public bool HasAim { get; private set; }

        public event Action<bool> ActiveChanged;
        public event Action<Cell> Built;
        public event Action<Cell> Removed;

        private InputAction _toggle, _rotate, _place, _remove, _scroll;
        private readonly InputAction[] _slots = new InputAction[5];
        private GameObject[] _ghosts;
        private GameObject _removeMarker;
        private readonly System.Collections.Generic.List<GameObject> _portArrows = new System.Collections.Generic.List<GameObject>();
        private MaterialPropertyBlock _mpb;
        private int _selected;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public static string Label(Buildable b) => b switch
        {
            Buildable.BeltStraight => "Düz bant",
            Buildable.BeltCurveLeft => "Sol viraj",
            Buildable.BeltCurveRight => "Sağ viraj",
            Buildable.BeltEndStop => "Bant sonu",
            Buildable.Monkey => "Yardımcı Maymun",
            _ => b.ToString(),
        };

        private void Awake()
        {
            _toggle = new InputAction("ToggleBuild", binding: "<Keyboard>/b");
            _rotate = new InputAction("BuildRotate", binding: "<Keyboard>/r");
            _place = new InputAction("BuildPlace", binding: "<Mouse>/leftButton");
            _remove = new InputAction("BuildRemove", binding: "<Mouse>/rightButton");
            _scroll = new InputAction("BuildScroll", binding: "<Mouse>/scroll/y");
            for (int i = 0; i < _slots.Length; i++) _slots[i] = new InputAction("BuildSlot" + (i + 1), binding: "<Keyboard>/" + (i + 1));
            _mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            _toggle.Enable(); _rotate.Enable(); _place.Enable(); _remove.Enable(); _scroll.Enable();
            foreach (var s in _slots) s.Enable();
        }

        private void OnDisable()
        {
            _toggle.Disable(); _rotate.Disable(); _place.Disable(); _remove.Disable(); _scroll.Disable();
            foreach (var s in _slots) s.Disable();
            if (IsActive) SetActive(false);
        }

        private void OnDestroy()
        {
            _toggle.Dispose(); _rotate.Dispose(); _place.Dispose(); _remove.Dispose(); _scroll.Dispose();
            foreach (var s in _slots) s.Dispose();
        }

        public void SetActive(bool on)
        {
            if (IsActive == on) return;
            IsActive = on;
            if (Hands != null) Hands.SetInputEnabled(!on);
            ShowPorts(on);
            if (!on)
            {
                HideGhosts();
                CurrentPrompt = "";
                HasAim = false;
            }
            ActiveChanged?.Invoke(on);
        }

        public void Select(int index)
        {
            _selected = ((index % Palette.Length) + Palette.Length) % Palette.Length;
        }

        public void Rotate() => Facing = Dirs.Right(Facing);

        private void Update()
        {
            if (Grid == null || Cam == null) return;
            if (_toggle.WasPressedThisFrame()) SetActive(!IsActive);
            if (!IsActive) return;

            for (int i = 0; i < _slots.Length; i++) if (_slots[i].WasPressedThisFrame()) Select(i);
            float wheel = _scroll.ReadValue<float>();
            if (wheel > 0.01f) Select(_selected - 1);
            else if (wheel < -0.01f) Select(_selected + 1);
            if (_rotate.WasPressedThisFrame()) Rotate();

            UpdatePorts();
            HasAim = TryAim(out Cell cell);
            AimCell = cell;
            if (!HasAim)
            {
                HideGhosts();
                CurrentPrompt = Help("Zemine nişan al");
                return;
            }

            if (Grid.IsOccupied(cell))
            {
                ShowRemoveMarker(cell);
                CurrentPrompt = Help(Grid.TryGetMonkey(cell, out var monkey)
                    ? MonkeyTiers.Name(monkey.Tier) + " — Sağ tık: kaldır (para iade). Yükseltme: B'den çık, maymuna bakıp E"
                    : "Sağ tık: kaldır (para iade)");
                if (_remove.WasPressedThisFrame() && Grid.TryRemove(cell)) Removed?.Invoke(cell);
                return;
            }

            string reason = Grid.BlockReason(cell);
            double price = Grid.Build.NextPrice(BuildState.FamilyOf(Selected));
            bool afford = Grid.Session != null && Grid.Session.Economy.Money >= price;
            bool can = reason == null && afford;
            ShowGhost(cell, can);
            string status = reason ?? (afford ? "Sol tık: kur" : "Para yetmiyor");
            Dir4? outDir = Selected == Buildable.BeltCurveLeft ? Dirs.Left(Facing)
                : Selected == Buildable.BeltCurveRight ? Dirs.Right(Facing) : (Dir4?)null;
            if (reason == null && outDir.HasValue && Grid.IsPort(cell.Step(outDir.Value)))
                status += " · Çukura sadece düz bant girer (rampa olur)";
            CurrentPrompt = Help($"{Label(Selected)} · {NumberFormat.Money(price)}  —  {status}");
            if (can && _place.WasPressedThisFrame() && Grid.TryPlace(Selected, cell, Facing)) Built?.Invoke(cell);
        }

        private static string Help(string line) =>
            line + "\n<size=70%>1-5 / tekerlek: parça · R: döndür · Sağ tık (dolu hücre): kaldır · B: çık</size>";

        /// <summary>Cell under the crosshair: the first thing hit (a belt top, the sand) within reach.</summary>
        private bool TryAim(out Cell cell)
        {
            cell = default;
            var ray = new Ray(Cam.transform.position, Cam.transform.forward);
            Vector3 point;
            if (Physics.Raycast(ray, out var hit, Reach, AimMask, QueryTriggerInteraction.Ignore))
                point = hit.point - hit.normal * 0.02f; // just inside what was hit (a belt's own cell)
            else
            {
                if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
                float t = (Grid.GroundY - ray.origin.y) / ray.direction.y;
                if (t <= 0f || t > Reach) return false;
                point = ray.GetPoint(t);
            }
            cell = Grid.CellOf(point);
            return true;
        }

        private void EnsureGhosts()
        {
            if (_ghosts != null) return;
            _ghosts = new GameObject[Palette.Length];
            for (int i = 0; i < Palette.Length; i++)
            {
                GameObject prefab;
                if (Palette[i] == Buildable.Monkey) prefab = Grid.MonkeyPrefab != null ? Grid.MonkeyPrefab.gameObject : null;
                else
                {
                    var kind = BuildState.BeltKindOf(Palette[i]);
                    prefab = Grid.BeltPrefabs != null && (int)kind < Grid.BeltPrefabs.Length ? Grid.BeltPrefabs[(int)kind] : null;
                }
                _ghosts[i] = MakeGhost(prefab, "Ghost " + Palette[i]);
            }
            _removeMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _removeMarker.name = "Ghost Remove";
            Destroy(_removeMarker.GetComponent<Collider>());
            _removeMarker.transform.localScale = new Vector3(1.02f, 0.9f, 1.02f) * BuildGrid.CellSize;
            Ghostify(_removeMarker);
            _removeMarker.SetActive(false);
        }

        private GameObject MakeGhost(GameObject prefab, string name)
        {
            GameObject g;
            if (prefab != null)
            {
                g = Instantiate(prefab);
                foreach (var c in g.GetComponentsInChildren<Collider>(true)) Destroy(c);
                foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true)) if (!(b is BeltVisual)) b.enabled = false;
                foreach (var l in g.GetComponentsInChildren<Light>(true)) l.enabled = false;
            }
            else
            {
                g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(g.GetComponent<Collider>());
                g.transform.localScale = new Vector3(0.9f, 0.45f, 0.9f);
            }
            g.name = name;
            Ghostify(g);
            g.SetActive(false);
            return g;
        }

        private void Ghostify(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (GhostMaterial != null)
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = GhostMaterial;
                    r.sharedMaterials = mats;
                }
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private void ShowGhost(Cell cell, bool can)
        {
            EnsureGhosts();
            _removeMarker.SetActive(false);
            for (int i = 0; i < _ghosts.Length; i++)
            {
                bool on = i == _selected;
                if (_ghosts[i].activeSelf != on) _ghosts[i].SetActive(on);
            }
            var g = _ghosts[_selected];
            g.transform.SetPositionAndRotation(Grid.CellCenter(cell), Grid.Rotation(Facing));
            Tint(g, can ? CanColor : CannotColor);
        }

        private void ShowRemoveMarker(Cell cell)
        {
            EnsureGhosts();
            foreach (var g in _ghosts) if (g.activeSelf) g.SetActive(false);
            _removeMarker.SetActive(true);
            _removeMarker.transform.SetPositionAndRotation(Grid.CellCenter(cell) + Vector3.up * 0.45f * BuildGrid.CellSize, Grid.GridRotation);
            Tint(_removeMarker, RemoveColor);
        }

        /// <summary>One arrow per pit port, on the rim, pointing into the pit.</summary>
        private void ShowPorts(bool on)
        {
            if (!on)
            {
                foreach (var a in _portArrows) if (a != null) a.SetActive(false);
                return;
            }
            var ports = Grid.Ports;
            while (_portArrows.Count < ports.Count) _portArrows.Add(MakeArrow());
            for (int i = 0; i < _portArrows.Count; i++)
            {
                var a = _portArrows[i];
                bool used = i < ports.Count;
                a.SetActive(used);
                if (!used) continue;
                var inward = Dirs.Opposite(Grid.PortOutward(ports[i]));
                a.transform.SetPositionAndRotation(Grid.CellCenter(ports[i]) + Vector3.up * (Grid.RimTopHeight + 0.08f),
                    Grid.Rotation(inward));
            }
            UpdatePorts();
        }

        private void UpdatePorts()
        {
            var ports = Grid.Ports;
            for (int i = 0; i < ports.Count && i < _portArrows.Count; i++)
                Tint(_portArrows[i], Grid.IsPortConnected(ports[i]) ? PortLinkedColor
                    : Grid.IsPortMisfed(ports[i]) ? PortMisfedColor : PortFreeColor);
        }

        /// <summary>Flat chevron pointing along +Z.</summary>
        private GameObject MakeArrow()
        {
            var root = new GameObject("Ghost PortArrow");
            for (int side = -1; side <= 1; side += 2)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(bar.GetComponent<Collider>());
                bar.transform.SetParent(root.transform, false);
                bar.transform.localPosition = new Vector3(side * 0.13f, 0f, 0f);
                bar.transform.localRotation = Quaternion.Euler(0f, -side * 40f, 0f);
                bar.transform.localScale = new Vector3(0.09f, 0.04f, 0.42f) * BuildGrid.CellSize;
            }
            Ghostify(root);
            return root;
        }

        private void HideGhosts()
        {
            if (_ghosts != null) foreach (var g in _ghosts) if (g != null && g.activeSelf) g.SetActive(false);
            if (_removeMarker != null) _removeMarker.SetActive(false);
        }

        private void Tint(GameObject g, Color c)
        {
            _mpb.SetColor(BaseColor, c);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(_mpb);
        }
    }
}
