using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Owns the "upgrade panel open" state. E on the terminal opens it; Tab toggles anywhere;
    /// Esc closes. While open, player movement/look/hands are disabled and the cursor is free.
    /// The UI layer listens to OpenChanged (Gameplay does not reference UI).
    /// </summary>
    public sealed class UpgradeTerminal : MonoBehaviour, IInteractable
    {
        private const string PromptText = "E: Upgrade terminali";

        public InputActionAsset Actions;
        public FirstPersonController Player;
        public PlayerHands Hands;

        private InputAction _toggle, _cancel;

        public bool IsOpen { get; private set; }
        public event Action<bool> OpenChanged;
        public string Prompt => PromptText;

        private void Awake()
        {
            if (Actions != null)
            {
                _toggle = Actions.FindAction("Player/ToggleUpgrades", true);
                _cancel = Actions.FindAction("Player/Cancel", true);
            }
        }

        public void Interact(PlayerHands hands) => SetOpen(true);

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            if (Player != null) Player.SetInputEnabled(!open);
            if (Hands != null) Hands.SetInputEnabled(!open);
            OpenChanged?.Invoke(open);
        }

        private void Update()
        {
            if (_toggle == null) return;
            if (_toggle.WasPressedThisFrame()) SetOpen(!IsOpen);
            else if (IsOpen && _cancel.WasPressedThisFrame()) SetOpen(false);
        }
    }
}
