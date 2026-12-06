using BillionBananas.Core;
using BillionBananas.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BillionBananas.UI
{
    /// <summary>Bottom-centre subtitle bar for <see cref="StoryDirector"/> lines. Builds itself under its RectTransform.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class Subtitles : MonoBehaviour
    {
        public StoryDirector Story;
        public float FadeIn = 0.15f;
        public float FadeOut = 0.35f;

        private CanvasGroup _group;
        private TMP_Text _text;
        private float _age = 999f;
        private float _hold;

        private void Awake() => Build();

        private void OnEnable()
        {
            if (Story != null) Story.Said += Show;
        }

        private void OnDisable()
        {
            if (Story != null) Story.Said -= Show;
        }

        private void Build()
        {
            if (_text != null) return;
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);
            rect.sizeDelta = new Vector2(1300f, 90f);
            _group = gameObject.GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var bg = new GameObject("Bg", typeof(RectTransform)).AddComponent<Image>();
            bg.transform.SetParent(transform, false);
            bg.color = new Color(0f, 0f, 0f, 0.55f);
            bg.raycastTarget = false;
            Stretch(bg.rectTransform);

            _text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            _text.transform.SetParent(transform, false);
            Stretch(_text.rectTransform);
            _text.rectTransform.offsetMin = new Vector2(24f, 8f);
            _text.rectTransform.offsetMax = new Vector2(-24f, -8f);
            _text.fontSize = 30f;
            _text.enableAutoSizing = true;
            _text.fontSizeMin = 18f;
            _text.fontSizeMax = 30f;
            _text.alignment = TextAlignmentOptions.Center;
            _text.raycastTarget = false;
        }

        /// <summary>Shows a line now (public for tests and debugging).</summary>
        public void Show(StoryLine line)
        {
            Build();
            _text.text = Format(line);
            _hold = line.Duration;
            _age = 0f;
        }

        public static string Format(StoryLine line)
        {
            if (line.IsNarration) return "<i><color=#D8D2C4>" + line.Text + "</color></i>";
            string color = line.Speaker == StoryScript.Petra ? "#FFD54A" : line.Speaker == StoryScript.You ? "#8FD3FF" : "#E8A0A0";
            return "<b><color=" + color + ">" + line.Speaker + ":</color></b> " + line.Text;
        }

        private void Update()
        {
            if (_group == null) return;
            _age += Time.unscaledDeltaTime;
            float a;
            if (_age < FadeIn) a = _age / FadeIn;
            else if (_age < FadeIn + _hold) a = 1f;
            else a = 1f - (_age - FadeIn - _hold) / FadeOut;
            _group.alpha = Mathf.Clamp01(a);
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
