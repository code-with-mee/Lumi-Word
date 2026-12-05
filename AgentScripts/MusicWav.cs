using System.IO;
using Lumi.Gameplay;
public static class MusicWav
{
    public static string Run(string path)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var m = SoundSynth.MusicLoop();
        long ms = sw.ElapsedMilliseconds;
        int rate = SoundSynth.SampleRate;
        // write two loops back to back so the seam can be heard
        using var w = new BinaryWriter(File.Create(path));
        int n = m.Length * 2;
        w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2); w.Write("WAVEfmt ".ToCharArray());
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(n * 2);
        for (int k = 0; k < 2; k++) foreach (var v in m) w.Write((short)(System.Math.Clamp(v, -1f, 1f) * 32000));
        float peak = 0, rms = 0; foreach (var v in m) { peak = System.Math.Max(peak, System.Math.Abs(v)); rms += v * v; }
        return $"gen {ms} ms, {m.Length / (float)rate:F1}s, peak {peak:F2}, rms {System.Math.Sqrt(rms / m.Length):F3}, seam {System.Math.Abs(m[0] - m[^1]):F4}";
    }
}
