using BillionBananas.Core;
using BillionBananas.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BillionBananas.UI
{
    /// <summary>Money / pile / sold counters (event driven), crosshair, prompt and throw-charge bar.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public GameSession Session;
        public PlayerHands Hands;
        public SellBox SellBox;
        public TMP_Text MoneyText;
        public TMP_Text PileText;
        public TMP_Text SoldText;
        public TMP_Text PromptText;
        public TMP_Text SaleText;
        [FormerlySerializedAs("BucketText")] public TMP_Text CarrierText;
        public Image ChargeFill;
        public GameObject ChargeRoot;
        public float SaleFadeTime = 1.2f;

        private string _lastPrompt;
        private double _recentSale;
        private float _saleTime = -10f;
        private ICarrier _shownCarrier;

        private void OnEnable()
        {
            if (Session != null)
            {
                Session.Economy.Changed += RefreshCounters;
                Session.Upgrades.Changed += RefreshCounters;
            }
            if (SellBox != null) SellBox.Sold += OnSold;
            RefreshCounters();
        }

        private void OnDisable()
        {
            if (Session != null)
            {
                Session.Economy.Changed -= RefreshCounters;
                Session.Upgrades.Changed -= RefreshCounters;
            }
            if (SellBox != null) SellBox.Sold -= OnSold;
            WatchCarrier(null);
        }

        private void WatchCarrier(ICarrier carrier)
        {
            if (ReferenceEquals(_shownCarrier, carrier)) return;
            if (_shownCarrier != null) _shownCarrier.Changed -= RefreshCarrier;
            _shownCarrier = carrier;
            if (_shownCarrier != null) _shownCarrier.Changed += RefreshCarrier;
            if (CarrierText != null) CarrierText.gameObject.SetActive(_shownCarrier != null);
            RefreshCarrier();
        }

        private void RefreshCarrier()
        {
            if (_shownCarrier == null || CarrierText == null) return;
            CarrierText.text = _shownCarrier.Label + ": " + NumberFormat.Grouped(_shownCarrier.Count) + " / " + NumberFormat.Grouped(_shownCarrier.Capacity);
        }

        private void RefreshCounters()
        {
            if (Session == null) return;
            var eco = Session.Economy;
            if (MoneyText != null)
                MoneyText.text = NumberFormat.Money(eco.Money) + "   <size=60%>(muz başı " + NumberFormat.Money(Session.CurrentBananaValue) + ")</size>";
            if (PileText != null) PileText.text = "Yığında kalan: " + NumberFormat.Grouped(eco.PileRemaining);
            if (SoldText != null) SoldText.text = "Satılan: " + NumberFormat.Grouped(eco.BananasSold);
        }

        private void OnSold(long count, Vector3 position)
        {
            if (Session == null || SaleText == null) return;
            if (Time.time - _saleTime > SaleFadeTime) _recentSale = 0;
            _recentSale += count * Session.CurrentBananaValue;
            _saleTime = Time.time;
            SaleText.text = "+" + NumberFormat.Money(_recentSale);
        }

        private void Update()
        {
            if (Hands != null)
            {
                string prompt = Hands.CurrentPrompt;
                if (!ReferenceEquals(prompt, _lastPrompt) && PromptText != null)
                {
                    _lastPrompt = prompt;
                    PromptText.text = prompt;
                }
                bool charging = Hands.IsCharging;
                if (ChargeRoot != null && ChargeRoot.activeSelf != charging) ChargeRoot.SetActive(charging);
                if (charging && ChargeFill != null) ChargeFill.fillAmount = Hands.Charge01;
                var carrier = Hands.HeldCarrier;
                if (!ReferenceEquals(carrier, _shownCarrier)) WatchCarrier(carrier);
            }

            if (SaleText != null)
            {
                float a = 1f - Mathf.Clamp01((Time.time - _saleTime) / SaleFadeTime);
                if (!Mathf.Approximately(SaleText.alpha, a)) SaleText.alpha = a;
            }
        }
    }
}
