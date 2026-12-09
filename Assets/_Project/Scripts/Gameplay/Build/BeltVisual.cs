using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Runs a Cartoon 3D Factory belt piece's "run_loop" clip (made for 1 m/s). Every belt samples the same global
    /// phase (<see cref="BuildGrid.BeltPhase"/>, metres run at the current belt speed), so a row of pieces reads as
    /// one continuous belt and speeds up with the belt speed upgrade. No Animator controller needed.
    /// </summary>
    public sealed class BeltVisual : MonoBehaviour
    {
        /// <summary>Belt surface height of the pack's pieces.</summary>
        public const float SurfaceHeight = 0.45f;

        public AnimationClip RunClip;
        [Tooltip("Object the clip's paths are relative to (the imported model root).")]
        public GameObject ClipRoot;
        public bool Running = true;

        private void OnEnable()
        {
            var anim = ClipRoot != null ? ClipRoot.GetComponent<Animator>() : null;
            if (anim != null) anim.enabled = false; // the clip is sampled by hand
        }

        private void Update()
        {
            if (!Running || RunClip == null || ClipRoot == null) return;
            float len = Mathf.Max(0.01f, RunClip.length);
            // At 1 m/s one clip second is one metre of belt: sample at (metres run) so it follows the belt speed.
            RunClip.SampleAnimation(ClipRoot, BuildGrid.BeltPhase % len);
        }
    }
}
