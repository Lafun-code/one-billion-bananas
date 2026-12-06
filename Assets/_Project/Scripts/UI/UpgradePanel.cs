using System.Collections.Generic;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BillionBananas.UI
{
    /// <summary>Lists GameSession.Catalog with level, next cost and a Buy button. Shown while the terminal is open.</summary>
    public sealed class UpgradePanel : MonoBehaviour
    {
        public GameSession Session;
        public UpgradeTerminal Terminal;
        public GameObject Root;
        public RectTransform RowContainer;
        [Tooltip("Inactive template with children: Name, Level, Cost (TMP_Text), Buy (Button with TMP_Text child).")]
        public GameObject RowTemplate;
        public Button CloseButton;

        private sealed class Row
        {
            public UpgradeDefinition Def;
            public TMP_Text Name, Level, Cost, BuyLabel;
            public Button Buy;
        }

        private readonly List<Row> _rows = new List<Row>();

        private void Awake()
        {
            if (Root != null) Root.SetActive(false);
            BuildRows();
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
            if (open) Refresh();
        }

        private void BuildRows()
        {
            if (Session == null || RowTemplate == null || RowContainer == null) return;
            RowTemplate.SetActive(false);
            foreach (var def in Session.Catalog)
            {
                if (def == null) continue;
                var go = Instantiate(RowTemplate, RowContainer);
                go.name = "Row_" + def.Id;
                go.SetActive(true);
                var row = new Row
                {
                    Def = def,
                    Name = go.transform.Find("Name").GetComponent<TMP_Text>(),
                    Level = go.transform.Find("Level").GetComponent<TMP_Text>(),
                    Cost = go.transform.Find("Cost").GetComponent<TMP_Text>(),
                    Buy = go.transform.Find("Buy").GetComponent<Button>(),
                };
                row.BuyLabel = row.Buy.GetComponentInChildren<TMP_Text>();
                var captured = def;
                row.Buy.onClick.AddListener(() => Session.RequestBuyUpgrade(captured));
                _rows.Add(row);
            }
        }

        private void Refresh()
        {
            if (Root == null || !Root.activeSelf || Session == null) return;
            var ups = Session.Upgrades;
            var eco = Session.Economy;
            foreach (var r in _rows)
            {
                int level = ups.GetLevel(r.Def);
                bool maxed = ups.IsMaxed(r.Def);
                bool prereq = ups.PrerequisiteMet(r.Def);
                r.Name.text = "<b>" + r.Def.DisplayName + "</b>\n<size=70%>" + r.Def.Description + "</size>";
                r.Level.text = "Seviye " + level + "/" + r.Def.MaxLevel;
                if (maxed) r.Cost.text = "MAKS";
                else if (!prereq)
                    r.Cost.text = "<color=#E07A5F>Gerekli: " + r.Def.Requires.DisplayName + " " + r.Def.RequiresLevel + "</color>";
                else r.Cost.text = NumberFormat.Money(r.Def.CostForLevel(level));
                r.Buy.interactable = ups.CanBuy(r.Def, eco);
                r.BuyLabel.text = maxed ? "—" : "Satın Al";
            }
        }
    }
}
