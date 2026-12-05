using System;

namespace Lumi.Gameplay
{
    /// <summary>
    /// Original procedural sounds for Lumi Words (F-I1, F-I2). There are no audio files: every cue and the ambient
    /// music loop are synthesised here as mono float samples in [-1, 1]. Pure C# (no UnityEngine) so it can run on a
    /// worker thread and be unit-tested; AudioService turns the arrays into AudioClips.
    /// Each cue is normalised to its own peak so the set is volume-balanced.
    /// </summary>
    public static class SoundSynth
    {
        public const int SampleRate = 44100;
        public const int MusicChordSeconds = 5;
        public const int MusicChords = 4;
        public const int MusicSeconds = MusicChordSeconds * MusicChords;     // 20 s loop

        /// <summary>Every cue name <see cref="Cue"/> understands (UiCueEvent names plus "hint").</summary>
        public static readonly string[] CueNames =
            { "tap", "place", "erase", "shuffle", "wrong", "solved", "rankup", "coin", "open", "close", "hint" };

        const double TwoPi = Math.PI * 2.0;

        /// <summary>Samples for a cue, or null for an unknown name.</summary>
        public static float[] Cue(string name, int rate = SampleRate) => name switch
        {
            "tap" => Tap(rate),
            "place" => Place(rate),
            "erase" => Erase(rate),
            "shuffle" => Shuffle(rate),
            "wrong" => Wrong(rate),
            "solved" => Solved(rate),
            "rankup" => RankUp(rate),
            "coin" => Coin(rate),
            "open" => Whoosh(rate, true),
            "close" => Whoosh(rate, false),
            "hint" => Hint(rate),
            _ => null,
        };

        // ---------- cues ----------

        // short soft click-tone
        static float[] Tap(int rate)
        {
            var b = Buf(0.07, rate);
            AddTone(b, rate, 0, 1250, 0.07, 1.0, decay: 60, attack: 0.002, h2: 0.15);
            AddTone(b, rate, 0, 2500, 0.03, 0.25, decay: 120, attack: 0.001);
            return Normalize(b, 0.32f);
        }

        // soft wooden pluck: Karplus-Strong string with a softened excitation, plus a low body thump
        static float[] Place(int rate)
        {
            var b = Buf(0.24, rate);
            const double f = 392.0;
            int period = Math.Max(2, (int)Math.Round(rate / f));
            var line = new double[period];
            var rng = new Random(7);
            for (int i = 0; i < period; i++) line[i] = rng.NextDouble() * 2 - 1;
            for (int pass = 0; pass < 2; pass++)                          // pre-filter: rounder, more "wood"
                for (int i = 0; i < period; i++) line[i] = (line[i] + line[(i + 1) % period]) * 0.5;
            int p = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double cur = line[p];
                int nx = (p + 1) % period;
                line[p] = (cur + line[nx]) * 0.5 * 0.986;
                b[i] = (float)cur;
                p = nx;
            }
            AddTone(b, rate, 0, 196, 0.12, 0.5, decay: 35, attack: 0.002);
            FadeTail(b, rate, 0.03);
            return Normalize(b, 0.5f);
        }

        // quick downward blip
        static float[] Erase(int rate)
        {
            var b = Buf(0.12, rate);
            AddTone(b, rate, 0, 760, 0.12, 1.0, decay: 22, attack: 0.003, h2: 0.2, glideTo: 380);
            return Normalize(b, 0.36f);
        }

        // rising airy sweep with a few light ticks
        static float[] Shuffle(int rate)
        {
            var b = Buf(0.3, rate);
            AddNoise(b, rate, 0, 0.3, 1.0, 600, 5200, seed: 11, peakAt: 0.55);
            for (int k = 0; k < 4; k++) AddTone(b, rate, 0.04 + k * 0.055, 900 + k * 220, 0.05, 0.25, decay: 70, attack: 0.002);
            return Normalize(b, 0.4f);
        }

        // low soft buzz: two short rounded pulses
        static float[] Wrong(int rate)
        {
            var b = Buf(0.34, rate);
            for (int k = 0; k < 2; k++)
            {
                double s = k * 0.16;
                AddTone(b, rate, s, 147, 0.15, 1.0, decay: 6, attack: 0.012, h2: 0.0, h3: 0.33);
                AddTone(b, rate, s, 151, 0.15, 0.6, decay: 6, attack: 0.012, h3: 0.2);  // slow beat = "buzz"
            }
            return Normalize(b, 0.42f);
        }

        // bright 3-note arpeggio C5 E5 G5 (+ soft octave on the last note)
        static float[] Solved(int rate)
        {
            var b = Buf(0.85, rate);
            double[] notes = { 523.25, 659.25, 783.99 };
            for (int k = 0; k < notes.Length; k++)
                AddTone(b, rate, k * 0.095, notes[k], 0.85 - k * 0.095, 1.0, decay: 5.5, attack: 0.004, h2: 0.3, h3: 0.08);
            AddTone(b, rate, 0.19, 1567.98, 0.6, 0.18, decay: 7, attack: 0.004);
            return Normalize(b, 0.55f);
        }

        // longer chime: rising major arpeggio with a shimmering tail
        static float[] RankUp(int rate)
        {
            var b = Buf(2.0, rate);
            double[] notes = { 523.25, 659.25, 783.99, 1046.5, 1318.51 };
            for (int k = 0; k < notes.Length; k++)
            {
                double s = k * 0.12;
                AddTone(b, rate, s, notes[k], 2.0 - s, 1.0, decay: 2.2, attack: 0.005, h2: 0.25, h3: 0.06);
                AddTone(b, rate, s, notes[k] * 1.003, 2.0 - s, 0.35, decay: 2.6, attack: 0.02);    // detuned shimmer
            }
            FadeTail(b, rate, 0.1);
            return Normalize(b, 0.55f);
        }

        // sparkle: two quick high notes
        static float[] Coin(int rate)
        {
            var b = Buf(0.36, rate);
            AddTone(b, rate, 0, 1567.98, 0.3, 1.0, decay: 14, attack: 0.002, h2: 0.2);
            AddTone(b, rate, 0.065, 2093.0, 0.29, 1.0, decay: 12, attack: 0.002, h2: 0.15);
            return Normalize(b, 0.4f);
        }

        // soft whoosh up (open) or down (close)
        static float[] Whoosh(int rate, bool up)
        {
            var b = Buf(0.24, rate);
            AddNoise(b, rate, 0, 0.24, 1.0, up ? 400 : 3000, up ? 3000 : 400, seed: up ? 21 : 22, peakAt: up ? 0.6 : 0.35);
            return Normalize(b, 0.26f);
        }

        // magic shimmer: quick rising pentatonic run
        static float[] Hint(int rate)
        {
            var b = Buf(0.6, rate);
            double[] notes = { 783.99, 880.0, 1046.5, 1174.66, 1318.51 };
            for (int k = 0; k < notes.Length; k++)
                AddTone(b, rate, k * 0.045, notes[k], 0.6 - k * 0.045, 1.0 - k * 0.1, decay: 9, attack: 0.003, h2: 0.12);
            return Normalize(b, 0.4f);
        }

        // ---------- music ----------

        /// <summary>
        /// Calm ambient pad, <see cref="MusicSeconds"/> long, loops seamlessly: four soft chords (Cmaj7, Am7, Fmaj7, G6)
        /// with slow swells, a few quiet bell notes and a slow tremolo LFO. Every note's tail is wrapped to the start
        /// and the LFO runs a whole number of cycles, so the end flows into the beginning.
        /// </summary>
        public static float[] MusicLoop(int rate = SampleRate)
        {
            double[][] chords =
            {
                new[] { 130.81, 164.81, 196.00, 246.94 },   // Cmaj7
                new[] { 110.00, 130.81, 164.81, 196.00 },   // Am7
                new[] { 87.31, 130.81, 164.81, 220.00 },    // Fmaj7 (voiced F A C E)
                new[] { 98.00, 146.83, 196.00, 246.94 },    // G (G D G B)
            };
            int seg = MusicChordSeconds * rate;
            int total = seg * chords.Length;
            var acc = new double[total];
            double attack = 1.8, release = 2.4;
            int noteLen = seg + (int)(release * rate);

            for (int c = 0; c < chords.Length; c++)
            {
                int start = c * seg;
                foreach (var f in chords[c])
                {
                    double ampNote = f < 100 ? 0.8 : 0.6;
                    double pA = 0, pB = 0, pC = 0;
                    double dA = f * 0.9988 / rate, dB = f * 1.0012 / rate, dC = f * 2.0 / rate;
                    for (int i = 0; i < noteLen; i++)
                    {
                        double t = (double)i / rate;
                        double env;
                        if (t < attack) env = Smooth(t / attack);
                        else if (i < seg) env = 1.0;
                        else env = 0.5 + 0.5 * Math.Cos(Math.PI * (t - (double)seg / rate) / release);
                        double v = SinCycles(pA) + SinCycles(pB) + 0.22 * SinCycles(pC);
                        acc[(start + i) % total] += ampNote * env * v;
                        pA += dA; pB += dB; pC += dC;
                        if (pA > 1) pA -= 1; if (pB > 1) pB -= 1; if (pC > 1) pC -= 1;
                    }
                }
            }

            // quiet bells (C major pentatonic, deterministic placement)
            (double at, double f)[] bells =
            {
                (0.8, 783.99), (3.1, 659.25), (6.2, 880.0), (8.4, 783.99), (11.0, 659.25),
                (13.3, 523.25), (16.1, 587.33), (18.2, 659.25),
            };
            int bellLen = (int)(2.6 * rate);
            foreach (var (at, f) in bells)
            {
                int start = (int)(at * rate);
                double p = 0, d = f / rate;
                for (int i = 0; i < bellLen; i++)
                {
                    double t = (double)i / rate;
                    double env = Math.Min(1.0, t / 0.01) * Math.Exp(-t * 2.2);
                    acc[(start + i) % total] += 0.35 * env * (SinCycles(p) + 0.15 * SinCycles(p * 2.0));
                    p += d; if (p > 1) p -= 1;
                }
            }

            // slow tremolo: 3 whole cycles per loop
            var outBuf = new float[total];
            for (int i = 0; i < total; i++)
            {
                double lfo = 1.0 - 0.14 * (0.5 - 0.5 * Math.Cos(TwoPi * 3.0 * i / total));
                outBuf[i] = (float)(acc[i] * lfo);
            }
            return Normalize(outBuf, 0.8f);
        }

        // ---------- helpers ----------

        const int TableSize = 4096;
        static readonly float[] SineTable = BuildTable();

        static float[] BuildTable()
        {
            var t = new float[TableSize + 1];
            for (int i = 0; i <= TableSize; i++) t[i] = (float)Math.Sin(TwoPi * i / TableSize);
            return t;
        }

        /// <summary>sin(2π·cycles) by table lookup with linear interpolation.</summary>
        static double SinCycles(double cycles)
        {
            double x = cycles - Math.Floor(cycles);
            double fi = x * TableSize;
            int i = (int)fi;
            if (i >= TableSize) i = TableSize - 1;
            double fr = fi - i;
            return SineTable[i] + (SineTable[i + 1] - SineTable[i]) * fr;
        }

        static double Smooth(double x) { x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }

        static float[] Buf(double seconds, int rate) => new float[Math.Max(1, (int)Math.Ceiling(seconds * rate))];

        /// <summary>Adds a decaying tone (optional 2nd/3rd harmonics and a linear pitch glide). Ends at zero (10 ms fade).</summary>
        static void AddTone(float[] buf, int rate, double start, double freq, double dur, double amp,
            double decay, double attack = 0.004, double h2 = 0, double h3 = 0, double glideTo = 0)
        {
            int s0 = (int)(start * rate);
            int n = (int)(dur * rate);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i;
                if (idx >= buf.Length) break;
                double t = (double)i / rate;
                double f = glideTo > 0 ? freq + (glideTo - freq) * (t / dur) : freq;
                phase += f / rate;
                double env = (t < attack ? t / attack : 1.0) * Math.Exp(-t * decay);
                double rem = dur - t;
                if (rem < 0.01) env *= Math.Max(0, rem / 0.01);
                double v = SinCycles(phase) + h2 * SinCycles(phase * 2) + h3 * SinCycles(phase * 3);
                buf[idx] += (float)(amp * env * v);
            }
        }

        /// <summary>Band-passed noise whose centre moves from <paramref name="fromHz"/> to <paramref name="toHz"/>; envelope rises to <paramref name="peakAt"/> (0..1) then falls.</summary>
        static void AddNoise(float[] buf, int rate, double start, double dur, double amp, double fromHz, double toHz, int seed, double peakAt)
        {
            var rng = new Random(seed);
            int s0 = (int)(start * rate);
            int n = (int)(dur * rate);
            double lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i;
                if (idx >= buf.Length) break;
                double frac = (double)i / n;
                double cut = fromHz + (toHz - fromHz) * frac;
                double a = 1 - Math.Exp(-TwoPi * cut / rate);
                double a2 = 1 - Math.Exp(-TwoPi * cut * 0.3 / rate);
                double x = rng.NextDouble() * 2 - 1;
                lp += a * (x - lp);
                lp2 += a2 * (lp - lp2);
                double band = lp - lp2;
                double e = frac < peakAt ? frac / peakAt : (1 - frac) / (1 - peakAt);
                buf[idx] += (float)(amp * Smooth(e) * band);
            }
        }

        static void FadeTail(float[] buf, int rate, double seconds)
        {
            int n = Math.Min(buf.Length, (int)(seconds * rate));
            for (int i = 0; i < n; i++) buf[buf.Length - 1 - i] *= (float)i / n;
        }

        static float[] Normalize(float[] buf, float peak)
        {
            float max = 0f;
            foreach (var v in buf) { float a = Math.Abs(v); if (a > max) max = a; }
            if (max <= 1e-6f) return buf;
            float k = peak / max;
            for (int i = 0; i < buf.Length; i++) buf[i] *= k;
            return buf;
        }
    }
}
