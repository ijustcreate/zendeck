using System.Buffers.Binary;

namespace ZenDeck.Services;

public sealed class PianoPreset
{
    public string Name { get; init; } = "PIANO";
    public double AttackMs { get; init; } = 12;
    public double DecaySeconds { get; init; } = 6.5;
    public double ReleaseSeconds { get; init; } = 0.18;
    public double SustainLevel { get; init; } = 0.0;
    public double[] Harmonics { get; init; } = [1.0, 0.34, 0.18, 0.11, 0.07, 0.045, 0.032, 0.022];
    public double Brightness { get; init; } = 1.0;
}

public static class PianoSynth
{
    public const int SampleRate = 44100;
    private const short BitsPerSample = 16;
    private const short Channels = 1;

    public static readonly PianoPreset[] Presets =
    [
        new() { Name = "PIANO", AttackMs = 4, DecaySeconds = .78, ReleaseSeconds = .07, Harmonics = [1, .18, .055, .022, .010, .004], Brightness = 2.1 },
        new() { Name = "BELL", AttackMs = 2, DecaySeconds = 1.25, ReleaseSeconds = .18, Harmonics = [1, .34, .10, .16, .035], Brightness = 1.65 },
        new() { Name = "MARIMBA", AttackMs = 3, DecaySeconds = .46, ReleaseSeconds = .05, Harmonics = [1, .10, .035, .18, .018], Brightness = 1.15 },
        new() { Name = "FLUTE", AttackMs = 34, DecaySeconds = 1.25, ReleaseSeconds = .18, SustainLevel = .24, Harmonics = [1, .09, .022], Brightness = 1.1 }
    ];

    public static string RenderNote(int midiNote, PianoPreset preset, double velocity, double seconds = 2.4, int octaveShift = 0)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZenDeck", "PianoCache");
        Directory.CreateDirectory(folder);
        var safeVelocity = Math.Clamp(velocity, 0.08, 1.0);
        var note = midiNote + octaveShift * 12;
        var file = Path.Combine(folder, $"v2-{preset.Name}-{note}-{safeVelocity:0.00}-{seconds:0.00}.wav");
        if (File.Exists(file)) return file;

        var frequency = MidiToFrequency(note);
        var sampleCount = (int)(SampleRate * seconds);
        var samples = new double[sampleCount];
        var phases = new double[preset.Harmonics.Length];
        var compressorGain = 1.0;

        for (var i = 0; i < sampleCount; i++)
        {
            var t = i / (double)SampleRate;
            var amp = Envelope(t, preset, seconds) * safeVelocity;
            var value = 0.0;
            for (var h = 0; h < preset.Harmonics.Length; h++)
            {
                var harmonic = h + 1;
                var harmonicFreq = frequency * harmonic;
                if (harmonicFreq > SampleRate * 0.42) continue;
                phases[h] = (phases[h] + harmonicFreq / SampleRate) % 1.0;
                var highDecay = Math.Exp(-t * harmonicFreq / 8500.0 * preset.Brightness);
                value += Math.Sin(phases[h] * Math.Tau) * preset.Harmonics[h] * highDecay;
            }

            value *= amp / Math.Max(1.0, preset.Harmonics.Sum(Math.Abs) * 0.55);
            compressorGain = SmoothCompressor(value, compressorGain);
            samples[i] = Math.Clamp(value * compressorGain, -0.96, 0.96);
        }

        WriteWav(file, samples);
        return file;
    }

    public static string NoteName(int midiNote)
    {
        string[] names = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
        return $"{names[Math.Abs(midiNote) % 12]}{midiNote / 12 - 1}";
    }

    public static double MidiToFrequency(int midiNote) => 440.0 * Math.Pow(2, (midiNote - 69) / 12.0);

    private static double Envelope(double t, PianoPreset preset, double noteSeconds)
    {
        var attack = preset.AttackMs / 1000.0;
        var releaseStart = Math.Max(0.05, noteSeconds - preset.ReleaseSeconds);
        if (t < attack) return Smooth01(t / Math.Max(0.001, attack));
        var decayT = Math.Max(0, t - attack);
        var decayed = preset.SustainLevel + (1 - preset.SustainLevel) * Math.Exp(-decayT / Math.Max(0.05, preset.DecaySeconds));
        if (t < releaseStart) return decayed;
        var releaseT = (t - releaseStart) / Math.Max(0.001, preset.ReleaseSeconds);
        return decayed * Math.Pow(1 - Math.Clamp(releaseT, 0, 1), 2);
    }

    private static double Smooth01(double x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }

    private static double SmoothCompressor(double sample, double previousGain)
    {
        var abs = Math.Abs(sample);
        var target = abs <= 0.72 ? 1.0 : 0.72 + (abs - 0.72) * 0.28;
        target = abs <= 0.72 ? 1.0 : target / abs;
        return previousGain + (target - previousGain) * 0.08;
    }

    private static void WriteWav(string path, double[] samples)
    {
        var byteRate = SampleRate * Channels * BitsPerSample / 8;
        var blockAlign = Channels * BitsPerSample / 8;
        var dataSize = samples.Length * blockAlign;
        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8.ToArray());
        writer.Write(36 + dataSize);
        writer.Write("WAVEfmt "u8.ToArray());
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(Channels);
        writer.Write(SampleRate);
        writer.Write(byteRate);
        writer.Write((short)blockAlign);
        writer.Write(BitsPerSample);
        writer.Write("data"u8.ToArray());
        writer.Write(dataSize);

        Span<byte> buffer = stackalloc byte[2];
        foreach (var sample in samples)
        {
            BinaryPrimitives.WriteInt16LittleEndian(buffer, (short)Math.Round(sample * short.MaxValue));
            writer.Write(buffer);
        }
    }
}
