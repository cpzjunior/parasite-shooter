using System;

namespace ParasiteShooter.Audio;

/// <summary>Basic wave shapes used by the synthesizer.</summary>
public enum Waveform
{
    /// <summary>Bright, buzzy, the classic arcade sound.</summary>
    Square,

    /// <summary>Soft and round, closer to a flute.</summary>
    Triangle,
}

/// <summary>
/// Synthesizes short retro "bleeps" as 16-bit mono PCM, so the game needs no audio files.
/// Pure C#: MonoGame only wraps the resulting buffer in a <c>SoundEffect</c>.
/// </summary>
public static class ToneGenerator
{
    /// <summary>Samples per second of the generated effects.</summary>
    public const int SampleRate = 44100;

    /// <summary>Generates a tone that slides from one frequency to another and fades out.</summary>
    /// <param name="startFrequency">Pitch at the start, in Hz.</param>
    /// <param name="endFrequency">Pitch at the end, in Hz (equal to the start for a steady tone).</param>
    /// <param name="durationSeconds">Length of the sound.</param>
    /// <param name="waveform">Shape of the wave.</param>
    /// <param name="amplitude">Loudness from 0 to 1.</param>
    /// <returns>16-bit little-endian mono PCM bytes.</returns>
    public static byte[] Generate(
        float startFrequency,
        float endFrequency,
        float durationSeconds,
        Waveform waveform = Waveform.Square,
        float amplitude = 0.25f)
    {
        var sampleCount = Math.Max(1, (int)(SampleRate * durationSeconds));
        var samples = new float[sampleCount];
        var phase = 0.0;
        var attackSamples = Math.Max(1, (int)(SampleRate * 0.004f));

        for (var i = 0; i < sampleCount; i++)
        {
            var progress = (float)i / sampleCount;
            var frequency = startFrequency + (endFrequency - startFrequency) * progress;
            phase += frequency / SampleRate;
            phase -= Math.Floor(phase);

            // Quick attack avoids clicks; linear decay gives the classic arcade "blip".
            var envelope = Math.Min(1f, (float)i / attackSamples) * (1f - progress);
            samples[i] = Oscillator(waveform, phase) * envelope * amplitude;
        }

        return ToPcm16(samples);
    }

    /// <summary>Value of a waveform at a phase between 0 and 1, in the range -1 to 1.</summary>
    /// <param name="waveform">Shape of the wave.</param>
    /// <param name="phase">Position inside one cycle, from 0 to 1.</param>
    public static float Oscillator(Waveform waveform, double phase) => waveform switch
    {
        Waveform.Triangle => (float)(1.0 - 4.0 * Math.Abs(phase - 0.5)),
        _ => phase < 0.5 ? 1f : -1f,
    };

    /// <summary>Converts samples in the range -1..1 into 16-bit little-endian PCM bytes.</summary>
    /// <param name="samples">Audio samples.</param>
    public static byte[] ToPcm16(float[] samples)
    {
        var buffer = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var sample = (short)Math.Clamp(samples[i] * short.MaxValue, short.MinValue, short.MaxValue);
            buffer[i * 2] = (byte)(sample & 0xFF);
            buffer[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
        }

        return buffer;
    }
}
