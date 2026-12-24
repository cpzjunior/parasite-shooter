using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using ParasiteShooter.Settings;

namespace ParasiteShooter.Audio;

/// <summary>Every sound effect of the game.</summary>
public enum SoundCue
{
    /// <summary>The parasite fires.</summary>
    Shot,

    /// <summary>The venom ran out.</summary>
    VenomSpent,

    /// <summary>A shot hits an immune cell.</summary>
    EnemyHit,

    /// <summary>An immune cell bursts.</summary>
    EnemyDestroyed,

    /// <summary>An immune cell fires.</summary>
    EnemyShot,

    /// <summary>The parasite is hurt.</summary>
    Hurt,

    /// <summary>An antibody sticks to the parasite.</summary>
    Attached,

    /// <summary>A mast cell is about to explode, or a guardian to dash.</summary>
    Fuse,

    /// <summary>A mast cell explodes.</summary>
    Explosion,

    /// <summary>Biomass collected.</summary>
    Biomass,

    /// <summary>A target cell is infected.</summary>
    CellInfected,

    /// <summary>A guardian arrives.</summary>
    GuardianAppeared,

    /// <summary>The heart beats.</summary>
    HeartBeat,

    /// <summary>A survival wave starts.</summary>
    WaveStarted,

    /// <summary>An upgrade is bought or chosen.</summary>
    Evolved,

    /// <summary>The organ is conquered.</summary>
    Victory,

    /// <summary>The parasite is eliminated.</summary>
    Defeat,

    /// <summary>Menu selection moved or value changed.</summary>
    MenuMove,

    /// <summary>Menu item activated.</summary>
    MenuConfirm,

    /// <summary>Going back, or a disabled item.</summary>
    MenuBack,
}

/// <summary>
/// Plays the synthesized sound effects. Master volume goes to MonoGame's global
/// <c>SoundEffect.MasterVolume</c> (shared with the music); the effects volume is applied per sound.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<SoundCue, SoundEffect> _effects = new();
    private float _sfxVolume = 1f;

    /// <summary>Synthesizes every effect. On machines without audio, the service stays silent.</summary>
    public AudioService()
    {
        try
        {
            Add(SoundCue.Shot, ToneGenerator.Generate(620f, 380f, 0.06f, Waveform.Triangle, 0.22f));
            Add(SoundCue.VenomSpent, ToneGenerator.Generate(260f, 110f, 0.16f, Waveform.Triangle, 0.45f));
            Add(SoundCue.EnemyHit, ToneGenerator.Generate(240f, 190f, 0.04f, Waveform.Triangle, 0.3f));
            Add(SoundCue.EnemyDestroyed, ToneGenerator.Generate(300f, 80f, 0.14f, Waveform.Triangle, 0.45f));
            Add(SoundCue.EnemyShot, ToneGenerator.Generate(300f, 420f, 0.09f, Waveform.Triangle, 0.25f));
            Add(SoundCue.Hurt, ToneGenerator.Generate(200f, 90f, 0.2f, Waveform.Square, 0.2f));
            Add(SoundCue.Attached, ToneGenerator.Generate(500f, 250f, 0.12f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Fuse, ToneGenerator.Generate(420f, 840f, 0.3f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Explosion, ToneGenerator.Generate(130f, 40f, 0.4f, Waveform.Square, 0.25f));
            Add(SoundCue.Biomass, ToneGenerator.Generate(700f, 940f, 0.05f, Waveform.Triangle, 0.22f));
            Add(SoundCue.CellInfected, ToneGenerator.Generate(330f, 880f, 0.35f, Waveform.Triangle, 0.4f));
            Add(SoundCue.GuardianAppeared, ToneGenerator.Generate(90f, 160f, 0.8f, Waveform.Square, 0.2f));
            Add(SoundCue.HeartBeat, ToneGenerator.Generate(75f, 45f, 0.18f, Waveform.Triangle, 0.6f));
            Add(SoundCue.WaveStarted, ToneGenerator.Generate(260f, 390f, 0.3f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Evolved, ToneGenerator.Generate(440f, 1175f, 0.3f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Victory, ToneGenerator.Generate(392f, 1175f, 0.6f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Defeat, ToneGenerator.Generate(330f, 82f, 0.8f, Waveform.Triangle, 0.45f));
            Add(SoundCue.MenuMove, ToneGenerator.Generate(520f, 520f, 0.03f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuConfirm, ToneGenerator.Generate(660f, 990f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuBack, ToneGenerator.Generate(440f, 300f, 0.08f, Waveform.Triangle, 0.35f));
        }
        catch (Exception)
        {
            // No audio device (e.g. OpenAL missing): run silently instead of crashing.
            Dispose();
        }
    }

    /// <summary>Applies the volumes chosen in the options.</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings)
    {
        if (_effects.Count == 0)
        {
            return;
        }

        SoundEffect.MasterVolume = settings.MasterVolume / (float)GameSettings.MaxVolume;
        _sfxVolume = settings.SfxVolume / (float)GameSettings.MaxVolume;
    }

    /// <summary>Plays an effect.</summary>
    /// <param name="cue">Which effect.</param>
    /// <param name="pitch">-1 (one octave down) to 1 (one octave up).</param>
    /// <param name="pan">-1 (left speaker) to 1 (right speaker).</param>
    public void Play(SoundCue cue, float pitch = 0f, float pan = 0f)
    {
        if (_sfxVolume <= 0f || !_effects.TryGetValue(cue, out var effect))
        {
            return;
        }

        effect.Play(_sfxVolume, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Releases the sound buffers.</summary>
    public void Dispose()
    {
        foreach (var effect in _effects.Values)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    /// <summary>Wraps PCM bytes into a MonoGame sound.</summary>
    private void Add(SoundCue cue, byte[] pcm) =>
        _effects[cue] = new SoundEffect(pcm, ToneGenerator.SampleRate, AudioChannels.Mono);
}
