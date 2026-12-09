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

        /// <summary>Sum of the mound/dent lobes only (no footprint wobble, no shoulder shaving).</summary>
        public float Lobes(Vector3 d)
        {
            float n = 0f;
            for (int i = 0; i < _centres.Length; i++)
                n += _amps[i] * Mathf.Exp((Vector3.Dot(d, _centres[i]) - 1f) * _sharp[i]);
            return n;
        }

        /// <summary>Exponents of the mountain profile (1 - t^A)^B: rounded summit, steepest mid-flank, concave foot.</summary>
        public const float ProfileA = 1.3f, ProfileB = 1.3f;
        /// <summary>Strength of the small ridges/gullies on the flanks (fraction of the height).</summary>
        public const float RidgeAmount = 0.06f;

        /// <summary>Largest footprint radius relative to R (bounds for the height field).</summary>
        public float MaxFootprint => 1f + Mathf.Abs(_wobble) * 1.05f + MaxLobe * 0.5f + 0.02f;

        private float MaxLobe
        {
            get
            {
                float m = 0f;
                foreach (var a in _amps) m += Mathf.Max(0f, a);
                return m;
            }
        }

        /// <summary>Footprint radius (relative to R) toward the horizontal unit direction <paramref name="rim"/>.</summary>
        public float Footprint(Vector3 rim)
        {
            float az = Mathf.Atan2(rim.z, rim.x);
            float n = _wobble * (0.6f * Mathf.Sin(2f * az + _phase1) + 0.4f * Mathf.Sin(5f * az + _phase2));
            n += 0.5f * Lobes(new Vector3(rim.x, 0.05f, rim.z).normalized);
            return Mathf.Max(0.6f, 1f + n);
        }

        /// <summary>
        /// Mountain-scale heap as a height field (2026-12 "dağ" rework): height / H at pile-local (x, z) / R.
        /// A cone-like profile (no overhangs, climbable flanks) with the seeded lobes as summits and dents, an uneven
        /// footprint and small ridges. 0 outside the footprint; smooth (→ 0 with zero slope) at the foot.
        /// </summary>
        public float MountainHeight(float ux, float uz)
        {
            float rho = Mathf.Sqrt(ux * ux + uz * uz);
            Vector3 rim = rho > 1e-5f ? new Vector3(ux / rho, 0f, uz / rho) : Vector3.right;
            float t = rho / Footprint(rim);
            if (t >= 1f) return 0f;
            float profile = Mathf.Pow(1f - Mathf.Pow(t, ProfileA), ProfileB);
            var d = new Vector3(ux, profile, uz).normalized;
            float lobes = Mathf.Max(-0.4f, Lobes(d));
            float ridge = Mathf.PerlinNoise(ux * 4.3f + _phase1 * 3f, uz * 4.3f + _phase2 * 3f) - 0.5f;
            ridge += 0.5f * (Mathf.PerlinNoise(ux * 11f + 17.1f, uz * 11f + 5.3f) - 0.5f);
            // Clumps (slumped heaps of a few metres) so the flanks are lumpy, not a smooth dune.
            float clump = 0.25f * (Mathf.PerlinNoise(ux * 26f + 3.7f, uz * 26f + 41.2f) - 0.5f)
                        + 0.12f * (Mathf.PerlinNoise(ux * 55f + 71.3f, uz * 55f + 9.9f) - 0.5f);
            float fade = Mathf.Sqrt(profile) * (1f - t);
            return Mathf.Max(0f, profile * (1f + lobes) + RidgeAmount * (ridge + clump) * fade);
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
