using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Visual side of one automation facility: shows the facility once its upgrade is bought, feeds its banana
    /// streams with the current rate and animates moving parts (belt rollers, cannon recoil, pipe pulse).
    /// Reads rates from <see cref="AutomationDriver"/>; never changes game state.
    /// </summary>
    public sealed class AutomationFacility : MonoBehaviour
    {
        public AutomationDriver Driver;
        public Facility Kind;
        [Tooltip("Hidden until the facility has a rate > 0.")]
        public GameObject Visual;
        public BananaFlowVisual[] Flows = new BananaFlowVisual[0];
        public MonkeyWorkerCrew Crew;

        [Header("Motion")]
        [Tooltip("Rotated around local X (belt rollers, cogs).")]
        public Transform[] Spinners = new Transform[0];
        public float SpinDegreesPerSecond = 360f;
        [Tooltip("Kicked back along local -Z on every shot (cannon barrel).")]
        public Transform Recoil;
        public float RecoilDistance = 0.35f;
        public float ShotsPerSecond = 3f;
        [Tooltip("Scaled in and out with the flow (pipe bulge).")]
        public Transform Pulse;
        public float PulseAmount = 0.06f;
        [Tooltip("Optional dust/smoke puff per cannon shot.")]
        public ParticleSystem ShotPuff;

        private double _rate;
        private Vector3 _recoilRest;
        private Vector3 _pulseRest;
        private float _shotClock;

        public double Rate => _rate;
        public bool IsBuilt => Visual == null || Visual.activeSelf;

        private void Awake()
        {
            if (Recoil != null) _recoilRest = Recoil.localPosition;
            if (Pulse != null) _pulseRest = Pulse.localScale;
        }

        private void OnEnable()
        {
            if (Driver != null) Driver.RatesChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (Driver != null) Driver.RatesChanged -= Refresh;
        }

        public void Refresh()
        {
            _rate = Driver != null ? Driver.Rate(Kind) : 0;
            if (Visual != null && Visual.activeSelf != _rate > 0) Visual.SetActive(_rate > 0);
            foreach (var f in Flows) if (f != null) f.SetRate(_rate);
            if (Crew != null) Crew.SetRate(_rate);
        }

        private void Update()
        {
            if (_rate <= 0) return;
            float dt = Time.deltaTime;
            foreach (var s in Spinners) if (s != null) s.Rotate(SpinDegreesPerSecond * dt, 0f, 0f, Space.Self);

            if (Recoil != null)
            {
                _shotClock += dt * ShotsPerSecond;
                if (_shotClock >= 1f)
                {
                    _shotClock -= Mathf.Floor(_shotClock);
                    if (ShotPuff != null) ShotPuff.Emit(6);
                }
                float k = 1f - _shotClock; // snaps back after each shot
                Recoil.localPosition = _recoilRest - Vector3.forward * (RecoilDistance * k * k * k);
            }

            if (Pulse != null)
            {
                float p = 1f + Mathf.Sin(Time.time * 6f) * PulseAmount;
                Pulse.localScale = new Vector3(_pulseRest.x * p, _pulseRest.y, _pulseRest.z * p);
            }
        }
    }
}
