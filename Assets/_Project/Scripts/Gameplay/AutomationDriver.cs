using System;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Runs the automation tick (tiers 5–8): a fixed-step <see cref="AutomationTicker"/> turns facility rates into
    /// GameSession.RequestAutoMove calls. Only the authority ticks (single player: always; online: the host) —
    /// clients just read rates for visuals. Visuals listen to <see cref="Moved"/> / <see cref="RatesChanged"/>.
    /// </summary>
    public sealed class AutomationDriver : MonoBehaviour
    {
        public GameSession Session;
        [Tooltip("False on network clients: they show visuals from rates but never move bananas.")]
        public bool IsAuthority = true;

        private readonly AutomationTicker _ticker = new AutomationTicker();
        private readonly double[] _rates = new double[Automation.FacilityCount];
        private Action<Facility, long> _emit;

        /// <summary>(facility, bananas actually moved) per fixed step.</summary>
        public event Action<Facility, long> Moved;
        public event Action RatesChanged;

        public double Rate(Facility f) => _rates[(int)f];

        public double TotalRate
        {
            get
            {
                double s = 0;
                foreach (double r in _rates) s += r;
                return s;
            }
        }

        private void Awake() => _emit = Emit;

        private void OnEnable()
        {
            if (Session != null) Session.Upgrades.Changed += RefreshRates;
            RefreshRates();
        }

        private void OnDisable()
        {
            if (Session != null) Session.Upgrades.Changed -= RefreshRates;
        }

        public void RefreshRates()
        {
            if (Session == null) return;
            for (int i = 0; i < _rates.Length; i++) _rates[i] = Session.AutomationRate((Facility)i);
            RatesChanged?.Invoke();
        }

        private void Update()
        {
            if (!IsAuthority || Session == null) return;
            Tick(Time.deltaTime);
        }

        /// <summary>Advances the automation clock (public for tests).</summary>
        public void Tick(double dt) => _ticker.Advance(dt, _rates, _emit);

        private void Emit(Facility f, long count)
        {
            long moved = Session.RequestAutoMove(count);
            if (moved > 0) Moved?.Invoke(f, moved);
        }
    }
}
