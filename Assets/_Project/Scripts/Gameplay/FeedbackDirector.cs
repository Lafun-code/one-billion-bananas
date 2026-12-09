using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Maps gameplay events to proportional feedback bundles (game-feel tiers): sound, camera shake,
    /// FOV punch, confetti. Listens only — never changes game state. Every reference is optional.
    /// </summary>
    public sealed class FeedbackDirector : MonoBehaviour
    {
        public GameSession Session;
        public PlayerHands Hands;
        public SellBox SellBox;
        public BananaPileStager Stager;
        public CameraJuice CameraJuice;
        public ConfettiBurst Confetti;
        public GameAudio Audio;

        [Header("Sell")]
        [Tooltip("Sales at least this big use the bulk (medium) tier.")]
        public long BulkSellThreshold = 10;
        [Tooltip("Sales closer than this (s) build a combo that raises the pitch.")]
        public float ComboWindow = 0.6f;
        public int MaxComboSteps = 8;
        public float MinCoinInterval = 0.09f;

        private float _lastSellTime = -10f;
        private float _lastCoinTime = -10f;
        private int _combo;

        /// <summary>Consecutive quick sales (0 = first); drives the rising pitch.</summary>
        public int Combo => _combo;

        private void OnEnable()
        {
            if (Session != null) Session.PileStageReached += OnStageReached;
            if (Hands != null)
            {
                Hands.Grabbed += OnGrabbed;
                Hands.Thrown += OnThrown;
            }
            if (SellBox != null) SellBox.Sold += OnSold;
        }

        private void OnDisable()
        {
            if (Session != null) Session.PileStageReached -= OnStageReached;
            if (Hands != null)
            {
                Hands.Grabbed -= OnGrabbed;
                Hands.Thrown -= OnThrown;
            }
            if (SellBox != null) SellBox.Sold -= OnSold;
        }

        private void OnGrabbed(int count)
        {
            if (Audio != null)
                Audio.Play2D(Audio.Grab, count > 1 ? 0.9f : 0.7f, Random.Range(0.94f, 1.1f) * (count > 20 ? 0.85f : 1f));
        }

        private void OnThrown(int count, float charge)
        {
            if (Audio != null) Audio.Play2D(Audio.Throw, 0.5f + 0.5f * charge, 0.9f + 0.35f * charge);
            if (CameraJuice != null)
            {
                CameraJuice.PunchFov(1.5f + 4f * charge);
                CameraJuice.AddTrauma(0.04f + 0.12f * charge);
            }
        }

        private void OnSold(long count, Vector3 position)
        {
            float now = Time.unscaledTime;
            _combo = now - _lastSellTime <= ComboWindow ? Mathf.Min(_combo + 1, MaxComboSteps) : 0;
            _lastSellTime = now;
            bool bulk = count >= BulkSellThreshold;
            float semitone = Mathf.Pow(2f, _combo / 12f);

            if (Audio != null)
            {
                Audio.PlayAt(Audio.Sell, position, bulk ? 1f : 0.75f, (bulk ? 0.8f : 1f) * semitone);
                if (bulk || now - _lastCoinTime >= MinCoinInterval)
                {
                    _lastCoinTime = now;
                    Audio.Play2D(Audio.Coin, bulk ? 0.9f : 0.5f, bulk ? 0.9f : semitone);
                }
            }
            if (CameraJuice != null) CameraJuice.AddTrauma(bulk ? 0.3f : 0.07f);
        }

        private void OnStageReached(int stage)
        {
            if (Audio != null) Audio.Play2D(Audio.StageUp, 1f);
            if (CameraJuice != null)
            {
                CameraJuice.AddTrauma(stage >= PileStages.LastBanana ? 0.45f : 0.6f);
                CameraJuice.PunchFov(6f);
            }
            if (Confetti != null && Stager != null)
                Confetti.Play(Stager.TopPosition + Vector3.up * 0.5f, Stager.transform.position, Stager.CurrentRadius);
        }
    }
}
