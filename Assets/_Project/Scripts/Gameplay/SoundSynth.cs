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
        public const int MusicBpm = 80;
        public const int MusicBars = 16;
        public const int MusicSeconds = MusicBars * 4 * 60 / MusicBpm;       // 48 s loop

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
        /// "Starlit lullaby": an original, calm loop of <see cref="MusicSeconds"/> seconds (16 bars at 80 BPM, F major).
        /// Layers: warm detuned pad · soft round bass on beats 1 and 3 · quiet harp arpeggio · celesta melody in two
        /// 8-bar phrases · tiny high sparkles at each phrase start · light reverb. Every tail wraps to the start and the
        /// reverb runs over the loop twice (second pass kept), so the end flows into the beginning with no seam.
        /// </summary>
        public static float[] MusicLoop(int rate = SampleRate)
        {
            int total = MusicSeconds * rate;
            var acc = new double[total];
            double beat = 60.0 / MusicBpm;          // 0.75 s
            double bar = beat * 4;                   // 3 s

            // chord every 2 bars: (bass, pad voices) as MIDI notes
            (int bass, int[] pad)[] chords =
            {
                (41, new[] { 53, 57, 60, 64 }),   // Fmaj7
                (45, new[] { 52, 55, 57, 60 }),   // Am7
                (46, new[] { 53, 57, 58, 62 }),   // Bbmaj7
                (48, new[] { 52, 55, 60, 62 }),   // C add9
                (50, new[] { 53, 57, 60, 62 }),   // Dm7
                (45, new[] { 52, 55, 60, 64 }),   // Am7
                (46, new[] { 53, 57, 58, 62 }),   // Bbmaj7
                (48, new[] { 53, 55, 60, 65 }),   // Csus4 (bar 15) → C (bar 16) handled below
            };

            for (int c = 0; c < chords.Length; c++)
            {
                double t0 = c * 2 * bar;
                var (bassNote, pad) = chords[c];
                // pad: slow swell, held 2 bars, long release that overlaps the next chord
                foreach (var m in pad) AddPad(acc, rate, t0, Midi(m), 2 * bar, 0.16);
                // bass: beats 1 and 3 of both bars
                for (int b = 0; b < 4; b++) AddBass(acc, rate, t0 + b * 2 * beat, Midi(bassNote), 0.30);
                // harp arpeggio: eighth notes over the pad voices an octave up, soft and swaying
                int[] order = { 0, 1, 2, 3, 2, 1, 2, 3 };
                for (int barI = 0; barI < 2; barI++)
                    for (int e = 0; e < 8; e++)
                    {
                        int[] voices = pad;
                        if (c == 7 && barI == 1) voices = new[] { 52, 55, 60, 64 };   // resolve sus4 → C
                        double vel = (e % 2 == 0 ? 1.0 : 0.7) * (e == 0 ? 1.15 : 1.0);
                        AddPluck(acc, rate, t0 + barI * bar + e * beat * 0.5, Midi(voices[order[e]] + 12), 0.075 * vel);
                    }
            }
            // the sus4 resolves in the pad too (bar 16): a soft E fades in
            AddPad(acc, rate, 15 * bar, Midi(64), bar, 0.10);

            // celesta melody (beat offset, MIDI, length in beats)
            (double at, int m, double len)[] melody =
            {
                (0, 69, 1.5), (1.5, 67, .5), (2, 65, 1), (3, 72, 1),       (4, 69, 3),
                (8, 67, 1.5), (9.5, 69, .5), (10, 72, 1), (11, 76, 1),     (12, 74, 1.5), (13.5, 72, .5), (14, 69, 2),
                (16, 77, 1), (17, 74, 1), (18, 72, 1), (19, 69, 1),        (20, 70, 2), (22, 69, 1), (23, 67, 1),
                (24, 67, 1.5), (25.5, 69, .5), (26, 74, 1), (27, 72, 1),   (28, 72, 3),
                (32, 74, 1.5), (33.5, 72, .5), (34, 69, 1), (35, 65, 1),   (36, 69, 2), (38, 67, 1), (39, 65, 1),
                (40, 64, 1), (41, 67, 1), (42, 69, 1), (43, 72, 1),        (44, 76, 3), (47, 74, 1),
                (48, 74, 1.5), (49.5, 72, .5), (50, 70, 1), (51, 69, 1),   (52, 65, 2), (54, 67, 1), (55, 69, 1),
                (56, 67, 2), (58, 65, 1), (59, 67, 1),                     (60, 67, 4),
            };
            foreach (var (at, m, len) in melody) AddCelesta(acc, rate, at * beat, Midi(m), len * beat, 0.24);

            // sparkles: a quick rising glint at the start of each phrase
            foreach (double at in new[] { 0.0, 8 * bar })
            {
                int[] glint = { 84, 86, 89, 93 };
                for (int i = 0; i < glint.Length; i++) AddCelesta(acc, rate, at + 0.1 + i * 0.09, Midi(glint[i]), 0.6, 0.05);
            }

            // gentle breathing: 4 whole cycles per loop
            for (int i = 0; i < total; i++) acc[i] *= 1.0 - 0.08 * (0.5 - 0.5 * SinCycles(4.0 * i / total + 0.25));

            var wet = CircularReverb(acc, rate);
            var outBuf = new float[total];
            for (int i = 0; i < total; i++) outBuf[i] = (float)(acc[i] * 0.78 + wet[i] * 0.42);
            return Normalize(outBuf, 0.8f);
        }

        static double Midi(int m) => 440.0 * Math.Pow(2.0, (m - 69) / 12.0);

        /// <summary>Adds samples at time <paramref name="t"/> (seconds) wrapped into the loop.</summary>
        static void Put(double[] acc, int idx, double v) { int n = acc.Length; while (idx >= n) idx -= n; acc[idx] += v; }

        static void AddPad(double[] acc, int rate, double start, double f, double hold, double amp)
        {
            double attack = 1.2, release = 2.2;
            int s0 = (int)(start * rate), n = (int)((hold + release) * rate), holdN = (int)(hold * rate);
            double pA = 0, pB = 0, pC = 0, dA = f * 0.9985 / rate, dB = f * 1.0015 / rate, dC = f * 2.0 / rate;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / rate;
                double env = t < attack ? Smooth(t / attack) : i < holdN ? 1.0 : 0.5 + 0.5 * Math.Cos(Math.PI * Math.Min(1.0, (t - hold) / release));
                Put(acc, s0 + i, amp * env * (SinCycles(pA) + SinCycles(pB) + 0.18 * SinCycles(pC)));
                pA += dA; pB += dB; pC += dC;
            }
        }

        static void AddBass(double[] acc, int rate, double start, double f, double amp)
        {
            int s0 = (int)(start * rate), n = (int)(1.4 * rate);
            double p = 0, d = f / rate;
            double dec = Math.Exp(-2.4 / rate), e = 1.0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / rate;
                double env = Math.Min(1.0, t / 0.025) * e * (i > n - 400 ? (n - i) / 400.0 : 1.0);
                Put(acc, s0 + i, amp * env * (SinCycles(p) + 0.35 * SinCycles(p * 2) + 0.08 * SinCycles(p * 3)));
                p += d; e *= dec;
            }
        }

        /// <summary>Soft harp-like pluck: bright onset that mellows quickly.</summary>
        static void AddPluck(double[] acc, int rate, double start, double f, double amp)
        {
            int s0 = (int)(start * rate), n = (int)(1.6 * rate);
            double p = 0, d = f / rate;
            double dec = Math.Exp(-3.2 / rate), decB = Math.Exp(-14.0 / rate), e = 1.0, bright = 1.0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / rate;
                double env = Math.Min(1.0, t / 0.004) * e * (i > n - 400 ? (n - i) / 400.0 : 1.0);
                double v = SinCycles(p);
                if (bright > 1e-3) v += bright * (0.45 * SinCycles(p * 2) + 0.2 * SinCycles(p * 3));
                Put(acc, s0 + i, amp * env * v);
                p += d; e *= dec; bright *= decB;
            }
        }

        /// <summary>Celesta / music-box tone: pure fundamental, a glassy inharmonic partial, soft vibrato on long notes.</summary>
        static void AddCelesta(double[] acc, int rate, double start, double f, double len, double amp)
        {
            double ring = Math.Max(1.2, len + 0.9);
            int s0 = (int)(start * rate), n = (int)(ring * rate);
            double p = 0, q = 0, e = 1.0, glass = 0.10;
            double decHold = Math.Exp(-1.1 / rate), decRel = Math.Exp(-3.5 / rate), decG = Math.Exp(-6.0 / rate);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / rate;
                double vib = 1.0 + 0.0025 * SinCycles(5.0 * t) * Math.Min(1.0, Math.Max(0.0, (t - 0.3) / 0.4));
                p += f * vib / rate; q += f * 4.07 / rate;
                double env = Math.Min(1.0, t / 0.006) * e * (i > n - 600 ? (n - i) / 600.0 : 1.0);
                double v = SinCycles(p) + 0.12 * SinCycles(p * 2);
                if (glass > 1e-4) v += glass * SinCycles(q);
                Put(acc, s0 + i, amp * env * v);
                e *= t < len ? decHold : decRel; glass *= decG;
            }
        }

        /// <summary>Small Schroeder reverb (4 damped combs + 2 all-passes) run over the loop twice; the second pass is
        /// returned so the reverb tail at the end continues into the start.</summary>
        static double[] CircularReverb(double[] dry, int rate)
        {
            int n = dry.Length;
            double k = rate / 44100.0;
            int[] combD = { (int)(1557 * k), (int)(1617 * k), (int)(1491 * k), (int)(1422 * k) };
            int[] apD = { (int)(225 * k) + 1, (int)(556 * k) + 1 };
            var combs = new double[4][]; var cIdx = new int[4]; var cLp = new double[4];
            for (int c = 0; c < 4; c++) combs[c] = new double[Math.Max(1, combD[c])];
            var aps = new double[2][]; var aIdx = new int[2];
            for (int a = 0; a < 2; a++) aps[a] = new double[apD[a]];
            var wet = new double[n];
            const double fb = 0.84, damp = 0.35, g = 0.5;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    double x = dry[i] * 0.25, y = 0;
                    for (int c = 0; c < 4; c++)
                    {
                        var buf = combs[c]; double o = buf[cIdx[c]];
                        cLp[c] = o * (1 - damp) + cLp[c] * damp;
                        buf[cIdx[c]] = x + cLp[c] * fb;
                        cIdx[c] = (cIdx[c] + 1) % buf.Length;
                        y += o;
                    }
                    for (int a = 0; a < 2; a++)
                    {
                        var buf = aps[a]; double o = buf[aIdx[a]];
                        double v = y + o * g;
                        buf[aIdx[a]] = v;
                        y = o - v * g;
                        aIdx[a] = (aIdx[a] + 1) % buf.Length;
                    }
                    if (pass == 1) wet[i] = y;
                }
            return wet;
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
