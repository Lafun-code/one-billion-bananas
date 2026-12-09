using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// The mountain heap as a square height grid in pile-local metres (x, z ∈ [-Extent, Extent]):
    /// base heights from <see cref="PileShape.MountainHeight"/> minus a dig field. Digging (taking bananas) removes a
    /// small Gaussian volume, so a spot dug many times becomes a crater in the skin mesh, collider and banana layers.
    /// The grid size is a whole number of <see cref="ChunkSteps"/>-step chunks (skin/collider meshes).
    /// </summary>
    public sealed class PileHeightField
    {
        public const int ChunkSteps = 32;

        public readonly float Step;
        /// <summary>Vertices per side.</summary>
        public readonly int Size;
        public readonly float Extent;
        public readonly int Chunks;
        public readonly float Peak;
        /// <summary>Largest horizontal distance from the centre with height &gt; 0.</summary>
        public readonly float FootRadius;

        private readonly float[] _base;
        private readonly float[] _dig;
        private float _digVolume;

        /// <summary>Bumped on every dig.</summary>
        public int Version { get; private set; }

        public float DugVolume => _digVolume;

        public PileHeightField(PileShape shape, float radius, float height, float step)
        {
            Step = Mathf.Max(0.05f, step);
            float extent = radius * shape.MaxFootprint + Step * 2f;
            Chunks = Mathf.Max(1, Mathf.CeilToInt(2f * extent / (Step * ChunkSteps)));
            Size = Chunks * ChunkSteps + 1;
            Extent = (Size - 1) * Step * 0.5f;
            _base = new float[Size * Size];
            _dig = new float[Size * Size];
            float invR = 1f / Mathf.Max(0.01f, radius);
            float peak = 0f, foot = 0f;
            for (int j = 0; j < Size; j++)
            {
                float z = -Extent + j * Step;
                for (int i = 0; i < Size; i++)
                {
                    float x = -Extent + i * Step;
                    float h = height * shape.MountainHeight(x * invR, z * invR);
                    _base[j * Size + i] = h;
                    if (h > peak) peak = h;
                    if (h > 0f) foot = Mathf.Max(foot, Mathf.Sqrt(x * x + z * z));
                }
            }
            Peak = peak;
            FootRadius = foot;
        }

        public float VertexHeight(int i, int j)
        {
            int k = j * Size + i;
            return _base[k] - _dig[k];
        }

        public float VertexBase(int i, int j) => _base[j * Size + i];

        public float VertexX(int i) => -Extent + i * Step;

        /// <summary>Current (dug) surface height at pile-local (x, z); 0 outside the grid.</summary>
        public float Height(float x, float z) => Sample(x, z, true);

        /// <summary>Undug surface height at pile-local (x, z).</summary>
        public float BaseHeight(float x, float z) => Sample(x, z, false);

        private float Sample(float x, float z, bool dug)
        {
            float fx = (x + Extent) / Step, fz = (z + Extent) / Step;
            if (fx < 0f || fz < 0f || fx > Size - 1 || fz > Size - 1) return 0f;
            int i = Mathf.Min((int)fx, Size - 2), j = Mathf.Min((int)fz, Size - 2);
            float tx = fx - i, tz = fz - j;
            int k = j * Size + i;
            float a = _base[k], b = _base[k + 1], c = _base[k + Size], d = _base[k + Size + 1];
            if (dug)
            {
                a -= _dig[k]; b -= _dig[k + 1]; c -= _dig[k + Size]; d -= _dig[k + Size + 1];
            }
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
        }

        /// <summary>Upward unit normal of the current surface at pile-local (x, z).</summary>
        public Vector3 Normal(float x, float z)
        {
            float e = Step;
            float dx = Height(x + e, z) - Height(x - e, z);
            float dz = Height(x, z + e) - Height(x, z - e);
            return new Vector3(-dx, 2f * e, -dz).normalized;
        }

        /// <summary>Normal at grid vertex (i, j) of the current surface.</summary>
        public Vector3 VertexNormal(int i, int j)
        {
            int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(Size - 1, i + 1);
            int j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(Size - 1, j + 1);
            float dx = (VertexHeight(i1, j) - VertexHeight(i0, j)) / ((i1 - i0) * Step);
            float dz = (VertexHeight(i, j1) - VertexHeight(i, j0)) / ((j1 - j0) * Step);
            return new Vector3(-dx, 1f, -dz).normalized;
        }

        /// <summary>
        /// Removes <paramref name="volume"/> m³ as a Gaussian (σ = <paramref name="sigma"/>) centred at pile-local
        /// (x, z), never below the ground. Returns the touched vertex range (xMin, zMin, xMax, zMax inclusive), or
        /// false when nothing changed.
        /// </summary>
        public bool Dig(float x, float z, float volume, float sigma, out RectInt touched)
        {
            touched = default;
            sigma = Mathf.Max(Step * 0.5f, sigma);
            float amp = volume / (2f * Mathf.PI * sigma * sigma);
            float reach = sigma * 3f;
            int i0 = Mathf.Max(0, Mathf.FloorToInt((x - reach + Extent) / Step));
            int i1 = Mathf.Min(Size - 1, Mathf.CeilToInt((x + reach + Extent) / Step));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((z - reach + Extent) / Step));
            int j1 = Mathf.Min(Size - 1, Mathf.CeilToInt((z + reach + Extent) / Step));
            if (i0 > i1 || j0 > j1) return false;
            float inv2s2 = 1f / (2f * sigma * sigma);
            float removed = 0f;
            for (int j = j0; j <= j1; j++)
            {
                float dz = -Extent + j * Step - z;
                for (int i = i0; i <= i1; i++)
                {
                    float dx = -Extent + i * Step - x;
                    int k = j * Size + i;
                    float room = _base[k] - _dig[k];
                    if (room <= 0f) continue;
                    float cut = Mathf.Min(room, amp * Mathf.Exp(-(dx * dx + dz * dz) * inv2s2));
                    _dig[k] += cut;
                    removed += cut;
                }
            }
            if (removed <= 0f) return false;
            _digVolume += removed * Step * Step;
            touched = new RectInt(i0, j0, i1 - i0, j1 - j0);
            Version++;
            return true;
        }
    }
}
