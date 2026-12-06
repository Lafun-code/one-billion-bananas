using BillionBananas.Core;
using BillionBananas.Gameplay;
using TMPro;
using UnityEngine;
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
        public TMP_Text BucketText;
        public Image ChargeFill;
        public GameObject ChargeRoot;
        public float SaleFadeTime = 1.2f;

        private string _lastPrompt;
        private double _recentSale;
        private float _saleTime = -10f;
        private Bucket _shownBucket;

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
            WatchBucket(null);
        }

        private void WatchBucket(Bucket bucket)
        {
            if (_shownBucket == bucket) return;
            if (_shownBucket != null) _shownBucket.Changed -= RefreshBucket;
            _shownBucket = bucket;
            if (_shownBucket != null) _shownBucket.Changed += RefreshBucket;
            if (BucketText != null) BucketText.gameObject.SetActive(_shownBucket != null);
            RefreshBucket();
        }

        private void RefreshBucket()
        {
            if (_shownBucket == null || BucketText == null) return;
            BucketText.text = "Kova: " + NumberFormat.Grouped(_shownBucket.Count) + " / " + NumberFormat.Grouped(_shownBucket.Capacity);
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
                if (Hands.HeldBucket != _shownBucket) WatchBucket(Hands.HeldBucket);
            }

            if (SaleText != null)
            {
                float a = 1f - Mathf.Clamp01((Time.time - _saleTime) / SaleFadeTime);
                if (!Mathf.Approximately(SaleText.alpha, a)) SaleText.alpha = a;
            }
        }
    }
}
