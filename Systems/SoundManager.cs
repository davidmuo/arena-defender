using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace ArenaDefender.Systems;

/// <summary>Logical sound events the game can trigger.</summary>
public enum SoundId
{
    Shoot,
    Hit,
    Explosion,
    BigBoom,
    PlayerHurt,
    Pickup,
    Xp,
    LevelUp,
    Click
}

/// <summary>
/// Abstraction for playing sounds so gameplay/feedback code never touches the
/// audio framework directly (Dependency Inversion, mirrors <c>IRenderer</c>).
/// </summary>
public interface ISoundPlayer
{
    /// <summary>Plays a sound with slight random pitch variation to avoid monotony.</summary>
    void Play(SoundId id, float volume = 1f, float pitchJitter = 0.08f);
}

/// <summary>
/// Concrete <see cref="ISoundPlayer"/> backed by MonoGame <see cref="SoundEffect"/>s
/// built from the Kenney CC0 audio packs via the content pipeline.
/// </summary>
public sealed class SoundManager : ISoundPlayer
{
    private const float MasterVolume = 0.85f;

    private readonly Dictionary<SoundId, SoundEffect> _sounds = new();
    private readonly Random _rng = new();

    public SoundManager(ContentManager content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Load(content, SoundId.Shoot, "Sounds/shoot");
        Load(content, SoundId.Hit, "Sounds/hit");
        Load(content, SoundId.Explosion, "Sounds/explosion");
        Load(content, SoundId.BigBoom, "Sounds/bigboom");
        Load(content, SoundId.PlayerHurt, "Sounds/hurt");
        Load(content, SoundId.Pickup, "Sounds/pickup");
        Load(content, SoundId.Xp, "Sounds/xp");
        Load(content, SoundId.LevelUp, "Sounds/levelup");
        Load(content, SoundId.Click, "Sounds/click");
    }

    private void Load(ContentManager content, SoundId id, string asset)
    {
        try { _sounds[id] = content.Load<SoundEffect>(asset); }
        catch { /* a missing sound must never crash the game */ }
    }

    public void Play(SoundId id, float volume = 1f, float pitchJitter = 0.08f)
    {
        if (!_sounds.TryGetValue(id, out SoundEffect? sound)) return;
        float pitch = ((float)_rng.NextDouble() * 2f - 1f) * pitchJitter;
        sound.Play(Core.MathUtils.Clamp(volume * MasterVolume, 0f, 1f), pitch, 0f);
    }
}
