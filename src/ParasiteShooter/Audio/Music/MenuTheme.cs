using System.Collections.Generic;

namespace ParasiteShooter.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop composed for this game, slow and a little eerie,
/// like something moving quietly through the body.
/// </summary>
/// <remarks>
/// Choices that keep it pleasant for hours:
/// <list type="bullet">
/// <item>Calm tempo (92 BPM) and dark E minor chords: Em - C - Am - Bm.</item>
/// <item>Melody only on the E minor pentatonic scale (E G A B D): no clashing notes.</item>
/// <item>Nothing above G5 (784 Hz): no piercing highs.</item>
/// <item>Drum and bass play the "lub-dub" of a heartbeat; in the middle section the heart
/// goes quiet and only the melody and the broken chords remain.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the E minor pentatonic scale (D=2, E=4, G=7, A=9, B=11).</summary>
    public static readonly int[] MelodyScale = { 2, 4, 7, 9, 11 };

    private const int BeatsPerBar = 4;

    // Chords as (bass root, arpeggio notes); MIDI numbers.
    private static readonly (int Bass, int[] Arp) Em = (40, new[] { 52, 55, 59, 64 });
    private static readonly (int Bass, int[] Arp) C = (36, new[] { 48, 52, 55, 60 });
    private static readonly (int Bass, int[] Arp) Am = (45, new[] { 57, 60, 64, 69 });
    private static readonly (int Bass, int[] Arp) Bm = (47, new[] { 59, 62, 66, 71 });
    private static readonly (int Bass, int[] Arp) G = (43, new[] { 55, 59, 62, 67 });
    private static readonly (int Bass, int[] Arp) D = (38, new[] { 50, 54, 57, 62 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            Em, C, Am, Bm, // A: the question
            Em, C, Am, Bm, // A': the answer, a little higher
            G, D, Am, C,   // B: lighter, without heartbeat
            Em, C, Am, Em, // A'': back into the dark
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (64, 1.5f), (67, 0.5f), (71, 2f) },
            new[] { (69, 1f), (67, 1f), (64, 2f) },
            new[] { (0, 1f), (69, 1f), (71, 0.5f), (69, 1.5f) },
            new[] { (67, 1f), (62, 3f) },

            new[] { (64, 1.5f), (67, 0.5f), (71, 1f), (74, 1f) },
            new[] { (76, 2f), (74, 1f), (71, 1f) },
            new[] { (0, 1f), (71, 1f), (69, 1f), (67, 1f) },
            new[] { (71, 3f), (0, 1f) },

            new[] { (74, 2f), (71, 1f), (74, 1f) },
            new[] { (69, 3f), (0, 1f) },
            new[] { (76, 1.5f), (74, 0.5f), (71, 1f), (69, 1f) },
            new[] { (67, 3f), (0, 1f) },

            new[] { (64, 1.5f), (67, 0.5f), (71, 2f) },
            new[] { (79, 1f), (76, 1f), (71, 2f) },
            new[] { (69, 1f), (67, 1f), (64, 1f), (62, 1f) },
            new[] { (64, 3f), (0, 1f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var chord = chords[bar];
            var isQuietSection = bar is >= 8 and < 12;

            AddArpeggio(notes, chord.Arp, start);
            if (isQuietSection)
            {
                notes.Add(new Note(Instrument.Bass, chord.Bass, start, 3.5f));
            }
            else
            {
                AddHeartbeat(notes, chord.Bass, start);
                AddHeartbeat(notes, chord.Bass, start + 2f);
            }

            var beat = (float)start;
            foreach (var (midi, length) in melody[bar])
            {
                if (midi > 0)
                {
                    notes.Add(new Note(Instrument.Lead, midi, beat, length));
                }

                beat += length;
            }
        }

        return new Song(92f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>"Lub-dub": two close thumps, the second one shorter, with the bass on the first.</summary>
    private static void AddHeartbeat(List<Note> notes, int root, float beat)
    {
        notes.Add(new Note(Instrument.Kick, 0, beat, 0.5f));
        notes.Add(new Note(Instrument.Kick, 0, beat + 0.5f, 0.25f));
        notes.Add(new Note(Instrument.Bass, root, beat, 0.4f));
        notes.Add(new Note(Instrument.Bass, root, beat + 0.5f, 1.1f));
    }

    /// <summary>Eight eighth notes that rise and fall over the chord, like slow breathing.</summary>
    private static void AddArpeggio(List<Note> notes, int[] chord, int barStart)
    {
        var pattern = new[] { 0, 1, 2, 3, 2, 3, 2, 1 };
        for (var i = 0; i < pattern.Length; i++)
        {
            notes.Add(new Note(Instrument.Arpeggio, chord[pattern[i]], barStart + i * 0.5f, 0.45f));
        }
    }
}
