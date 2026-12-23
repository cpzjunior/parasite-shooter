| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Audio

The game has no sound files. Everything is calculated when it starts.

## A sound is a list of numbers

`ToneGenerator` creates 44,100 numbers per second. Each effect is a wave with three decisions:

- **Shape:** square waves buzz, triangle waves are soft. Most effects use triangles.
- **Frequency slide:** going up sounds positive, going down sounds negative. The shot falls
  from 620 to 380 Hz; an infected cell rises from 330 to 880 Hz.
- **Envelope:** a 4 ms attack avoids a click at the start, and the volume then fades out.

```csharp
Add(SoundCue.CellInfected, ToneGenerator.Generate(330f, 880f, 0.35f, Waveform.Triangle, 0.4f));
```

## Playing dozens of sounds without noise

With three shots at a time and many enemies, sounds pile up. `RunEffects` does three things:

- The same cue is not repeated within 45 ms.
- The sound comes from the side where it happened (stereo pan).
- The shot changes its pitch a little each time, so it does not sound like a machine.

## Sounds that carry information

- The heartbeat plays exactly when the push starts: you can dodge with your eyes on something
  else.
- The rising tone of a mast cell's fuse and of a guardian's dash means "get out".

## The menu music

`MenuTheme` is an original 16-bar loop, written as data: notes with instrument, pitch, start
and length. `SongRenderer` turns it into samples.

- 92 BPM in E minor, a dark and calm mood.
- Drum and bass play the "lub-dub" of a heart. In the middle section the heart stops, and
  only the melody and the chords remain.
- The melody uses only five notes (E G A B D). They never clash with each other.
- Nothing goes above G5 (784 Hz), and a low-pass filter softens the result.

Notes that ring past the end continue at the beginning, so the loop has no gap. During runs
the music fades out and leaves room for the effects.

`MusicTests` protects these decisions: note range, scale, complete bars and safe volume.

Previous: [4. Campaign design](../04-campaign/README.md) · Back to the [README](../../README.md)
