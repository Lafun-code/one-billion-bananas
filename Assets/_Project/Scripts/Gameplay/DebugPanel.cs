using UnityEngine;
using UnityEngine.InputSystem;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// In-game test panel (Editor / development builds only), F1 opens/closes. Shows frame time and pile stats,
    /// teleports around the mountain, digs bananas visually at the look point, changes speed / time scale, and
    /// wraps the debug actions (next stage, almost finish, money, camera juice). Finds its references itself.
    /// While open the cursor is free and the player's look/hands are paused.
    /// </summary>
    public sealed class DebugPanel : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private GameSession _session;
        private BananaPileVisual _pile;
        private FirstPersonController _player;
        private PlayerHands _hands;
        private CameraJuice _juice;

        private bool _open;
        private Rect _window = new Rect(1480f, 120f, 420f, 10f);
        private float _speed = 1f;
        private float _timeScale = 1f;
        private float _avgMs;
        private string _last = "";
        private GUIStyle _small;

        private void Start() => FindRefs();

        private void FindRefs()
        {
            if (_session == null) _session = FindAnyObjectByType<GameSession>();
            if (_pile == null) _pile = FindAnyObjectByType<BananaPileVisual>();
            if (_player == null) _player = FindAnyObjectByType<FirstPersonController>();
            if (_hands == null) _hands = FindAnyObjectByType<PlayerHands>();
            if (_juice == null) _juice = FindAnyObjectByType<CameraJuice>();
        }

        private void Update()
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            _avgMs = _avgMs <= 0f ? ms : Mathf.Lerp(_avgMs, ms, 0.05f);
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) SetOpen(!_open);
            if (_player != null && !Mathf.Approximately(_player.SpeedMultiplier, _speed) && _open) _player.SpeedMultiplier = _speed;
        }

        private void OnDisable()
        {
            if (_open) SetOpen(false);
            Time.timeScale = 1f;
        }

        private void SetOpen(bool open)
        {
            FindRefs();
            _open = open;
            if (_player != null) _player.SetInputEnabled(!open);
            if (_hands != null) _hands.SetInputEnabled(!open);
        }

        // ------------------------------------------------------------------ actions
        private void Teleport(Vector3 pos, float yaw, string what, float pitch = -10f)
        {
            if (_player == null) return;
            if (_pile != null) pos.y = Mathf.Max(_pile.SurfaceHeight(pos), 0f) + 0.15f;
            var cc = _player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _player.transform.position = pos;
            if (cc != null) cc.enabled = true;
            _player.SetLook(yaw, pitch);
            _last = "Işınlandı: " + what;
        }

        private Vector3 PileCentre => _pile != null ? _pile.transform.position : Vector3.zero;

        /// <summary>Highest point of the current mountain (coarse grid scan).</summary>
        private Vector3 Summit()
        {
            var f = _pile != null ? _pile.Field : null;
            if (f == null) return PileCentre;
            int bi = 0, bj = 0;
            float best = -1f;
            for (int j = 0; j < f.Size; j += 4)
                for (int i = 0; i < f.Size; i += 4)
                {
                    float h = f.VertexHeight(i, j);
                    if (h > best) { best = h; bi = i; bj = j; }
                }
            return PileCentre + new Vector3(f.VertexX(bi), 0f, f.VertexX(bj));
        }

        /// <summary>Point south of the summit where the mountain drops to <paramref name="fraction"/> of its peak.</summary>
        private Vector3 SouthAt(float fraction)
        {
            Vector3 top = Summit();
            if (_pile == null || _pile.Field == null) return top + Vector3.back * 10f;
            float peak = _pile.SurfaceHeight(top) - PileCentre.y;
            Vector3 p = top;
            for (int k = 0; k < 2000 && _pile.SurfaceHeight(p) - PileCentre.y > peak * fraction; k++) p += Vector3.back * 0.25f;
            return p;
        }

        private void Dig(int count)
        {
            if (_pile == null || _player == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 target;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 300f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<BananaPile>() != null)
                target = hit.point;
            else
            {
                _last = "Kazı: dağa bakmıyorsun (300 m içinde).";
                return;
            }
            float before = _pile.SurfaceHeight(target);
            int n = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Vector3 centre = target;
            float spread = 0.4f + Mathf.Sqrt(count) * 0.03f; // wider crater for bigger digs
            for (int i = 0; i < count; i++)
            {
                Vector2 off = Random.insideUnitCircle * spread;
                var p = new Vector3(centre.x + off.x, 0f, centre.z + off.y);
                p.y = _pile.SurfaceHeight(p) + 0.1f;
                if (_pile.TryRemoveNearest(p, out _)) n++;
            }
            target = centre;
            _last = $"Kazıldı: {n} muz, yüzey {before - _pile.SurfaceHeight(target):F2} m indi ({sw.ElapsedMilliseconds} ms)";
        }

        // ------------------------------------------------------------------ GUI
        private void OnGUI()
        {
            float k = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            if (_small == null) _small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            if (!_open)
            {
                GUI.Label(new Rect(Screen.width / k - 190f, Screen.height / k - 34f, 180f, 26f), "F1: test paneli", _small);
                return;
            }
            _window = GUILayout.Window(91001, _window, DrawWindow, "Test paneli (F1 kapat)");
        }

        private void DrawWindow(int id)
        {
            var big = new GUIStyle(GUI.skin.button) { fontSize = 16 };
            var label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            var head = new GUIStyle(label) { fontStyle = FontStyle.Bold };

            // --- info
            GUILayout.Label($"{_avgMs:F1} ms  ({1000f / Mathf.Max(0.01f, _avgMs):F0} FPS)", head);
            if (_pile != null)
            {
                Vector3 pp = _player != null ? _player.transform.position : Vector3.zero;
                GUILayout.Label($"Yakın muz: {_pile.InstanceCount:N0}   Uzak muz: {_pile.FarInstanceCount:N0}\nKazılan: {(_pile.Field != null ? _pile.Field.DugVolume : 0f):F1} m³\n" +
                                $"Dağ: zirve {_pile.PeakHeight:F1} m, etek {_pile.FootRadius:F0} m\n" +
                                $"Oyuncu: ({pp.x:F0}, {pp.y:F1}, {pp.z:F0})", label);
            }
            if (_session != null)
                GUILayout.Label($"Aşama: {_session.PileStage}   Yığında: {_session.Economy.PileRemaining:N0}   Para: {_session.Economy.Money:N0}", label);

            // --- teleport
            GUILayout.Space(6);
            GUILayout.Label("Işınlan", head);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Doğuş", big)) Teleport(new Vector3(0f, 0f, -73.6f), 0f, "doğuş");
            if (GUILayout.Button("Çukur", big))
            {
                var pit = GameObject.Find("RoyalPit");
                Teleport((pit != null ? pit.transform.position : Vector3.zero) + new Vector3(-4f, 0f, -4f), 20f, "çukur");
            }
            if (GUILayout.Button("Etek", big)) Teleport(SouthAt(0.03f) + Vector3.back * 2f, 0f, "dağın eteği");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Yamaç", big)) Teleport(SouthAt(0.45f), 0f, "yamaç (yarı yükseklik)");
            if (GUILayout.Button("Zirve", big)) Teleport(Summit(), 180f, "zirve", 30f);
            if (GUILayout.Button("Uzaktan bak", big)) Teleport(PileCentre + new Vector3(-30f, 0f, -150f), 11f, "150 m uzak");
            GUILayout.EndHorizontal();

            // --- dig
            GUILayout.Space(6);
            GUILayout.Label("Baktığın yerden kaz (sadece görsel, sayaç değişmez)", head);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("10", big)) Dig(10);
            if (GUILayout.Button("100", big)) Dig(100);
            if (GUILayout.Button("1.000", big)) Dig(1000);
            if (GUILayout.Button("5.000", big)) Dig(5000);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Dağı sıfırla (çukurlar kapanır)", big) && _pile != null)
            {
                _pile.Rebuild();
                _last = "Dağ yeniden üretildi.";
            }

            // --- movement / time
            GUILayout.Space(6);
            GUILayout.Label($"Yürüme hızı ×{_speed:F1}", head);
            _speed = GUILayout.HorizontalSlider(_speed, 1f, 6f);
            GUILayout.Label($"Zaman ×{_timeScale:F2}", head);
            float ts = GUILayout.HorizontalSlider(_timeScale, 0.1f, 3f);
            if (!Mathf.Approximately(ts, _timeScale)) { _timeScale = ts; Time.timeScale = ts; }

            // --- game state
            GUILayout.Space(6);
            GUILayout.Label("Oyun", head);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1.000 MC", big) && _session != null) _session.Economy.AddMoney(1000);
            if (GUILayout.Button("+100.000 MC", big) && _session != null) _session.Economy.AddMoney(100000);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Sonraki aşama (F6)", big) && _session != null) _session.RequestDebugNextPileStage();
            if (GUILayout.Button("Son muz (F8)", big) && _session != null) _session.RequestDebugAlmostFinish();
            GUILayout.EndHorizontal();
            if (_juice != null)
            {
                bool on = _juice.ShakeEnabled || _juice.FovPunchEnabled;
                if (GUILayout.Button(on ? "Kamera sarsıntısı: açık (F7)" : "Kamera sarsıntısı: kapalı (F7)", big)) _juice.SetEnabled(!on);
            }

            if (!string.IsNullOrEmpty(_last))
            {
                GUILayout.Space(6);
                GUILayout.Label(_last, label);
            }
            GUI.DragWindow();
        }
#endif
    }
}
