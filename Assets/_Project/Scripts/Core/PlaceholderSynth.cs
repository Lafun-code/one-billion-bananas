using System;

namespace BillionBananas.Core
{
    /// <summary>
    /// Tiny procedural placeholder sounds (mono float samples in -1..1), used when no AudioClip is
    /// assigned. Deterministic (fixed seeds). Made in code for this project — no third-party audio.
    /// </summary>
    public static class PlaceholderSynth
    {
        public enum Kind { Grab, Throw, Sell, Coin, StageUp, Waves, Mumble, Horn }

        public const int DefaultSampleRate = 44100;

        public static float[] Make(Kind kind, int sampleRate = DefaultSampleRate)
        {
            switch (kind)
            {
                case Kind.Grab: return Grab(sampleRate);
                case Kind.Throw: return Throw(sampleRate);
                case Kind.Sell: return Sell(sampleRate);
                case Kind.Coin: return Coin(sampleRate);
                case Kind.StageUp: return StageUp(sampleRate);
                case Kind.Waves: return Waves(sampleRate);
                case Kind.Mumble: return Mumble(sampleRate);
                case Kind.Horn: return Horn(sampleRate);
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>Squishy pop: fast downward pitch sweep with a soft noise layer.</summary>
        private static float[] Grab(int sr)
        {
            var rng = new Random(11);
            var s = new float[(int)(sr * 0.11f)];
            double phase = 0;
            float lp = 0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = (double)i / s.Length;
                double f = 620 - 380 * t;
                phase += 2 * Math.PI * f / sr;
                lp += 0.25f * ((float)(rng.NextDouble() * 2 - 1) - lp);
                double env = Attack(i, sr, 0.004) * Math.Pow(1 - t, 2.2);
                s[i] = (float)((0.75 * Math.Sin(phase) + 0.35 * lp) * env);
            }
            return Normalize(s, 0.7f);
        }

        /// <summary>Whoosh: low-passed noise whose cutoff and level swell then fall.</summary>
        private static float[] Throw(int sr)
        {
            var rng = new Random(23);
            var s = new float[(int)(sr * 0.28f)];
            float lp1 = 0, lp2 = 0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = (double)i / s.Length;
                double bell = Math.Sin(Math.PI * Math.Pow(t, 0.6));
                float k = (float)(0.04 + 0.22 * bell);
                lp1 += k * ((float)(rng.NextDouble() * 2 - 1) - lp1);
                lp2 += k * (lp1 - lp2);
                s[i] = (float)(lp2 * bell * bell);
            }
            return Normalize(s, 0.55f);
        }

        /// <summary>Wooden "thunk-pop": short upward sine blip with a click.</summary>
        private static float[] Sell(int sr)
        {
            var s = new float[(int)(sr * 0.13f)];
            double phase = 0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = (double)i / s.Length;
                double f = 260 + 260 * Math.Sqrt(t);
                phase += 2 * Math.PI * f / sr;
                double env = Attack(i, sr, 0.002) * Math.Exp(-t * 5.5);
                double click = i < sr * 0.003 ? (1 - i / (sr * 0.003)) * 0.5 : 0;
                s[i] = (float)((Math.Sin(phase) + 0.25 * Math.Sin(phase * 2)) * env + click);
            }
            return Normalize(s, 0.7f);
        }

        /// <summary>Coin "ka-ching": two bright bell tones (E6 then A6).</summary>
        private static float[] Coin(int sr)
        {
            var s = new float[(int)(sr * 0.38f)];
            int second = (int)(sr * 0.065f);
            for (int i = 0; i < s.Length; i++)
            {
                double v = Bell(i, sr, 1318.5, 9);
                if (i >= second) v += 1.1 * Bell(i - second, sr, 1760.0, 7);
                s[i] = (float)v;
            }
            return Normalize(s, 0.6f);
        }

        /// <summary>Stage fanfare: C5-E5-G5-C6 arpeggio with a held top note.</summary>
        private static float[] StageUp(int sr)
        {
            double[] notes = { 523.25, 659.25, 783.99, 1046.5 };
            double step = 0.11;
            var s = new float[(int)(sr * (step * 3 + 0.75))];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = (int)(sr * step * n);
                double decay = n == notes.Length - 1 ? 3.2 : 9;
                for (int i = start; i < s.Length; i++)
                {
                    int j = i - start;
                    double t = (double)j / sr;
                    double ph = 2 * Math.PI * notes[n] * t;
                    // Soft square-ish tone: odd harmonics.
                    double tone = Math.Sin(ph) + Math.Sin(3 * ph) / 5 + Math.Sin(5 * ph) / 12;
                    s[i] += (float)(tone * Attack(j, sr, 0.006) * Math.Exp(-t * decay));
                }
            }
            return Normalize(s, 0.6f);
        }

        /// <summary>
        /// 8 s seamless wave ambience: twice low-passed noise with slow swells (periods divide 8 s);
        /// the extra tail is cross-faded into the head so the loop has no seam.
        /// </summary>
        private static float[] Waves(int sr)
        {
            const double loop = 8.0, fade = 1.0;
            int n = (int)(sr * loop), f = (int)(sr * fade);
            var raw = new float[n + f];
            var rng = new Random(37);
            float lp1 = 0, lp2 = 0, hp = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                double t = (double)i / sr;
                double swell = 0.35 + 0.65 * Math.Pow(0.5 + 0.5 * Math.Sin(2 * Math.PI * t / 4.0 - 1.2), 2.0)
                                    + 0.15 * Math.Sin(2 * Math.PI * t / 8.0 * 3);
                float k = (float)(0.02 + 0.05 * swell);
                lp1 += k * ((float)(rng.NextDouble() * 2 - 1) - lp1);
                lp2 += k * (lp1 - lp2);
                hp += 0.002f * (lp2 - hp); // remove rumble / DC
                raw[i] = (float)((lp2 - hp) * Math.Max(0, swell));
            }
            var s = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i < f)
                {
                    float w = (float)i / f;
                    s[i] = raw[i] * w + raw[n + i] * (1 - w);
                }
                else s[i] = raw[i];
            }
            return Normalize(s, 0.5f);
        }

        private static double Bell(int i, int sr, double freq, double decay)
        {
            double t = (double)i / sr;
            double ph = 2 * Math.PI * freq * t;
            return (Math.Sin(ph) + 0.4 * Math.Sin(ph * 2.76) + 0.2 * Math.Sin(ph * 5.4))
                   * Attack(i, sr, 0.002) * Math.Exp(-t * decay);
        }

        /// <summary>Pompous monkey gibberish: a buzzy voice with vowel-like formant hops and a falling, haughty contour.</summary>
        private static float[] Mumble(int sr)
        {
            var rng = new Random(37);
            var s = new float[(int)(sr * 0.9f)];
            double phase = 0, f1Phase = 0, f2Phase = 0;
            double[] f1 = { 700, 400, 600, 300, 650 };
            double[] f2 = { 1200, 2000, 1000, 2300, 1100 };
            int syllables = 5;
            for (int i = 0; i < s.Length; i++)
            {
                double t = (double)i / s.Length;
                int syl = Math.Min(syllables - 1, (int)(t * syllables));
                double inSyl = t * syllables - syl;
                double pitch = 210 - 70 * t + 25 * Math.Sin(t * 9.0);
                phase += 2 * Math.PI * pitch / sr;
                f1Phase += 2 * Math.PI * f1[syl] / sr;
                f2Phase += 2 * Math.PI * f2[syl] / sr;
                // Glottal-ish pulse train shaped by two formants.
                double pulse = Math.Pow(0.5 + 0.5 * Math.Sin(phase), 6);
                double voice = pulse * (0.7 * Math.Sin(f1Phase) + 0.35 * Math.Sin(f2Phase));
                double env = Math.Sin(Math.PI * inSyl) * (1 - 0.35 * t);
                s[i] = (float)(voice * env + (rng.NextDouble() * 2 - 1) * 0.01 * env);
            }
            return Normalize(s, 0.6f);
        }

        /// <summary>Distant ship horn: two detuned low saws, slow swell, long tail.</summary>
        private static float[] Horn(int sr)
        {
            var s = new float[(int)(sr * 2.4f)];
            double p1 = 0, p2 = 0;
            float lp = 0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = (double)i / s.Length;
                p1 += 110.0 / sr;
                p2 += 111.3 / sr;
                double saw = (p1 % 1.0) * 2 - 1 + ((p2 % 1.0) * 2 - 1);
                lp += 0.06f * ((float)saw - lp);
                double env = Math.Min(1, t / 0.15) * (t < 0.7 ? 1 : Math.Max(0, 1 - (t - 0.7) / 0.3));
                s[i] = (float)(lp * env);
            }
            return Normalize(s, 0.55f);
        }

        private static double Attack(int i, int sr, double seconds)
        {
            double a = i / (sr * seconds);
            return a < 1 ? a : 1;
        }

        private static float[] Normalize(float[] s, float peak)
        {
            float max = 0;
            foreach (float v in s) max = Math.Max(max, Math.Abs(v));
            if (max < 1e-6f) return s;
            float k = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
            return s;
        }
    }
}
