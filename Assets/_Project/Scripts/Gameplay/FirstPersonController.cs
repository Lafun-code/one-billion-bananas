using BillionBananas.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BillionBananas.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        public InputActionAsset Actions;
        public GameSession Session;
        [Tooltip("Add-mode upgrade; its value is the walk speed (base 5).")]
        public UpgradeDefinition SpeedUpgrade;
        public Transform CameraPivot;
        public float LookSensitivity = 0.1f;
        public float SprintMultiplier = 1.6f;
        public float JumpHeight = 1.1f;
        public float Gravity = -20f;
        public float BaseSpeed = 5f;
        [Tooltip("Velocity change applied to loose rigidbodies the player walks into.")]
        public float PushStrength = 1.5f;

        private CharacterController _cc;
        private InputAction _move, _look, _jump, _sprint;
        private float _pitch;
        private float _verticalVelocity;
        private bool _inputEnabled = true;

        public bool InputEnabled => _inputEnabled;

        /// <summary>Set by tools that slow the player down (e.g. pushing the wheelbarrow).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        public float WalkSpeed =>
            Session != null && SpeedUpgrade != null ? Session.Upgrades.Value(SpeedUpgrade) : BaseSpeed;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (Actions != null)
            {
                _move = Actions.FindAction("Player/Move", true);
                _look = Actions.FindAction("Player/Look", true);
                _jump = Actions.FindAction("Player/Jump", true);
                _sprint = Actions.FindAction("Player/Sprint", true);
            }
        }

        private void OnEnable()
        {
            if (Actions != null) Actions.FindActionMap("Player", true).Enable();
        }

        private void OnDisable()
        {
            if (Actions != null) Actions.FindActionMap("Player", true).Disable();
        }

        private void Start() => SetInputEnabled(true);

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }

        /// <summary>Sets the view directly (cut-scenes, respawn): body yaw in world degrees, camera pitch.</summary>
        public void SetLook(float yaw, float pitch)
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _pitch = Mathf.Clamp(pitch, -85f, 85f);
            if (CameraPivot != null) CameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void Update()
        {
            if (_move == null) return;

            if (_inputEnabled)
            {
                Vector2 look = _look.ReadValue<Vector2>() * LookSensitivity;
                transform.Rotate(0f, look.x, 0f, Space.Self);
                _pitch = Mathf.Clamp(_pitch - look.y, -85f, 85f);
                if (CameraPivot != null) CameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            Vector2 input = _inputEnabled ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            bool sprinting = _inputEnabled && _sprint.IsPressed() && input.y > 0.1f;
            float speed = WalkSpeed * SpeedMultiplier * (sprinting ? SprintMultiplier : 1f);
            Vector3 horizontal = (transform.right * input.x + transform.forward * input.y) * speed;

            if (_cc.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (_inputEnabled && _jump.WasPressedThisFrame())
                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
            }
            _verticalVelocity += Gravity * Time.deltaTime;

            _cc.Move((horizontal + Vector3.up * _verticalVelocity) * Time.deltaTime);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic || hit.moveDirection.y < -0.3f) return;
            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            rb.AddForce(push * PushStrength, ForceMode.VelocityChange);
        }
    }
}
