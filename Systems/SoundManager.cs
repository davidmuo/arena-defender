using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace ArenaDefender.Systems;

/// <summary>Logical sound events the game can trigger.</summary>
public enum SoundId
{
    /// <summary>The player's weapon firing.</summary>
    Shoot,
    /// <summary>A projectile striking an enemy.</summary>
    Hit,
    /// <summary>An enemy being destroyed.</summary>
    Explosion,
    /// <summary>A barrel detonating.</summary>
    BigBoom,
    /// <summary>The player taking damage.</summary>
    PlayerHurt,
    /// <summary>Collecting a power-up.</summary>
    Pickup,
    /// <summary>Collecting an XP gem.</summary>
    Xp,
    /// <summary>Gaining a level.</summary>
    LevelUp,
    /// <summary>A UI button or upgrade card being clicked.</summary>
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

    /// <summary>
    /// Loads every sound effect through the content pipeline. Individual assets that
    /// fail to load are skipped, so a missing file degrades to silence rather than crashing.
    /// </summary>
    /// <param name="content">Content manager used to load the built sound assets.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="content"/> is null.</exception>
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

    /// <inheritdoc />
    public void Play(SoundId id, float volume = 1f, float pitchJitter = 0.08f)
    {
        if (!_sounds.TryGetValue(id, out SoundEffect? sound)) return;
        float pitch = ((float)_rng.NextDouble() * 2f - 1f) * pitchJitter;
        sound.Play(Core.MathUtils.Clamp(volume * MasterVolume, 0f, 1f), pitch, 0f);
    }
}
