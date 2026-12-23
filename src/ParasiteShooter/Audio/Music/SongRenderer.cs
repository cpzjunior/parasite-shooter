using System;

namespace ParasiteShooter.Audio.Music;

/// <summary>
/// Turns a <see cref="Song"/> into audio samples ("rendering"), like a tiny synthesizer.
/// The result loops seamlessly: sound that rings past the end wraps around to the start.
/// </summary>
public static class SongRenderer
{
    /// <summary>
    /// Samples per second. Half of CD quality is plenty for soft chiptune and halves the memory.
    /// </summary>
    public const int SampleRate = 22050;

    /// <summary>Loudest sample of the final mix (leaves headroom so nothing ever distorts).</summary>
    public const float PeakLevel = 0.55f;

    /// <summary>Frequency above which the final mix is softened, to keep the sound mellow.</summary>
    private const float LowPassCutoffHz = 2500f;

    private const float ReleaseSeconds = 0.12f;

    /// <summary>Renders the song as samples between -1 and 1.</summary>
    /// <param name="song">The song.</param>
    public static float[] RenderSamples(Song song)
    {
        var total = (int)(song.DurationSeconds * SampleRate);
        var mix = new float[total];

        foreach (var note in song.Notes)
        {
            RenderNote(mix, note, song.SecondsPerBeat);
        }

        LowPass(mix);
        Normalize(mix);
        return mix;
    }

    /// <summary>Renders the song as 16-bit mono PCM, ready for MonoGame.</summary>
    /// <param name="song">The song.</param>
    public static byte[] RenderPcm16(Song song) => ToneGenerator.ToPcm16(RenderSamples(song));

    /// <summary>Adds one note to the mix, with the envelope and timbre of its instrument.</summary>
    private static void RenderNote(float[] mix, Note note, float secondsPerBeat)
    {
        var start = (int)(note.StartBeat * secondsPerBeat * SampleRate);
        var heldSeconds = note.LengthBeats * secondsPerBeat;
        var totalSeconds = heldSeconds + ReleaseSeconds;
        var count = (int)(totalSeconds * SampleRate);
        var phase = 0.0;

        for (var i = 0; i < count; i++)
        {
            var time = (float)i / SampleRate;
            var value = note.Instrument switch
            {
                Instrument.Lead => Lead(note, time, ref phase) * Envelope(time, heldSeconds, 0.015f, 0.6f) * 0.22f,
                Instrument.Arpeggio => Triangle(note.Frequency, ref phase) * Envelope(time, heldSeconds, 0.005f, 0.4f) * 0.07f,
                Instrument.Bass => Triangle(note.Frequency, ref phase) * Envelope(time, heldSeconds, 0.01f, 0.8f) * 0.22f,
                Instrument.Kick => Kick(time, ref phase) * 0.2f,
                _ => 0f,
            };

            // Wrap around so notes ringing past the end are heard at the start of the next loop.
            mix[(start + i) % mix.Length] += value;
        }
    }

    /// <summary>Triangle wave with a gentle 5 Hz vibrato, which makes long notes feel alive.</summary>
    private static float Lead(Note note, float time, ref double phase)
    {
        var vibrato = 1f + 0.003f * MathF.Sin(2f * MathF.PI * 5f * time);
        return Triangle(note.Frequency * vibrato, ref phase);
    }

    /// <summary>A sine whose pitch drops quickly from 110 Hz to 45 Hz: a soft drum thump.</summary>
    private static float Kick(float time, ref double phase)
    {
        const float duration = 0.14f;
        if (time > duration)
        {
            return 0f;
        }

        var frequency = 45f + 65f * (1f - time / duration);
        phase += frequency / SampleRate;
        return MathF.Sin(2f * MathF.PI * (float)phase) * (1f - time / duration);
    }

    /// <summary>Advances the oscillator and returns the next triangle sample.</summary>
    private static float Triangle(float frequency, ref double phase)
    {
        phase += frequency / SampleRate;
        phase -= Math.Floor(phase);
        return ToneGenerator.Oscillator(Waveform.Triangle, phase);
    }

    /// <summary>
    /// Volume shape of a note: quick rise (attack), settle to a sustain level, then fade out
    /// after the note is released. Smooth edges avoid clicks.
    /// </summary>
    private static float Envelope(float time, float heldSeconds, float attack, float sustain)
    {
        const float decay = 0.15f;

        float level;
        if (time < attack)
        {
            level = time / attack;
        }
        else if (time < attack + decay)
        {
            level = 1f - (1f - sustain) * ((time - attack) / decay);
        }
        else
        {
            level = sustain;
        }

        if (time > heldSeconds)
        {
            level *= MathF.Max(0f, 1f - (time - heldSeconds) / ReleaseSeconds);
        }

        return level;
    }

    /// <summary>One-pole low-pass filter: blends each sample with the previous output, removing harshness.</summary>
    private static void LowPass(float[] samples)
    {
        var rc = 1f / (2f * MathF.PI * LowPassCutoffHz);
        var dt = 1f / SampleRate;
        var alpha = dt / (rc + dt);
        var previous = 0f;

        for (var i = 0; i < samples.Length; i++)
        {
            previous += alpha * (samples[i] - previous);
            samples[i] = previous;
        }
    }

    /// <summary>Scales the mix so its loudest sample equals <see cref="PeakLevel"/>.</summary>
    private static void Normalize(float[] samples)
    {
        var peak = 0f;
        foreach (var sample in samples)
        {
            peak = MathF.Max(peak, MathF.Abs(sample));
        }

        if (peak <= 0f)
        {
            return;
        }

        var gain = PeakLevel / peak;
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] *= gain;
        }
    }
}
