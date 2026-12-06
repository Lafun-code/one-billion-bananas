using UnityEngine;
using UnityEngine.InputSystem;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Editor / development-build shortcuts for testing: F6 = next pile stage (sells from the pile
    /// without money via <see cref="GameSession.RequestDebugNextPileStage"/>), F7 = camera juice on/off.
    /// </summary>
    public sealed class DebugKeys : MonoBehaviour
    {
        public GameSession Session;
        public CameraJuice CameraJuice;

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f6Key.wasPressedThisFrame && Session != null) Session.RequestDebugNextPileStage();
            if (kb.f7Key.wasPressedThisFrame && CameraJuice != null)
                CameraJuice.SetEnabled(!(CameraJuice.ShakeEnabled || CameraJuice.FovPunchEnabled));
#endif
        }
    }
}
