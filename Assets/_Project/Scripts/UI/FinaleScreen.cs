using BillionBananas.Core;
using BillionBananas.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BillionBananas.UI
{
    /// <summary>
    /// Finale overlay: full-screen black fade, the "1.000.000.000 muz. 1 köle." card and the run stats with the
    /// "Yeni Köle" button. Built in code under its RectTransform (stretch over the canvas, drawn last).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FinaleScreen : MonoBehaviour
    {
        public FinaleDirector Finale;
        [Tooltip("HUD pieces hidden while the finale plays.")]
        public GameObject[] HideWhileRunning = new GameObject[0];

        private CanvasGroup _black;
        private TMP_Text _card;
        private GameObject _stats;
        private TMP_Text _statsText;
        private Button _newSlave;
        private float _fadeFrom, _fadeTo, _fadeTime, _fadeAge = 1f;

        private void Awake() => Build();

        private void OnEnable()
        {
            if (Finale == null) return;
            Finale.Started += OnStarted;
            Finale.FadeRequested += OnFade;
            Finale.CardShown += OnCard;
            Finale.StatsShown += OnStats;
            Finale.Closed += OnClosed;
        }

        private void OnDisable()
        {
            if (Finale == null) return;
            Finale.Started -= OnStarted;
            Finale.FadeRequested -= OnFade;
            Finale.CardShown -= OnCard;
            Finale.StatsShown -= OnStats;
            Finale.Closed -= OnClosed;
        }

        private void Build()
        {
            if (_black != null) return;
            var rect = (RectTransform)transform;
            Stretch(rect);
            transform.SetAsLastSibling();

            var black = NewRect("Black").gameObject;
            var img = black.AddComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;
            _black = black.AddComponent<CanvasGroup>();
            _black.alpha = 0f;
            _black.blocksRaycasts = false;

            _card = NewText("Card", 64f);
            _card.fontStyle = FontStyles.Bold;
            _card.gameObject.SetActive(false);

            _stats = NewRect("Stats").gameObject;
            var panel = (RectTransform)_stats.transform;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(820f, 560f);
            _statsText = NewText("Text", 30f, panel);
            _statsText.alignment = TextAlignmentOptions.Top;
            _statsText.rectTransform.offsetMin = new Vector2(30f, 120f);
            _statsText.rectTransform.offsetMax = new Vector2(-30f, -30f);

            var btnRect = NewRect("NewSlave", panel);
            btnRect.anchorMin = btnRect.anchorMax = new Vector2(0.5f, 0f);
            btnRect.sizeDelta = new Vector2(360f, 72f);
            btnRect.anchoredPosition = new Vector2(0f, 70f);
            var btnImg = btnRect.gameObject.AddComponent<Image>();
            btnImg.color = new Color(0.85f, 0.65f, 0.15f);
            _newSlave = btnRect.gameObject.AddComponent<Button>();
            _newSlave.targetGraphic = btnImg;
            _newSlave.onClick.AddListener(() => { if (Finale != null) Finale.RequestNewSlave(); });
            var label = NewText("Label", 32f, btnRect);
            label.text = "<b>Yeni Köle</b>";
            label.color = new Color(0.15f, 0.1f, 0.05f);
            _stats.SetActive(false);
        }

        private void OnFade(float alpha, float seconds)
        {
            _fadeFrom = _black.alpha;
            _fadeTo = alpha;
            _fadeTime = Mathf.Max(0.01f, seconds);
            _fadeAge = 0f;
        }

        private void OnCard(string text)
        {
            _card.text = text;
            _card.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        private void OnStats(RunStats s, int legendsAfter)
        {
            _black.alpha = 1f;
            _fadeAge = 1f;
            _fadeTo = 1f;
            _statsText.text =
                "<size=120%><b>Petra sözünü tutmadı.</b></size>\n<size=80%><color=#B0A898>Muzlar gemilerle dünyaya satıldı. Sen çukurdasın.</color></size>\n\n" +
                "Süre: <b>" + RunStats.Duration(s.Seconds) + "</b>\n" +
                "Elle çukura atılan: <b>" + NumberFormat.Grouped(s.ByHand) + "</b>\n" +
                "Makinelerle: <b>" + NumberFormat.Grouped(s.ByMachine) + "</b>\n" +
                "Altın muz: <b>" + NumberFormat.Grouped(s.Golden) + "</b> · Zümrüt muz: <b>" + NumberFormat.Grouped(s.Emerald) + "</b>\n" +
                "Kazanılan: <b>" + NumberFormat.Money(s.CoinsEarned) + "</b>\n\n" +
                "<color=#FFD54A>Efsane " + legendsAfter + ": yeni köle muz başı +%" + (25 * legendsAfter) + " kazanır.</color>\n" +
                "<size=80%><color=#B0A898>Uzakta bir gemi düdüğü…</color></size>";
            _stats.SetActive(true);
        }

        private void OnStarted() => SetHud(false);

        private void SetHud(bool visible)
        {
            foreach (var go in HideWhileRunning) if (go != null) go.SetActive(visible);
        }

        private void OnClosed()
        {
            SetHud(true);
            _stats.SetActive(false);
            _card.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_fadeAge >= 1f || _black == null) return;
            _fadeAge = Mathf.Min(1f, _fadeAge + Time.unscaledDeltaTime / _fadeTime);
            _black.alpha = Mathf.Lerp(_fadeFrom, _fadeTo, _fadeAge);
        }

        private RectTransform NewRect(string name, Transform parent = null)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent != null ? parent : transform, false);
            Stretch(r);
            return r;
        }

        private TMP_Text NewText(string name, float size, Transform parent = null)
        {
            var t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }
    }
}
