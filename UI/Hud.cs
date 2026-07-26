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
/// Draws the in-game heads-up display on framed wooden panels: an animated health bar
/// with heart-icon lives, score/kills, a survival timer with difficulty meter, an XP
/// bar, active power-up pills, and an icon-based controls hint.
/// </summary>
/// <remarks>
/// Every element is positioned inside a panel's real content area, obtained from
/// <see cref="PanelMetrics"/>, and rows are measured with <c>MeasureText</c> rather than
/// offset by hand — so labels can never slide under the frame or collide with the icons
/// that follow them. Health, score and XP all ease toward their true values with Lerp,
/// and damage leaves a "chip" trail that drains a moment later.
/// </remarks>
public sealed class Hud
{
    // Dark "ink" text reads on the cream panel; the panel is drawn at full colour.
    private static readonly Color Ink = new(56, 46, 40);
    private static readonly Color TextColor = Ink;
    private static readonly Color Dim = new(120, 104, 96);
    private static readonly Color Accent = new(150, 110, 60);
    private static readonly Color PanelBg = Color.White;
    private static readonly Color BarWell = new(24, 22, 30);

    private const float TopY = 16f;          // shared top edge for the three top panels
    private const float Gap = 12f;           // vertical gap between stacked rows
    private const float BarHeight = 26f;
    private const float HealthPanelHeight = 174f;

    private float _displayedHealth;      // eases toward true health (the solid fill)
    private float _chipHealth;           // trails behind it, draining the damage taken
    private float _displayedScore;
    private float _displayedXp;
    private float _pulse;                // drives the low-health and near-level pulses
    private int _lastLives = -1;
    private float _lifeLostFlash;        // 0..1, pops the hearts when a life is spent

    private static readonly Dictionary<PlayerEffect, float> EffectDurations = new()
    {
        [PlayerEffect.SpeedBoost] = GameBalance.SpeedBoostDuration,
        [PlayerEffect.RapidFire]  = GameBalance.RapidFireDuration,
        [PlayerEffect.DamageBoost] = GameBalance.DamageBoostDuration,
        [PlayerEffect.Shield]     = GameBalance.ShieldDuration,
    };

    private static readonly Dictionary<PlayerEffect, Color> EffectColors = new()
    {
        [PlayerEffect.SpeedBoost] = new Color(120, 210, 255),
        [PlayerEffect.RapidFire]  = new Color(255, 190, 90),
        [PlayerEffect.DamageBoost] = new Color(255, 120, 110),
        [PlayerEffect.Shield]     = new Color(150, 190, 255),
    };

    /// <summary>Snaps the animated readouts to the player's current values for a new run.</summary>
    /// <param name="player">Player whose health the bar is initialised from.</param>
    public void Reset(Player player)
    {
        _displayedHealth = player.Health;
        _chipHealth = player.Health;
        _displayedScore = 0f;
        _displayedXp = 0f;
        _lastLives = player.Lives;
        _lifeLostFlash = 0f;
    }

    /// <summary>
    /// Eases the displayed health, score and XP toward their true values (Lerp) and
    /// advances the chip-damage trail, low-health pulse and life-lost flash.
    /// </summary>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    /// <param name="world">World supplying the player state.</param>
    /// <param name="score">Score tracker supplying the target score.</param>
    public void Update(float deltaTime, World world, ScoreTracker score)
    {
        Player player = world.Player;
        _pulse += deltaTime;

        _displayedHealth = MathUtils.SmoothTowards(_displayedHealth, player.Health, 0.12f, deltaTime);
        _displayedScore = MathUtils.SmoothTowards(_displayedScore, score.Score, 0.25f, deltaTime);

        // Chip damage: the pale trail sits still for a beat, then catches up. Healing
        // snaps it forward so the trail only ever shows damage.
        if (_chipHealth < _displayedHealth) _chipHealth = _displayedHealth;
        else _chipHealth = MathUtils.SmoothTowards(_chipHealth, _displayedHealth, 0.55f, deltaTime);

        if (_lastLives < 0) _lastLives = player.Lives;
        if (player.Lives < _lastLives) _lifeLostFlash = 1f;
        _lastLives = player.Lives;
        _lifeLostFlash = MathUtils.SmoothTowards(_lifeLostFlash, 0f, 0.3f, deltaTime);
    }

    /// <summary>
    /// Draws the whole HUD: health bar, hearts for lives, score and kills, survival
    /// timer, difficulty meter, XP bar and the active power-up indicators.
    /// </summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    /// <param name="world">World supplying the player and its active effects.</param>
    /// <param name="score">Score tracker supplying score and kill count.</param>
    /// <param name="difficulty">Difficulty director supplying elapsed time and intensity.</param>
    /// <param name="levels">Level system supplying the level and XP progress.</param>
    /// <param name="ultimate">Ultimate meter supplying the power bar's charge and state.</param>
    public void Draw(IRenderer renderer, World world, ScoreTracker score, DifficultyDirector difficulty,
                     LevelSystem levels, UltimateSystem ultimate)
    {
        DrawHealthPanel(renderer, world.Player, ultimate);
        DrawScorePanel(renderer, score);
        DrawTimerPanel(renderer, difficulty);
        DrawXpPanel(renderer, levels);
        DrawActiveEffects(renderer, world.Player);
        DrawControlsHint(renderer);
    }

    // ---- Panels --------------------------------------------------------------

    /// <summary>Draws a panel with a soft drop shadow, returning its usable content rect.</summary>
    private static (Vector2 Origin, Vector2 Size) Panel(IRenderer renderer, Vector2 topLeft, Vector2 size,
                                                        Color tint)
    {
        renderer.FillRectangle(topLeft + new Vector2(0f, 4f), size, ColorUtils.WithAlpha(Color.Black, 0.16f));
        renderer.DrawPanel(topLeft, size, tint);
        return (PanelMetrics.ContentOrigin(topLeft, size), PanelMetrics.ContentSize(size));
    }

    /// <summary>Draws text vertically centred on <paramref name="centerY"/>, left-aligned at x.</summary>
    private static void TextLeft(IRenderer renderer, string text, float x, float centerY, Color color)
    {
        Vector2 m = renderer.MeasureText(text);
        renderer.DrawText(text, new Vector2(x, centerY - m.Y * 0.5f), color);
    }

    /// <summary>Draws text vertically centred on <paramref name="centerY"/>, ending at rightX.</summary>
    private static void TextRight(IRenderer renderer, string text, float rightX, float centerY, Color color)
    {
        Vector2 m = renderer.MeasureText(text);
        renderer.DrawText(text, new Vector2(rightX - m.X, centerY - m.Y * 0.5f), color);
    }

    private void DrawHealthPanel(IRenderer renderer, Player player, UltimateSystem ultimate)
    {
        var size = new Vector2(346, HealthPanelHeight);
        (Vector2 origin, Vector2 content) = Panel(renderer, new Vector2(20, TopY), size, PanelBg);

        float fraction = MathUtils.Clamp(_displayedHealth / player.MaxHealth, 0f, 1f);
        float chipFraction = MathUtils.Clamp(_chipHealth / player.MaxHealth, 0f, 1f);

        // Row 1 — health bar. A low-health pulse brightens the fill as it empties.
        var barPos = new Vector2(origin.X, origin.Y);
        var barSize = new Vector2(content.X, BarHeight);
        renderer.FillRectangle(barPos, barSize, BarWell);

        // Chip trail: the health lost a moment ago, draining behind the live value.
        if (chipFraction > fraction)
        {
            var chipStart = new Vector2(barPos.X + barSize.X * fraction, barPos.Y);
            var chipSize = new Vector2(barSize.X * (chipFraction - fraction), barSize.Y);
            renderer.FillRectangle(chipStart, chipSize, new Color(240, 190, 120));
        }

        Color health = ColorUtils.Lerp(new Color(214, 66, 66), new Color(96, 214, 120), fraction);
        if (fraction < 0.3f)
        {
            float beat = 0.5f + 0.5f * MathF.Sin(_pulse * 7f);
            health = ColorUtils.Lerp(health, new Color(255, 150, 150), beat * (1f - fraction / 0.3f));
            renderer.DrawGlow(barPos + barSize * 0.5f, barSize.X * 0.55f,
                ColorUtils.WithAlpha(new Color(230, 70, 70), 0.18f * beat));
        }
        renderer.FillRectangle(barPos, new Vector2(barSize.X * fraction, barSize.Y), health);

        // A lighter band along the top of the fill gives the bar some depth.
        if (fraction > 0.01f)
            renderer.FillRectangle(barPos, new Vector2(barSize.X * fraction, barSize.Y * 0.34f),
                ColorUtils.WithAlpha(Color.White, 0.18f));

        renderer.DrawRectangleOutline(barPos, barSize, 2f, ColorUtils.WithAlpha(Accent, 0.75f));
        renderer.DrawTextCentered($"{(int)MathF.Ceiling(_displayedHealth)} / {(int)player.MaxHealth}",
            barPos + barSize * 0.5f, Color.White);

        // Row 2 — "LIVES" then hearts, both centred on the same line. The hearts start
        // after the measured label, so the two can never overlap.
        const float heartSize = 26f;
        const float heartStep = 30f;
        float rowY = barPos.Y + barSize.Y + Gap + heartSize * 0.5f;
        const string livesLabel = "LIVES";
        TextLeft(renderer, livesLabel, origin.X, rowY, Dim);

        float heartsX = origin.X + renderer.MeasureText(livesLabel).X + 16f;
        float pop = 1f + 0.35f * _lifeLostFlash;
        for (int i = 0; i < GameBalance.PlayerStartLives; i++)
        {
            bool filled = i < player.Lives;
            string sprite = filled ? "heart_full" : "heart_empty";
            // Only the heart that was just lost pops; the rest stay steady.
            float scale = !filled && i == player.Lives ? pop : 1f;
            Color tint = ColorUtils.Lerp(Color.White, new Color(255, 120, 120), !filled ? _lifeLostFlash : 0f);
            renderer.DrawSprite(sprite, new Vector2(heartsX + heartSize * 0.5f + i * heartStep, rowY),
                0f, heartSize * scale, tint);
        }

        // Row 3 — the ultimate's power meter, pinned to the bottom of the content area.
        DrawPowerBar(renderer, ultimate, origin, content);
    }

    /// <summary>
    /// Draws the ultimate's charge meter. While filling it shows the percentage; once
    /// full it pulses and swaps the readout for the key prompt, and while the blades are
    /// out it shows the time remaining instead.
    /// </summary>
    private void DrawPowerBar(IRenderer renderer, UltimateSystem ultimate, Vector2 origin, Vector2 content)
    {
        const float barHeight = 20f;
        var barPos = new Vector2(origin.X, origin.Y + content.Y - barHeight);
        var barSize = new Vector2(content.X, barHeight);

        float fill = ultimate.IsActive
            ? ultimate.ActiveRemaining / GameBalance.UltimateDuration
            : ultimate.Charge;

        renderer.FillRectangle(barPos, barSize, BarWell);

        Color color;
        string label;
        if (ultimate.IsActive)
        {
            color = new Color(150, 225, 255);
            label = $"UNLEASHED  {ultimate.ActiveRemaining:0.0}s";
        }
        else if (ultimate.IsReady)
        {
            // Full: a bright pulse plus the key prompt makes the ability discoverable.
            float beat = 0.5f + 0.5f * MathF.Sin(_pulse * 7f);
            color = ColorUtils.Lerp(new Color(120, 200, 255), new Color(230, 250, 255), beat);
            label = "PRESS  SPACE";
            renderer.DrawGlow(barPos + barSize * 0.5f, barSize.X * 0.55f,
                ColorUtils.WithAlpha(new Color(150, 220, 255), 0.28f * beat));
        }
        else
        {
            color = new Color(90, 150, 210);
            label = $"POWER  {(int)(ultimate.Charge * 100f)}%";
        }

        renderer.FillRectangle(barPos, new Vector2(barSize.X * MathUtils.Clamp(fill, 0f, 1f), barSize.Y), color);
        if (fill > 0.01f)
            renderer.FillRectangle(barPos, new Vector2(barSize.X * fill, barSize.Y * 0.34f),
                ColorUtils.WithAlpha(Color.White, 0.2f));

        renderer.DrawRectangleOutline(barPos, barSize, 2f, ColorUtils.WithAlpha(Accent, 0.7f));
        renderer.DrawTextCentered(label, barPos + barSize * 0.5f,
            ultimate.IsReady && !ultimate.IsActive ? new Color(20, 40, 60) : Color.White,
            FontSize.Normal, 0.8f);
    }

    private void DrawScorePanel(IRenderer renderer, ScoreTracker score)
    {
        var size = new Vector2(312, 126);
        var topLeft = new Vector2(renderer.ScreenWidth - size.X - 20, TopY);
        (Vector2 origin, Vector2 content) = Panel(renderer, topLeft, size, PanelBg);

        float rightX = origin.X + content.X;
        float rowH = content.Y / 2f;

        // Label left, value right, on a shared baseline — a clean two-column readout.
        TextLeft(renderer, "SCORE", origin.X, origin.Y + rowH * 0.5f, Dim);
        TextRight(renderer, $"{(int)_displayedScore}", rightX, origin.Y + rowH * 0.5f, new Color(150, 100, 30));

        TextLeft(renderer, "KILLS", origin.X, origin.Y + rowH * 1.5f, Dim);
        TextRight(renderer, $"{score.EnemiesDefeated}", rightX, origin.Y + rowH * 1.5f, TextColor);
    }

    private static void DrawTimerPanel(IRenderer renderer, DifficultyDirector difficulty)
    {
        var size = new Vector2(226, 96);
        var topLeft = new Vector2(renderer.ScreenWidth / 2f - size.X / 2f, TopY);
        (Vector2 origin, Vector2 content) = Panel(renderer, topLeft, size, PanelBg);

        int totalSeconds = (int)difficulty.Elapsed;
        string time = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";

        const float meterHeight = 10f;
        float timeCenterY = origin.Y + (content.Y - meterHeight - Gap) * 0.5f;
        renderer.DrawTextCentered(time, new Vector2(origin.X + content.X * 0.5f, timeCenterY), Ink);

        var meter = new Vector2(origin.X, origin.Y + content.Y - meterHeight);
        var meterSize = new Vector2(content.X, meterHeight);
        renderer.FillRectangle(meter, meterSize, BarWell);
        Color color = ColorUtils.Lerp(new Color(80, 180, 230), new Color(230, 90, 70), difficulty.Intensity);
        renderer.FillRectangle(meter, new Vector2(meterSize.X * difficulty.Intensity, meterSize.Y), color);
        renderer.DrawRectangleOutline(meter, meterSize, 1.5f, ColorUtils.WithAlpha(Accent, 0.5f));
    }

    private void DrawXpPanel(IRenderer renderer, LevelSystem levels)
    {
        var size = new Vector2(600, 62);
        var topLeft = new Vector2(renderer.ScreenWidth / 2f - size.X / 2f, renderer.ScreenHeight - size.Y - 20f);
        (Vector2 origin, Vector2 content) = Panel(renderer, topLeft, size, PanelBg);

        float centerY = origin.Y + content.Y * 0.5f;

        // "LV n" on the left; the bar begins after the measured label plus a gap, so a
        // two-digit level can never push the text into the bar.
        string lv = $"LV {levels.Level}";
        TextLeft(renderer, lv, origin.X, centerY, new Color(70, 130, 55));
        float barX = origin.X + renderer.MeasureText(lv).X + 16f;

        float target = MathUtils.Clamp(levels.Fraction, 0f, 1f);
        if (target < _displayedXp - 0.25f) _displayedXp = 0f;      // snap on level roll-over
        _displayedXp = MathUtils.SmoothTowards(_displayedXp, target, 0.25f, 1f / 60f);

        const float barHeight = 18f;
        var bar = new Vector2(barX, centerY - barHeight * 0.5f);
        var barSize = new Vector2(origin.X + content.X - barX, barHeight);
        renderer.FillRectangle(bar, barSize, BarWell);

        Color xpColor = new(120, 224, 120);
        if (_displayedXp > 0.8f)
        {
            // Close to levelling: the fill brightens rhythmically to draw the eye.
            float beat = 0.5f + 0.5f * MathF.Sin(_pulse * 6f);
            xpColor = ColorUtils.Lerp(xpColor, new Color(220, 255, 180), beat * (_displayedXp - 0.8f) / 0.2f);
        }
        var fillSize = new Vector2(barSize.X * _displayedXp, barSize.Y);
        renderer.FillRectangle(bar, fillSize, xpColor);
        if (_displayedXp > 0.01f)
            renderer.FillRectangle(bar, new Vector2(fillSize.X, barSize.Y * 0.34f),
                ColorUtils.WithAlpha(Color.White, 0.2f));

        renderer.DrawRectangleOutline(bar, barSize, 1.5f, ColorUtils.WithAlpha(Accent, 0.6f));
        renderer.DrawTextCentered($"{levels.Xp} / {levels.XpToNext}", bar + barSize * 0.5f,
            ColorUtils.WithAlpha(Color.White, 0.9f));
    }

    private static void DrawActiveEffects(IRenderer renderer, Player player)
    {
        var pos = new Vector2(20, TopY + HealthPanelHeight + Gap);
        int index = 0;

        foreach (KeyValuePair<PlayerEffect, float> effect in player.ActiveEffects)
        {
            float duration = EffectDurations.TryGetValue(effect.Key, out float d) ? d : 1f;
            float fraction = MathUtils.Clamp(effect.Value / duration, 0f, 1f);
            Color tint = EffectColors.TryGetValue(effect.Key, out Color c) ? c : new Color(200, 200, 220);

            string label = $"{Label(effect.Key)}  {effect.Value:0.0}s";
            Vector2 text = renderer.MeasureText(label);

            // Pills are flat chips rather than framed panels: the wooden frame's border
            // scales with the panel's shorter side, which would leave a short pill almost
            // entirely border. A chip stays compact and sizes itself to its own label.
            const float dot = 12f;
            const float padX = 12f;
            const float padY = 7f;
            const float timerHeight = 3f;
            var size = new Vector2(padX * 2f + dot + 8f + text.X,
                                   padY * 2f + text.Y + timerHeight + 4f);
            var slot = pos + new Vector2(0, index * (size.Y + 8f));

            renderer.FillRectangle(slot + new Vector2(0f, 3f), size, ColorUtils.WithAlpha(Color.Black, 0.20f));
            renderer.FillRectangle(slot, size, new Color(246, 242, 234));
            renderer.DrawRectangleOutline(slot, size, 2f, ColorUtils.WithAlpha(tint, 0.9f));

            float textY = slot.Y + padY;
            renderer.FillCircle(new Vector2(slot.X + padX + dot * 0.5f, textY + text.Y * 0.5f), dot * 0.5f, tint);
            renderer.DrawText(label, new Vector2(slot.X + padX + dot + 8f, textY), Ink);

            // Remaining-time bar pinned just inside the bottom edge.
            var timer = new Vector2(slot.X + padX, slot.Y + size.Y - padY - timerHeight + 2f);
            var timerSize = new Vector2(size.X - padX * 2f, timerHeight);
            renderer.FillRectangle(timer, timerSize, ColorUtils.WithAlpha(BarWell, 0.30f));
            renderer.FillRectangle(timer, new Vector2(timerSize.X * fraction, timerHeight), tint);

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

    private static void DrawControlsHint(IRenderer renderer)
    {
        // Laid out left-to-right from a measured total width, right-aligned above the XP
        // panel. Firing is automatic, so the hint advertises aim and the ultimate key.
        const float iconSize = 30f;
        const float labelGap = 8f;
        const float itemGap = 20f;
        const string moveLabel = "Move";
        const string aimLabel = "Aim";
        const string powerLabel = "Power";
        const string capLabel = "SPACE";
        const float capScale = 0.7f;

        Color labelColor = new(228, 224, 214);
        float centerY = renderer.ScreenHeight - 62f - 20f - 26f;

        Vector2 move = renderer.MeasureText(moveLabel);
        Vector2 aim = renderer.MeasureText(aimLabel);
        Vector2 power = renderer.MeasureText(powerLabel);
        Vector2 cap = renderer.MeasureText(capLabel) * capScale;
        var capSize = new Vector2(cap.X + 14f, cap.Y + 8f);

        float width = iconSize + labelGap + move.X + itemGap
                    + iconSize + labelGap + aim.X + itemGap
                    + capSize.X + labelGap + power.X;
        float x = renderer.ScreenWidth - 24f - width;

        // A soft backing keeps the hint legible over the arena, which is the same
        // green the text would otherwise sit on.
        renderer.FillRectangle(new Vector2(x - 12f, centerY - 22f), new Vector2(width + 24f, 44f),
            ColorUtils.WithAlpha(new Color(20, 26, 20), 0.34f));

        renderer.DrawSprite("key_kbd", new Vector2(x + iconSize * 0.5f, centerY), 0f, iconSize, Color.White);
        x += iconSize + labelGap;
        renderer.DrawText(moveLabel, new Vector2(x, centerY - move.Y * 0.5f), labelColor);
        x += move.X + itemGap;

        renderer.DrawSprite("key_mouse", new Vector2(x + iconSize * 0.5f, centerY), 0f, iconSize, Color.White);
        x += iconSize + labelGap;
        renderer.DrawText(aimLabel, new Vector2(x, centerY - aim.Y * 0.5f), labelColor);
        x += aim.X + itemGap;

        // A small key cap stands in for the missing "space bar" sprite.
        var capPos = new Vector2(x, centerY - capSize.Y * 0.5f);
        renderer.FillRectangle(capPos, capSize, ColorUtils.WithAlpha(new Color(236, 232, 224), 0.92f));
        renderer.DrawRectangleOutline(capPos, capSize, 2f, new Color(90, 78, 66));
        renderer.DrawTextCentered(capLabel, capPos + capSize * 0.5f, Ink, FontSize.Normal, capScale);
        x += capSize.X + labelGap;
        renderer.DrawText(powerLabel, new Vector2(x, centerY - power.Y * 0.5f), labelColor);
    }
}
