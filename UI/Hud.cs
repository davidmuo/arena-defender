using System.Collections.Generic;
using ArenaDefender.Config;
using ArenaDefender.Core;
using ArenaDefender.Entities;
using ArenaDefender.Game;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// Draws the in-game heads-up display on framed wooden panels: an animated health
/// bar with heart-icon lives, score/kills, a survival timer with difficulty meter,
/// an XP bar, active power-up pills, and an icon-based controls hint. The health
/// bar, score and XP all ease toward their true values with Lerp.
/// </summary>
public sealed class Hud
{
    // Dark "ink" text reads on the cream panel; the panel is drawn at full colour.
    private static readonly Color Ink = new(56, 46, 40);
    private static readonly Color TextColor = Ink;
    private static readonly Color Dim = new(120, 104, 96);
    private static readonly Color Accent = new(150, 110, 60);
    private static readonly Color PanelBg = Color.White;

    private float _displayedHealth;
    private float _displayedScore;
    private float _displayedXp;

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

    public void Update(float deltaTime, World world, ScoreTracker score)
    {
        _displayedHealth = MathUtils.SmoothTowards(_displayedHealth, world.Player.Health, 0.2f, deltaTime);
        _displayedScore = MathUtils.SmoothTowards(_displayedScore, score.Score, 0.25f, deltaTime);
    }

    public void Draw(IRenderer renderer, World world, ScoreTracker score, DifficultyDirector difficulty,
                     LevelSystem levels)
    {
        DrawHealthPanel(renderer, world.Player);
        DrawScorePanel(renderer, score);
        DrawTimerPanel(renderer, difficulty);
        DrawXpPanel(renderer, levels);
        DrawActiveEffects(renderer, world.Player);
        DrawControlsHint(renderer);
    }

    private const float TopY = 16f;   // shared top edge for the three top panels

    private void DrawHealthPanel(IRenderer renderer, Player player)
    {
        var origin = new Vector2(20, TopY);
        var panel = new Vector2(330, 112);
        renderer.DrawPanel(origin, panel, PanelBg);

        // Health bar with the value centred on it.
        var barPos = new Vector2(origin.X + 24, origin.Y + 26);
        var barSize = new Vector2(panel.X - 48, 26);
        float fraction = MathUtils.Clamp(_displayedHealth / player.MaxHealth, 0f, 1f);
        renderer.FillRectangle(barPos, barSize, new Color(14, 18, 28));
        Color health = ColorUtils.Lerp(new Color(214, 66, 66), new Color(96, 214, 120), fraction);
        renderer.FillRectangle(barPos, new Vector2(barSize.X * fraction, barSize.Y), health);
        renderer.DrawRectangleOutline(barPos, barSize, 2f, ColorUtils.WithAlpha(Accent, 0.7f));
        renderer.DrawTextCentered($"{(int)_displayedHealth} / {(int)player.MaxHealth}",
            barPos + barSize * 0.5f, Color.White);

        // Lives: label on the left, hearts to the right, vertically centred.
        float rowY = origin.Y + 82;
        renderer.DrawText("LIVES", new Vector2(origin.X + 24, rowY - 10), Dim);
        for (int i = 0; i < GameBalance.PlayerStartLives; i++)
        {
            string sprite = i < player.Lives ? "heart_full" : "heart_empty";
            renderer.DrawSprite(sprite, new Vector2(origin.X + 132 + i * 32, rowY), 0f, 26f, Color.White);
        }
    }

    private void DrawScorePanel(IRenderer renderer, ScoreTracker score)
    {
        var panel = new Vector2(300, 112);
        var origin = new Vector2(renderer.ScreenWidth - panel.X - 20, TopY);
        renderer.DrawPanel(origin, panel, PanelBg);

        float rightX = origin.X + panel.X - 26;
        DrawRightText(renderer, $"SCORE  {(int)_displayedScore}", rightX, origin.Y + 32, new Color(150, 100, 30));
        DrawRightText(renderer, $"KILLS  {score.EnemiesDefeated}", rightX, origin.Y + 66, TextColor);
    }

    private static void DrawTimerPanel(IRenderer renderer, DifficultyDirector difficulty)
    {
        var panel = new Vector2(210, 84);
        var origin = new Vector2(renderer.ScreenWidth / 2f - panel.X / 2f, TopY);
        renderer.DrawPanel(origin, panel, PanelBg);

        int totalSeconds = (int)difficulty.Elapsed;
        string time = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        renderer.DrawTextCentered(time, new Vector2(renderer.ScreenWidth / 2f, origin.Y + 30), Ink);

        var meter = new Vector2(origin.X + 26, origin.Y + 58);
        var meterSize = new Vector2(panel.X - 52, 8);
        renderer.FillRectangle(meter, meterSize, new Color(14, 18, 28));
        Color color = ColorUtils.Lerp(new Color(80, 180, 230), new Color(230, 90, 70), difficulty.Intensity);
        renderer.FillRectangle(meter, new Vector2(meterSize.X * difficulty.Intensity, meterSize.Y), color);
    }

    private void DrawXpPanel(IRenderer renderer, LevelSystem levels)
    {
        var panel = new Vector2(560, 44);
        var origin = new Vector2(renderer.ScreenWidth / 2f - panel.X / 2f, renderer.ScreenHeight - 66);
        renderer.DrawPanel(origin, panel, PanelBg);

        // "LV n" on the left; the bar starts after it (measured, so it never overlaps).
        string lv = $"LV {levels.Level}";
        renderer.DrawText(lv, new Vector2(origin.X + 20, origin.Y + 13), new Color(70, 130, 55));
        float barX = origin.X + 22 + renderer.MeasureText(lv).X + 18;

        var bar = new Vector2(barX, origin.Y + 15);
        var barSize = new Vector2(origin.X + panel.X - 22 - barX, 15);
        float target = MathUtils.Clamp(levels.Fraction, 0f, 1f);
        if (target < _displayedXp - 0.25f) _displayedXp = 0f;      // snap on level roll-over
        _displayedXp = MathUtils.SmoothTowards(_displayedXp, target, 0.25f, 1f / 60f);
        renderer.FillRectangle(bar, barSize, new Color(14, 18, 28));
        renderer.FillRectangle(bar, new Vector2(barSize.X * _displayedXp, barSize.Y), new Color(120, 224, 120));
        renderer.DrawRectangleOutline(bar, barSize, 1.5f, ColorUtils.WithAlpha(Accent, 0.6f));
    }

    private static void DrawActiveEffects(IRenderer renderer, Player player)
    {
        var pos = new Vector2(20, 144);   // just below the health panel
        int index = 0;
        foreach (KeyValuePair<PlayerEffect, float> effect in player.ActiveEffects)
        {
            float duration = EffectDurations.TryGetValue(effect.Key, out float d) ? d : 1f;
            float fraction = MathUtils.Clamp(effect.Value / duration, 0f, 1f);
            var slot = pos + new Vector2(0, index * 34);

            var size = new Vector2(190, 30);
            renderer.DrawPanel(slot, size, new Color(210, 230, 245));
            renderer.FillRectangle(slot + new Vector2(10, 21), new Vector2((size.X - 20) * fraction, 4),
                new Color(120, 200, 240));
            renderer.DrawText($"{Label(effect.Key)}  {effect.Value:0.0}s", slot + new Vector2(12, 5), Ink);
            index++;
        }
    }

    private static string Label(PlayerEffect effect) => effect switch
    {
        PlayerEffect.SpeedBoost => "SPEED",
        PlayerEffect.RapidFire => "RAPID",
        PlayerEffect.DamageBoost => "DAMAGE",
        PlayerEffect.Shield => "SHIELD",
        _ => effect.ToString()
    };

    private void DrawControlsHint(IRenderer renderer)
    {
        float y = renderer.ScreenHeight - 84;
        float x = renderer.ScreenWidth - 250;
        renderer.DrawSprite("key_kbd", new Vector2(x, y), 0f, 30f, Color.White);
        renderer.DrawText("Move", new Vector2(x + 22, y - 10), Dim);
        renderer.DrawSprite("key_mouse", new Vector2(x + 118, y), 0f, 30f, Color.White);
        renderer.DrawText("Aim / Fire", new Vector2(x + 138, y - 10), Dim);
    }

    private static void DrawRightText(IRenderer renderer, string text, float rightX, float y, Color color)
    {
        Vector2 m = renderer.MeasureText(text);
        renderer.DrawText(text, new Vector2(rightX - m.X, y), color);
    }
}
