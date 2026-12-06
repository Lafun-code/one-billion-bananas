using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Irregular heap shape shared by the instanced banana shell, the core dome mesh and its collider.
    /// The base is a half-ellipsoid (radius R, height H); a direction d on the unit upper hemisphere maps to
    /// <c>(d.x·R, d.y·H, d.z·R) · (1 + Offset(d))</c>. Offset is a sum of seeded Gaussian lobes (mounds and dents)
    /// plus a low-frequency wobble around the base, so the pile reads as dumped bananas, not a smooth dome.
    /// Deterministic for a given seed; the same multiplier at any stage scale.
    /// </summary>
    public sealed class PileShape
    {
        private readonly Vector3[] _centres;
        private readonly float[] _amps;
        private readonly float[] _sharp;
        private readonly float _wobble;
        private readonly float _phase1, _phase2;

        /// <summary>How much the mid-height of the heap is pulled in (0 = ellipsoid).</summary>
        public const float ShoulderTaper = 0.2f;

        public PileShape(int seed, float amount, int lobes = 18)
        {
            var rng = new System.Random(seed);
            lobes = Mathf.Max(0, lobes);
            _centres = new Vector3[lobes];
            _amps = new float[lobes];
            _sharp = new float[lobes];
            for (int i = 0; i < lobes; i++)
            {
                // Mostly on the sides/shoulders, where an ellipsoid looks most artificial.
                float y = Mathf.Lerp(0.05f, 0.95f, (float)rng.NextDouble());
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt(1f - y * y);
                _centres[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                // The first few are peaks on the crown: a heap has summits and ridges, not a flat cap.
                if (i < 3) { y = Mathf.Lerp(0.72f, 0.92f, (float)rng.NextDouble()); r = Mathf.Sqrt(1f - y * y);
                             _centres[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
                bool dent = i >= 3 && rng.NextDouble() < 0.35;
                _amps[i] = amount * Mathf.Lerp(0.45f, 1f, (float)rng.NextDouble()) * (dent ? -0.7f : 1f) * (i < 3 ? 0.8f : 1f);
                _sharp[i] = i < 3 ? Mathf.Lerp(18f, 34f, (float)rng.NextDouble())
                                  : Mathf.Lerp(5f, 30f, (float)rng.NextDouble()); // bigger = narrower lobe
            }
            _wobble = amount * 0.5f;
            _phase1 = (float)rng.NextDouble() * Mathf.PI * 2f;
            _phase2 = (float)rng.NextDouble() * Mathf.PI * 2f;
        }

        /// <summary>Radial multiplier minus one for unit direction <paramref name="d"/> (d.y ≥ 0).</summary>
        public float Offset(Vector3 d)
        {
            float n = 0f;
            for (int i = 0; i < _centres.Length; i++)
            {
                float c = Vector3.Dot(d, _centres[i]);
                n += _amps[i] * Mathf.Exp((c - 1f) * _sharp[i]);
            }
            // Uneven footprint: strongest at the base, fading toward the top.
            float az = Mathf.Atan2(d.z, d.x);
            float side = 1f - Mathf.Clamp01(d.y);
            n += _wobble * side * (0.6f * Mathf.Sin(2f * az + _phase1) + 0.4f * Mathf.Sin(5f * az + _phase2));
            // Shave the shoulders: sloped, cone-like flanks (angle of repose) instead of the ellipsoid's steep walls.
            float y = Mathf.Clamp01(d.y);
            n -= ShoulderTaper * 4f * y * (1f - y);
            return Mathf.Max(-0.4f, n);
        }

        /// <summary>Surface point for direction d of a heap with radius R and height H (pile-local space).</summary>
        public Vector3 Point(Vector3 d, float R, float H)
        {
            float k = 1f + Offset(d);
            return new Vector3(d.x * R * k, d.y * H * k, d.z * R * k);
        }

        /// <summary>Outward surface normal at direction d (numerical).</summary>
        public Vector3 Normal(Vector3 d, float R, float H)
        {
            Vector3 t1 = Vector3.Cross(d, Mathf.Abs(d.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            Vector3 t2 = Vector3.Cross(d, t1);
            const float e = 0.004f;
            Vector3 a = Point((d + t1 * e).normalized, R, H) - Point((d - t1 * e).normalized, R, H);
            Vector3 b = Point((d + t2 * e).normalized, R, H) - Point((d - t2 * e).normalized, R, H);
            Vector3 n = Vector3.Cross(a, b).normalized;
            Vector3 fallback = new Vector3(d.x / R, d.y / H, d.z / R);
            return Vector3.Dot(n, fallback) < 0f ? -n : n;
        }
    }
}
