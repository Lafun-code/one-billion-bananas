using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Visual-only camera feedback (game-feel skill): trauma-based shake (shake = trauma², summed sines,
    /// decays in real time) and an eased FOV punch. Writes the camera's LOCAL offset under its pivot, so
    /// aim and movement are untouched. Both effects can be switched off (Art Design §11: kapatılabilir).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraJuice : MonoBehaviour
    {
        public bool ShakeEnabled = true;
        public bool FovPunchEnabled = true;
        [Range(0f, 1f)] public float ShakeStrength = 0.8f;
        [Tooltip("Trauma lost per real second.")]
        public float Decay = 1.4f;
        public float MaxOffset = 0.06f;
        [Tooltip("Max pitch/yaw/roll in degrees at full trauma.")]
        public Vector3 MaxAngles = new Vector3(1.2f, 1.2f, 2.2f);
        public float FovReturnTime = 0.3f;

        private Camera _cam;
        private Vector3 _restPos;
        private Quaternion _restRot;
        private float _restFov;
        private float _trauma;
        private float _t;
        private float _fovKick;
        private float _fovAge = 1f;

        public float Trauma => _trauma;
        public float FovOffset => _cam != null ? _cam.fieldOfView - _restFov : 0f;
        public bool AtRest => _trauma <= 0f && _fovAge >= 1f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _restPos = transform.localPosition;
            _restRot = transform.localRotation;
            _restFov = _cam.fieldOfView;
        }

        /// <summary>Adds trauma (0..1); hits add up, they do not reset.</summary>
        public void AddTrauma(float amount)
        {
            if (!ShakeEnabled || amount <= 0f) return;
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        /// <summary>Widens the FOV by <paramref name="degrees"/> and eases it back.</summary>
        public void PunchFov(float degrees)
        {
            if (!FovPunchEnabled || Mathf.Approximately(degrees, 0f)) return;
            float current = _fovAge < 1f ? _fovKick * (1f - Ease(_fovAge)) : 0f;
            _fovKick = Mathf.Max(current, degrees);
            _fovAge = 0f;
        }

        /// <summary>Turns both effects on/off together (debug key F7).</summary>
        public void SetEnabled(bool on)
        {
            ShakeEnabled = on;
            FovPunchEnabled = on;
            if (!on) ResetToRest();
        }

        public void ResetToRest()
        {
            _trauma = 0f;
            _fovAge = 1f;
            transform.localPosition = _restPos;
            transform.localRotation = _restRot;
            if (_cam != null) _cam.fieldOfView = _restFov;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (_trauma > 0f)
            {
                _trauma = Mathf.Max(0f, _trauma - Decay * dt);
                _t += dt * 28f;
                float s = _trauma * _trauma * ShakeStrength;
                Vector3 off = new Vector3(Wave(_t, 0.3f), Wave(_t, 1.7f), 0f) * (MaxOffset * s);
                Vector3 ang = new Vector3(MaxAngles.x * Wave(_t, 2.9f), MaxAngles.y * Wave(_t, 4.1f),
                    MaxAngles.z * Wave(_t, 5.3f)) * s;
                transform.localPosition = _restPos + off;
                transform.localRotation = _restRot * Quaternion.Euler(ang);
                if (_trauma <= 0f)
                {
                    transform.localPosition = _restPos;
                    transform.localRotation = _restRot;
                }
            }

            if (_fovAge < 1f)
            {
                _fovAge = Mathf.Min(1f, _fovAge + dt / Mathf.Max(0.01f, FovReturnTime));
                _cam.fieldOfView = _restFov + _fovKick * (1f - Ease(_fovAge));
                if (_fovAge >= 1f) _cam.fieldOfView = _restFov;
            }
        }

        // Fast rise, eased return: the punch is felt on the frame it happens.
        private static float Ease(float k) => 1f - (1f - k) * (1f - k) * (1f - k);

        // Summed sines at unrelated rates: smooth, never per-frame random buzz.
        private static float Wave(float t, float seed) =>
            0.6f * Mathf.Sin(t * 1.0f + seed) + 0.4f * Mathf.Sin(t * 2.31f + seed * 2f);
    }
}
