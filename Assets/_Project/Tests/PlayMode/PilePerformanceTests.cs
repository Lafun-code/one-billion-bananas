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

            var with = new float[2];
            yield return Measure(240, with);
            visual.enabled = false;
            var without = new float[2];
            yield return Measure(240, without);
            visual.enabled = true;

            Debug.Log($"[Perf] Beach_Prototype {Screen.width}x{Screen.height}: pile {visual.InstanceCount} instances " +
                      $"avg {with[0]:F2} ms (worst {with[1]:F2}) | without pile avg {without[0]:F2} ms (worst {without[1]:F2})");
            Assert.Less(with[0], 50f, "average frame time with the instanced pile");
        }
    }
}
