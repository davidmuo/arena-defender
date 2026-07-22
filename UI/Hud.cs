using System.Collections.Generic;
using ArenaDefender.Config;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Game;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;

namespace ArenaDefender.UI;

/// <summary>
/// Draws the in-game heads-up display: health bar, lives, score, survival timer,
/// difficulty meter and active power-up indicators. The health bar and score both
/// animate toward their true values with Lerp, so they slide smoothly rather than
/// snapping — two of the game's required linear-interpolation uses.
/// </summary>
public sealed class Hud
{
    private float _displayedHealth;
    private float _displayedScore;
    private float _displayedXp;

    // Maps each timed effect to its full duration, so its bar can show a fraction.
    private static readonly Dictionary<PlayerEffect, float> EffectDurations = new()
    {
        [PlayerEffect.SpeedBoost] = GameBalance.SpeedBoostDuration,
        [PlayerEffect.RapidFire]  = GameBalance.RapidFireDuration,
        [PlayerEffect.DamageBoost] = GameBalance.DamageBoostDuration,
        [PlayerEffect.Shield]     = GameBalance.ShieldDuration,
    };

    public void Reset(Player player)
    {
        _displayedHealth = player.Health;
        _displayedScore = 0f;
        _displayedXp = 0f;
    }

    /// <summary>Eases the displayed health and score toward their real values (Lerp).</summary>
    public void Update(float deltaTime, World world, ScoreTracker score)
    {
        _displayedHealth = MathUtils.SmoothTowards(_displayedHealth, world.Player.Health, 0.2f, deltaTime);
        _displayedScore = MathUtils.SmoothTowards(_displayedScore, score.Score, 0.25f, deltaTime);
    }

    public void Draw(IRenderer renderer, World world, ScoreTracker score, DifficultyDirector difficulty,
                     LevelSystem levels)
    {
        DrawHealthBar(renderer, world.Player);
        DrawLives(renderer, world.Player);
        DrawScore(renderer, score);
        DrawTimer(renderer, difficulty);
        DrawDifficultyMeter(renderer, difficulty);
        DrawActiveEffects(renderer, world.Player);
        DrawXpBar(renderer, levels);
        DrawControlsHint(renderer);
    }

    /// <summary>Bottom-centre XP bar; the fill eases toward the true fraction (Lerp).</summary>
    private void DrawXpBar(IRenderer renderer, LevelSystem levels)
    {
        var size = new Vector2(460f, 12f);
        var origin = new Vector2(renderer.ScreenWidth / 2f - size.X / 2f, renderer.ScreenHeight - 30f);

        // Smooth the displayed fill; snap down on level rollover so it never runs backward.
        float target = MathUtils.Clamp(levels.Fraction, 0f, 1f);
        if (target < _displayedXp - 0.25f) _displayedXp = 0f;
        _displayedXp = MathUtils.SmoothTowards(_displayedXp, target, 0.25f, 1f / 60f);

        renderer.FillRectangle(origin, size, new Color(26, 30, 40));
        renderer.FillRectangle(origin, new Vector2(size.X * _displayedXp, size.Y), new Color(120, 220, 110));
        renderer.DrawRectangleOutline(origin, size, 1.5f, new Color(90, 110, 130));
        renderer.DrawText($"LV {levels.Level}", origin + new Vector2(-64f, -6f), new Color(170, 240, 160));
    }

    private void DrawHealthBar(IRenderer renderer, Player player)
    {
        var origin = new Vector2(24, 24);
        var size = new Vector2(300, 26);
        float fraction = MathUtils.Clamp(_displayedHealth / player.MaxHealth, 0f, 1f);

        renderer.FillRectangle(origin, size, new Color(30, 30, 38));
        // Fill colour Lerps red → green with remaining health.
        Color healthColor = ColorUtils.Lerp(new Color(210, 60, 60), new Color(80, 210, 110), fraction);
        renderer.FillRectangle(origin, new Vector2(size.X * fraction, size.Y), healthColor);
        renderer.DrawRectangleOutline(origin, size, 2f, new Color(200, 210, 220));
        renderer.DrawText($"HP  {(int)_displayedHealth} / {(int)player.MaxHealth}",
            origin + new Vector2(8, 3), Color.White);
    }

    private static void DrawLives(IRenderer renderer, Player player)
    {
        var start = new Vector2(24, 60);
        renderer.DrawText("LIVES", start, new Color(200, 210, 220));
        for (int i = 0; i < player.Lives; i++)
            renderer.FillCircle(start + new Vector2(76 + i * 26, 9), 8f, new Color(90, 220, 120));
    }

    private void DrawScore(IRenderer renderer, ScoreTracker score)
    {
        string text = $"SCORE  {(int)_displayedScore}";
        Vector2 measured = renderer.MeasureText(text);
        renderer.DrawText(text, new Vector2(renderer.ScreenWidth - measured.X - 24, 24), Color.White);

        string kills = $"KILLS  {score.EnemiesDefeated}";
        Vector2 km = renderer.MeasureText(kills);
        renderer.DrawText(kills, new Vector2(renderer.ScreenWidth - km.X - 24, 50), new Color(180, 190, 205));
    }

    private static void DrawTimer(IRenderer renderer, DifficultyDirector difficulty)
    {
        int totalSeconds = (int)difficulty.Elapsed;
        string time = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        renderer.DrawTextCentered(time, new Vector2(renderer.ScreenWidth / 2f, 30), Color.White);
    }

    private static void DrawDifficultyMeter(IRenderer renderer, DifficultyDirector difficulty)
    {
        var origin = new Vector2(renderer.ScreenWidth / 2f - 90, 50);
        var size = new Vector2(180, 8);
        renderer.FillRectangle(origin, size, new Color(30, 30, 38));
        Color color = ColorUtils.Lerp(new Color(80, 150, 230), new Color(230, 90, 70), difficulty.Intensity);
        renderer.FillRectangle(origin, new Vector2(size.X * difficulty.Intensity, size.Y), color);
    }

    private static void DrawActiveEffects(IRenderer renderer, Player player)
    {
        var pos = new Vector2(24, renderer.ScreenHeight - 60);
        renderer.DrawText("POWER-UPS", pos - new Vector2(0, 24), new Color(180, 190, 205));

        int index = 0;
        foreach (KeyValuePair<PlayerEffect, float> effect in player.ActiveEffects)
        {
            float duration = EffectDurations.TryGetValue(effect.Key, out float d) ? d : 1f;
            float fraction = MathUtils.Clamp(effect.Value / duration, 0f, 1f);
            var slot = pos + new Vector2(index * 150, 0);

            renderer.FillRectangle(slot, new Vector2(140, 28), new Color(30, 34, 46));
            renderer.FillRectangle(slot, new Vector2(140 * fraction, 28), new Color(60, 90, 140));
            renderer.DrawRectangleOutline(slot, new Vector2(140, 28), 1.5f, new Color(120, 140, 180));
            renderer.DrawText($"{Label(effect.Key)} {effect.Value:0.0}s", slot + new Vector2(6, 5), Color.White);
            index++;
        }
    }

    private static string Label(PlayerEffect effect) => effect switch
    {
        PlayerEffect.SpeedBoost => "SPD",
        PlayerEffect.RapidFire => "RAPID",
        PlayerEffect.DamageBoost => "DMG",
        PlayerEffect.Shield => "SHIELD",
        _ => effect.ToString()
    };

    private static void DrawControlsHint(IRenderer renderer)
    {
        const string hint = "WASD / Arrows: move    Mouse: aim    Click / Space: shoot";
        Vector2 m = renderer.MeasureText(hint);
        renderer.DrawText(hint, new Vector2(renderer.ScreenWidth - m.X - 24, renderer.ScreenHeight - 34),
            new Color(150, 160, 175));
    }
}
