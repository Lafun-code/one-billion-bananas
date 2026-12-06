using BillionBananas.Core;
using BillionBananas.Gameplay;
using TMPro;
using UnityEngine;

namespace BillionBananas.UI
{
    /// <summary>
    /// World-space "+$" pop-ups above the sell box (Art Design §11 "Para pop'u"). Pooled TextMeshPro
    /// labels rise with a random drift, pop in with overshoot, face the camera and fade out.
    /// </summary>
    public sealed class SellPopups : MonoBehaviour
    {
        public GameSession Session;
        public SellBox SellBox;
        public Camera Cam;
        public int PoolSize = 16;
        public float Lifetime = 1.1f;
        public float Rise = 1.4f;
        public float FontSize = 7f;
        public float BulkFontSize = 11f;
        public long BulkThreshold = 10;
        public Color TextColor = new Color(0.36f, 0.86f, 0.36f);
        public Vector3 Offset = new Vector3(0f, 1.2f, 0f);

        private sealed class Popup
        {
            public TextMeshPro Text;
            public Vector3 Start;
            public Vector3 Drift;
            public float Age;
            public float Size;
        }

        private Popup[] _pool;
        private int _next;

        public int ActiveCount
        {
            get
            {
                int n = 0;
                if (_pool != null) foreach (var p in _pool) if (p.Age < Lifetime) n++;
                return n;
            }
        }

        private void Awake()
        {
            _pool = new Popup[Mathf.Max(1, PoolSize)];
            for (int i = 0; i < _pool.Length; i++)
            {
                var go = new GameObject("Popup" + i);
                go.transform.SetParent(transform, false);
                var t = go.AddComponent<TextMeshPro>();
                t.alignment = TextAlignmentOptions.Center;
                t.fontStyle = FontStyles.Bold;
                t.color = TextColor;
                t.outlineWidth = 0.25f;
                t.outlineColor = new Color32(60, 35, 10, 255);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.raycastTarget = false;
                go.SetActive(false);
                _pool[i] = new Popup { Text = t, Age = float.MaxValue };
            }
        }

        private void OnEnable()
        {
            if (SellBox != null) SellBox.Sold += OnSold;
        }

        private void OnDisable()
        {
            if (SellBox != null) SellBox.Sold -= OnSold;
        }

        private void OnSold(long count, Vector3 position)
        {
            double value = Session != null ? count * Session.CurrentBananaValue : count;
            var p = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            p.Text.text = "+" + NumberFormat.Money(value);
            p.Size = count >= BulkThreshold ? BulkFontSize : FontSize;
            p.Start = position + Offset;
            p.Drift = new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f));
            p.Age = 0f;
            p.Text.gameObject.SetActive(true);
            UpdatePopup(p);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            foreach (var p in _pool)
            {
                if (p.Age >= Lifetime) continue;
                p.Age += dt;
                if (p.Age >= Lifetime)
                {
                    p.Text.gameObject.SetActive(false);
                    continue;
                }
                UpdatePopup(p);
            }
        }

        private void UpdatePopup(Popup p)
        {
            float k = Mathf.Clamp01(p.Age / Lifetime);
            float up = 1f - (1f - k) * (1f - k); // ease-out
            var tr = p.Text.transform;
            tr.position = p.Start + (Vector3.up * Rise + p.Drift) * up;
            float pop = Mathf.Clamp01(p.Age / 0.18f);
            p.Text.fontSize = p.Size * BananaPileStager.EaseOutBack(pop);
            p.Text.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            var cam = Cam != null ? Cam : Camera.main;
            if (cam != null) tr.rotation = Quaternion.LookRotation(tr.position - cam.transform.position);
        }
    }
}
