using System.Collections;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    /// <summary>Measures frame time of the real beach scene with and without the instanced pile (logged).</summary>
    public class PilePerformanceTests
    {
        private static IEnumerator Measure(int frames, float[] result)
        {
            for (int i = 0; i < 30; i++) yield return null; // warm-up
            float sum = 0f, worst = 0f;
            for (int i = 0; i < frames; i++)
            {
                yield return null;
                float dt = Time.unscaledDeltaTime;
                sum += dt;
                if (dt > worst) worst = dt;
            }
            result[0] = sum / frames * 1000f;
            result[1] = worst * 1000f;
        }

        [UnityTest]
        [Category("Perf")]
        public IEnumerator BeachScene_FrameTime_WithInstancedPile()
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Beach_Prototype");
            var visual = Object.FindAnyObjectByType<BananaPileVisual>();
            Assert.IsNotNull(visual);
            // Let the far banana layer finish generating (startup work, not steady-state frame time).
            for (int i = 0; i < 2000 && visual.FarDirtyTiles > 0; i++) yield return null;

            var with = new float[2];
            yield return Measure(240, with);

            // Worst case: standing on the mountain flank, near bananas fill the view, the summit and skin beyond.
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var onMountain = new float[2];
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                cc.enabled = false;
                var pos = visual.transform.position + new Vector3(-6f, 0f, -40f);
                pos.y = visual.SurfaceHeight(pos) + 0.1f;
                player.transform.position = pos;
                cc.enabled = true;
                player.SetLook(20f, -8f);
                yield return Measure(240, onMountain);
            }
            int near = visual.InstanceCount, far = visual.FarInstanceCount;
            visual.enabled = false;
            var without = new float[2];
            yield return Measure(240, without);
            visual.enabled = true;

            Debug.Log($"[Perf] Beach_Prototype {Screen.width}x{Screen.height}: at spawn avg {with[0]:F2} ms (worst {with[1]:F2}) | " +
                      $"on the mountain ({near} near + {far} far instances) avg {onMountain[0]:F2} ms (worst {onMountain[1]:F2}) | " +
                      $"without pile avg {without[0]:F2} ms (worst {without[1]:F2})");
            Assert.Less(with[0], 50f, "average frame time with the pile");
            Assert.Less(onMountain[0], 50f, "average frame time standing on the mountain");
        }
    }
}
