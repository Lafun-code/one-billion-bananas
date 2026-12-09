using System.Collections.Generic;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BillionBananas.UI
{
    /// <summary>
    /// Kraliyet Ambarı: the upgrade tree. Builds itself at runtime under <see cref="Root"/> from
    /// GameSession.Catalog — one column per <see cref="UpgradeBranch"/>, one card per upgrade at its Tier row,
    /// lines from each prerequisite. Clicking a card asks GameSession.RequestBuyUpgrade (no state here).
    /// </summary>
    public sealed class UpgradePanel : MonoBehaviour
    {
        public GameSession Session;
        public UpgradeTerminal Terminal;
        public GameObject Root;
        [Tooltip("Legacy list container; hidden when the tree is built.")]
        public RectTransform RowContainer;
        public GameObject RowTemplate;
        public Button CloseButton;

        [Header("Tree layout")]
        public Vector2 CardSize = new Vector2(250f, 74f);
        public float ColumnGap = 28f;
        public float RowGap = 14f;
        [Tooltip("Segmented level strip under each card (one segment per level).")]
        public float LevelBarHeight = 14f;
        public float LevelSegmentGap = 3f;

        private float CardHeight => CardSize.y + LevelBarHeight;

        private static readonly string[] BranchNames = { "TAŞIMA", "KÖLE", "DEĞER", "OTOMASYON" };
        private static readonly Color[] BranchColors =
        {
            new Color(0.95f, 0.75f, 0.25f), new Color(0.85f, 0.45f, 0.35f),
            new Color(0.45f, 0.8f, 0.4f), new Color(0.4f, 0.65f, 0.95f),
        };

        private static readonly Color CardBuyable = new Color(0.28f, 0.22f, 0.08f, 0.97f);
        private static readonly Color CardWaiting = new Color(0.16f, 0.14f, 0.1f, 0.95f);
        private static readonly Color CardLocked = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        private static readonly Color CardMaxed = new Color(0.12f, 0.24f, 0.12f, 0.97f);

        private sealed class Card
        {
            public UpgradeDefinition Def;
            public RectTransform Rect;
            public Image Background, Border;
            public TMP_Text Title, Level, Cost;
            public Button Button;
            public readonly List<Image> Segments = new List<Image>();
            public readonly List<Image> InLines = new List<Image>();
        }

        private readonly List<Card> _cards = new List<Card>();
        private TMP_Text _info, _wallet;
        private bool _built;

        public int CardCount => _cards.Count;

        private void Awake()
        {
            if (Root != null) Root.SetActive(false);
            if (CloseButton != null) CloseButton.onClick.AddListener(() => { if (Terminal != null) Terminal.SetOpen(false); });
        }

        private void OnEnable()
        {
            if (Terminal != null) Terminal.OpenChanged += OnOpenChanged;
            if (Session != null)
            {
                Session.Economy.Changed += Refresh;
                Session.Upgrades.Changed += Refresh;
            }
        }

        private void OnDisable()
        {
            if (Terminal != null) Terminal.OpenChanged -= OnOpenChanged;
            if (Session != null)
            {
                Session.Economy.Changed -= Refresh;
                Session.Upgrades.Changed -= Refresh;
            }
        }

        private void OnOpenChanged(bool open)
        {
            if (Root != null) Root.SetActive(open);
            if (open)
            {
                Build();
                Refresh();
            }
        }

        /// <summary>Creates the tree once (public for tests).</summary>
        public void Build()
        {
            if (_built || Session == null || Root == null) return;
            _built = true;
            if (RowContainer != null) RowContainer.gameObject.SetActive(false);
            if (RowTemplate != null) RowTemplate.SetActive(false);

            var rootRect = (RectTransform)Root.transform;
            // The tree needs most of the screen; the legacy list title is replaced by ours.
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = new Vector2(40f, 30f);
            rootRect.offsetMax = new Vector2(-40f, -30f);
            var legacyTitle = rootRect.Find("Title");
            if (legacyTitle != null) legacyTitle.gameObject.SetActive(false);
            var hint = rootRect.Find("Hint") as RectTransform;
            if (hint != null) Place(hint, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(600f, 30f));
            var tree = NewRect("Tree", rootRect);
            tree.anchorMin = tree.anchorMax = new Vector2(0.5f, 0.5f);
            tree.pivot = new Vector2(0.5f, 0.5f);

            int maxTier = 0;
            foreach (var d in Session.Catalog) if (d != null) maxTier = Mathf.Max(maxTier, d.Tier);
            int columns = BranchNames.Length;
            float width = columns * CardSize.x + (columns - 1) * ColumnGap;
            float height = 60f + (maxTier + 1) * (CardHeight + RowGap);
            tree.sizeDelta = new Vector2(width, height);
            // Fit between the title/wallet (top ~100 px) and the info/hint lines (bottom ~95 px).
            const float top = 100f, bottom = 95f;
            float room = rootRect.rect.height - top - bottom;
            float scale = room > 0f ? Mathf.Min(1f, room / height) : 1f;
            tree.localScale = new Vector3(scale, scale, 1f);
            tree.anchoredPosition = new Vector2(0f, (bottom - top) * 0.5f);

            var title = NewText("Title", rootRect, "<b>KRALİYET AMBARI</b>  <size=60%>— zincirini kendin satın al</size>", 34, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(width, 50f));
            _wallet = NewText("Wallet", rootRect, "", 24, TextAlignmentOptions.Center);
            Place(_wallet.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(width, 32f));
            _info = NewText("Info", rootRect, "", 20, TextAlignmentOptions.Center);
            Place(_info.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(width, 50f));

            var lineLayer = NewRect("Lines", tree);
            Stretch(lineLayer);
            for (int c = 0; c < columns; c++)
            {
                var head = NewText("Head_" + BranchNames[c], tree, "<b>" + BranchNames[c] + "</b>", 26, TextAlignmentOptions.Center);
                head.color = BranchColors[c];
                Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(ColumnX(c), -20f), new Vector2(CardSize.x, 36f));
            }

            var byId = new Dictionary<UpgradeDefinition, Card>();
            foreach (var def in Session.Catalog)
            {
                if (def == null) continue;
                var card = MakeCard(def, tree);
                _cards.Add(card);
                byId[def] = card;
            }
            foreach (var card in _cards)
            {
                var req = card.Def.Requires;
                Card from;
                if (req == null || !byId.TryGetValue(req, out from) || req.Branch != card.Def.Branch) continue; // cross-branch: shown as "Kilitli" text
                card.InLines.Add(MakeLine(lineLayer, from.Rect.anchoredPosition + new Vector2(0f, -CardHeight * 0.5f),
                    card.Rect.anchoredPosition + new Vector2(0f, CardHeight * 0.5f)));
            }
        }

        private float ColumnX(int column) => CardSize.x * 0.5f + column * (CardSize.x + ColumnGap);

        private Card MakeCard(UpgradeDefinition def, RectTransform parent)
        {
            int column = Mathf.Clamp((int)def.Branch, 0, BranchNames.Length - 1);
            var rect = NewRect("Card_" + def.Id, parent);
            Place(rect, new Vector2(0f, 1f), new Vector2(ColumnX(column), -60f - CardHeight * 0.5f - def.Tier * (CardHeight + RowGap)),
                new Vector2(CardSize.x, CardHeight));

            var border = rect.gameObject.AddComponent<Image>();
            border.color = BranchColors[column];
            var bg = NewRect("Bg", rect).gameObject.AddComponent<Image>();
            Inset(bg.rectTransform, new Vector4(3f, 3f, 3f, LevelBarHeight));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None; // Refresh() colours the card by state
            var captured = def;
            button.onClick.AddListener(() => { if (Session != null) Session.RequestBuyUpgrade(captured); });

            var hover = rect.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => ShowInfo(captured));
            hover.triggers.Add(enter);

            var card = new Card { Def = def, Rect = rect, Background = bg, Border = border, Button = button };
            card.Title = NewText("Title", rect, "<b>" + def.DisplayName + "</b>", 21, TextAlignmentOptions.TopLeft);
            Inset(card.Title.rectTransform, new Vector4(10f, 5f, 48f, 34f));
            card.Title.textWrappingMode = TextWrappingModes.NoWrap;
            card.Title.enableAutoSizing = true;
            card.Title.fontSizeMin = 14f;
            card.Title.fontSizeMax = 21f;
            card.Level = NewText("Level", rect, "", 18, TextAlignmentOptions.TopRight);
            Inset(card.Level.rectTransform, new Vector4(170f, 5f, 8f, 34f));
            card.Cost = NewText("Cost", rect, "", 19, TextAlignmentOptions.BottomLeft);
            Inset(card.Cost.rectTransform, new Vector4(10f, 40f, 10f, LevelBarHeight + 2f));
            BuildLevelBar(card, rect);
            return card;
        }

        /// <summary>The strip under the card: one segment per level, filled in the branch colour as levels are bought.</summary>
        private void BuildLevelBar(Card card, RectTransform rect)
        {
            var bar = NewRect("LevelBar", rect);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(3f, 3f);
            bar.offsetMax = new Vector2(-3f, LevelBarHeight - 2f);
            int n = Mathf.Max(1, card.Def.MaxLevel);
            for (int i = 0; i < n; i++)
            {
                var seg = NewRect("Seg" + (i + 1), bar);
                seg.anchorMin = new Vector2((float)i / n, 0f);
                seg.anchorMax = new Vector2((float)(i + 1) / n, 1f);
                seg.offsetMin = new Vector2(i == 0 ? 0f : LevelSegmentGap * 0.5f, 0f);
                seg.offsetMax = new Vector2(i == n - 1 ? 0f : -LevelSegmentGap * 0.5f, 0f);
                var img = seg.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                card.Segments.Add(img);
            }
        }

        private void ShowInfo(UpgradeDefinition def)
        {
            if (_info == null || def == null) return;
            string req = def.Requires != null ? "   <color=#E8B45A>Gerekli: " + def.Requires.DisplayName + " " + def.RequiresLevel + "</color>" : "";
            _info.text = "<b>" + def.DisplayName + "</b> — " + def.Description + req;
        }

        private void Refresh()
        {
            if (Root == null || !Root.activeSelf || Session == null || !_built) return;
            var ups = Session.Upgrades;
            var eco = Session.Economy;
            if (_wallet != null)
                _wallet.text = "Kesende: <b>" + NumberFormat.Money(eco.Money) + "</b>   <size=80%>muz başı " +
                               NumberFormat.Money(Session.CurrentBananaValue) + "</size>";
            foreach (var c in _cards)
            {
                int level = ups.GetLevel(c.Def);
                bool maxed = ups.IsMaxed(c.Def);
                bool prereq = ups.PrerequisiteMet(c.Def);
                bool canBuy = ups.CanBuy(c.Def, eco);
                c.Level.text = c.Def.MaxLevel > 1 ? level + "/" + c.Def.MaxLevel : (level > 0 ? "AÇIK" : "");
                if (maxed) c.Cost.text = "<color=#9BE08A>TAMAM</color>";
                else if (!prereq) c.Cost.text = "<color=#8A8A8A>Kilitli: " + c.Def.Requires.DisplayName + " " + c.Def.RequiresLevel + "</color>";
                else c.Cost.text = (canBuy ? "<color=#FFD54A>" : "<color=#C9A27A>") + NumberFormat.Money(c.Def.CostForLevel(level)) + "</color>";
                c.Background.color = maxed ? CardMaxed : !prereq ? CardLocked : canBuy ? CardBuyable : CardWaiting;
                c.Button.interactable = canBuy;
                float alpha = prereq ? 1f : 0.35f;
                var bc = c.Border.color;
                c.Border.color = new Color(bc.r, bc.g, bc.b, alpha);
                for (int i = 0; i < c.Segments.Count; i++)
                    c.Segments[i].color = i < level
                        ? new Color(bc.r, bc.g, bc.b, alpha)
                        : new Color(0.05f, 0.05f, 0.05f, prereq ? 0.9f : 0.5f);
                foreach (var line in c.InLines) line.color = new Color(1f, 1f, 1f, prereq ? 0.8f : 0.2f);
            }
        }

        // ---- tiny UI builders -------------------------------------------------------------

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            return r;
        }

        private static TMP_Text NewText(string name, Transform parent, string text, float size, TextAlignmentOptions align)
        {
            var t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.color = Color.white;
            return t;
        }

        private static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        private static void Stretch(RectTransform r, float inset = 0f)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Insets in pixels: x=left, y=top, z=right, w=bottom.</summary>
        private static void Inset(RectTransform r, Vector4 i)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(i.x, i.w);
            r.offsetMax = new Vector2(-i.z, -i.y);
        }

        private static Image MakeLine(RectTransform parent, Vector2 a, Vector2 b)
        {
            var r = NewRect("Line", parent);
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            Vector2 d = b - a;
            r.anchoredPosition = (a + b) * 0.5f;
            r.sizeDelta = new Vector2(d.magnitude, 4f);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            var img = r.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }
    }
}
