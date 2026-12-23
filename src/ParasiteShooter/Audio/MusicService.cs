using System;
using Microsoft.Xna.Framework.Audio;
using ParasiteShooter.Audio.Music;
using ParasiteShooter.Settings;

namespace ParasiteShooter.Audio;

/// <summary>
/// Plays the menu music in a loop and fades it in and out when the game enters or leaves
/// a run. The song is rendered once at startup (see <see cref="SongRenderer"/>).
/// </summary>
public sealed class MusicService : IDisposable
{
    /// <summary>The music sits below the effects even at 100%, so it never competes with the game.</summary>
    private const float MusicMix = 0.6f;

    /// <summary>Volume change per second during fades.</summary>
    private const float FadeSpeed = 1.2f;

    private readonly SoundEffect? _song;
    private readonly SoundEffectInstance? _instance;
    private float _targetVolume;
    private float _currentVolume;

    /// <summary>Renders the menu theme. On machines without audio, the service stays silent.</summary>
    public MusicService()
    {
        try
        {
            _song = new SoundEffect(SongRenderer.RenderPcm16(MenuTheme.Create()), SongRenderer.SampleRate, AudioChannels.Mono);
            _instance = _song.CreateInstance();
            _instance.IsLooped = true;
            _instance.Volume = 0f;
        }
        catch (Exception)
        {
            _instance = null;
            _song = null;
        }
    }

    /// <summary>Applies the music volume chosen in the options (master volume is global).</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings) =>
        _targetVolume = settings.MusicVolume / (float)GameSettings.MaxVolume * MusicMix;

    /// <summary>Advances the fade. Called once per frame.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    /// <param name="shouldPlay">True on menu screens, false during runs.</param>
    public void Update(float deltaSeconds, bool shouldPlay)
    {
        if (_instance is null)
        {
            return;
        }

        var goal = shouldPlay ? _targetVolume : 0f;
        var step = FadeSpeed * deltaSeconds;
        _currentVolume = _currentVolume < goal
            ? MathF.Min(goal, _currentVolume + step)
            : MathF.Max(goal, _currentVolume - step);

        _instance.Volume = Math.Clamp(_currentVolume, 0f, 1f);

        if (_currentVolume > 0f && _instance.State == SoundState.Paused)
        {
            // Resumes where it stopped, so the song does not restart after every run.
            _instance.Resume();
        }
        else if (_currentVolume > 0f && _instance.State == SoundState.Stopped)
        {
            _instance.Play();
        }
        else if (_currentVolume <= 0f && _instance.State == SoundState.Playing)
        {
            _instance.Pause();
        }
    }

    /// <summary>Stops and releases the music.</summary>
    public void Dispose()
    {
        _instance?.Dispose();
        _song?.Dispose();
    }
}
