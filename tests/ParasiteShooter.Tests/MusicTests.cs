using System;
using System.Linq;
using ParasiteShooter.Audio.Music;
using Xunit;

namespace ParasiteShooter.Tests;

public class MusicTests
{
    [Fact]
    public void Melody_never_goes_above_the_comfort_limit()
    {
        var song = MenuTheme.Create();

        var highest = song.Notes.Where(n => n.Instrument != Instrument.Kick).Max(n => n.Midi);

        Assert.InRange(highest, 0, MenuTheme.HighestNote);
    }

    [Fact]
    public void Every_note_fits_inside_the_loop()
    {
        var song = MenuTheme.Create();

        Assert.All(song.Notes, note => Assert.True(note.StartBeat + note.LengthBeats <= song.LengthBeats));
    }

    [Fact]
    public void Melody_uses_only_the_pentatonic_scale()
    {
        // E G A B D, in any octave.
        var song = MenuTheme.Create();

        Assert.All(song.Notes.Where(n => n.Instrument == Instrument.Lead), note => Assert.Contains(MenuTheme.MelodyScale, p => p == note.Midi % 12));
    }

    [Fact]
    public void Every_bar_of_the_melody_is_complete()
    {
        // 16 bars of 4 beats: the loop must last exactly 64 beats.
        var song = MenuTheme.Create();

        Assert.Equal(64f, song.LengthBeats);
    }

    [Fact]
    public void Rendered_loop_has_the_song_length_and_safe_volume()
    {
        var song = MenuTheme.Create();

        var samples = SongRenderer.RenderSamples(song);

        Assert.Equal((int)(song.DurationSeconds * SongRenderer.SampleRate), samples.Length);
        Assert.InRange(samples.Max(s => MathF.Abs(s)), 0.5f, SongRenderer.PeakLevel + 0.001f);
    }

    [Fact]
    public void Middle_c_is_about_262_hz()
    {
        Assert.Equal(261.63f, new Note(Instrument.Lead, 60, 0f, 1f).Frequency, 1);
    }
}
