using System;
using System.Collections.Generic;

namespace ParasiteShooter.Audio.Music;

/// <summary>The voices of the little synthesizer, each with its own timbre.</summary>
public enum Instrument
{
    /// <summary>The melody: soft triangle wave with a light vibrato.</summary>
    Lead,

    /// <summary>Quiet broken chords that fill the harmony.</summary>
    Arpeggio,

    /// <summary>Low notes that mark the chords.</summary>
    Bass,

    /// <summary>A soft, low "thump" (pitch is ignored).</summary>
    Kick,
}

/// <summary>A note of the score.</summary>
/// <param name="Instrument">Which voice plays it.</param>
/// <param name="Midi">Pitch as a MIDI number (60 = middle C, +12 = one octave up).</param>
/// <param name="StartBeat">When it starts, in beats from the beginning of the song.</param>
/// <param name="LengthBeats">How long it lasts, in beats.</param>
public readonly record struct Note(Instrument Instrument, int Midi, float StartBeat, float LengthBeats)
{
    /// <summary>Frequency in Hz (A4 = MIDI 69 = 440 Hz; each semitone multiplies by 2^(1/12)).</summary>
    public float Frequency => 440f * MathF.Pow(2f, (Midi - 69) / 12f);
}

/// <summary>A piece of music described as notes, ready to be rendered by <see cref="SongRenderer"/>.</summary>
/// <param name="BeatsPerMinute">Tempo.</param>
/// <param name="LengthBeats">Total length; the song loops after this many beats.</param>
/// <param name="Notes">Every note of every voice.</param>
public sealed record Song(float BeatsPerMinute, float LengthBeats, IReadOnlyList<Note> Notes)
{
    /// <summary>Duration of one beat in seconds.</summary>
    public float SecondsPerBeat => 60f / BeatsPerMinute;

    /// <summary>Duration of the whole song in seconds.</summary>
    public float DurationSeconds => LengthBeats * SecondsPerBeat;
}
