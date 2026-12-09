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
        [Tooltip("Optional: its prompt replaces the hands' prompt while build mode is on.")]
        public BuildMode Build;
        public SellBox SellBox;
        [Tooltip("Optional: shows the belts' delivery rate next to the pit counter.")]
        public BuildGrid Grid;
        public TMP_Text MoneyText;
        public TMP_Text PileText;
        public TMP_Text SoldText;
        public TMP_Text PromptText;
        public TMP_Text SaleText;
        [FormerlySerializedAs("BucketText")] public TMP_Text CarrierText;
        public Image ChargeFill;
        public GameObject ChargeRoot;
        public float SaleFadeTime = 1.2f;
        [Tooltip("Big banner shown when the pile reaches a new stage.")]
        public TMP_Text StageText;
        public float StageBannerTime = 3.2f;
        [Tooltip("Counter pop on a sale: peak scale and duration.")]
        public float CounterPopScale = 1.18f;
        public float CounterPopTime = 0.22f;

        private string _lastPrompt;
        private double _recentSale;
        private float _saleTime = -10f;
        private ICarrier _shownCarrier;
        private float _popAge = 10f;
        private float _stageAge = 100f;

        private void OnEnable()
        {
            if (Session != null)
            {
                Session.Economy.Changed += RefreshCounters;
                Session.Upgrades.Changed += RefreshCounters;
                Session.PileStageReached += OnStageReached;
            }
            if (SellBox != null) SellBox.Sold += OnSold;
            if (StageText != null) StageText.gameObject.SetActive(false);
            RefreshCounters();
        }

        private void OnDisable()
        {
            if (Session != null)
            {
                Session.Economy.Changed -= RefreshCounters;
                Session.Upgrades.Changed -= RefreshCounters;
                Session.PileStageReached -= OnStageReached;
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
            if (PileText != null)
                PileText.text = "Yığında kalan: " + NumberFormat.Grouped(eco.PileRemaining)
                                + "   <size=70%>(aşama " + PileStages.Label(Session.PileStage) + ")</size>";
            if (SoldText != null)
            {
                double rate = Grid != null ? Grid.DeliveredRate : 0;
                SoldText.text = "Çukura atılan: " + NumberFormat.Grouped(eco.BananasSold)
                                + (rate > 0 ? "   <size=70%><color=#9BE08A>bantlar +" + NumberFormat.Rate(rate) + "</color></size>" : "");
            }
        }

        private void OnSold(long count, Vector3 position)
        {
            if (Session == null || SaleText == null) return;
            if (Time.time - _saleTime > SaleFadeTime) _recentSale = 0;
            _recentSale += count * Session.CurrentBananaValue;
            _saleTime = Time.time;
            SaleText.text = "+" + NumberFormat.Money(_recentSale);
            _popAge = 0f;
        }

        private void OnStageReached(int stage)
        {
            if (StageText == null) return;
            StageText.text = stage switch
            {
                PileStages.LastBanana => "Son muz kaldı!",
                PileStages.Empty => "Yığın bitti!",
                _ => "Yığın küçüldü: " + PileStages.Label(stage) + " kaldı!",
            };
            StageText.gameObject.SetActive(true);
            _stageAge = 0f;
        }

        private void Update()
        {
            if (Hands != null)
            {
                string prompt = Build != null && Build.IsActive ? Build.CurrentPrompt : Hands.CurrentPrompt;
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

            float dt = Time.unscaledDeltaTime;
            if (_popAge < CounterPopTime && MoneyText != null)
            {
                _popAge += dt;
                float k = Mathf.Clamp01(_popAge / CounterPopTime);
                float s = 1f + (CounterPopScale - 1f) * Mathf.Sin(k * Mathf.PI) * (1f - 0.3f * k);
                MoneyText.rectTransform.localScale = k >= 1f ? Vector3.one : new Vector3(s, s, 1f);
            }

            if (_stageAge < StageBannerTime && StageText != null)
            {
                _stageAge += dt;
                float pop = BananaPileStager.EaseOutBack(Mathf.Clamp01(_stageAge / 0.35f));
                StageText.rectTransform.localScale = new Vector3(pop, pop, 1f);
                float fadeStart = StageBannerTime - 0.6f;
                StageText.alpha = _stageAge < fadeStart ? 1f : Mathf.Clamp01((StageBannerTime - _stageAge) / 0.6f);
                if (_stageAge >= StageBannerTime) StageText.gameObject.SetActive(false);
            }

            if (SaleText != null)
            {
                float a = 1f - Mathf.Clamp01((Time.time - _saleTime) / SaleFadeTime);
                if (!Mathf.Approximately(SaleText.alpha, a)) SaleText.alpha = a;
            }
        }
    }
}
