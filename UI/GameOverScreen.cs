using ArenaDefender.Core;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;
using Color = Microsoft.Xna.Framework.Color;

namespace ArenaDefender.UI;

/// <summary>
/// The end-of-run screen: final score, run statistics and best score on a framed
/// panel, with a button to play again. Returns true when the player restarts.
/// </summary>
public sealed class GameOverScreen
{
    private readonly Button _restartButton;
    private readonly int _width;
    private readonly Vector2 _panelPos;
    private readonly Vector2 _panelSize;
    private readonly Vector2 _content;       // top-left of the usable area inside the frame
    private readonly Vector2 _contentSize;

    /// <summary>Lays the results screen out for the given window size.</summary>
    /// <param name="screenWidth">Window width in pixels.</param>
    /// <param name="screenHeight">Window height in pixels.</param>
    public GameOverScreen(int screenWidth, int screenHeight)
    {
        _width = screenWidth;
        _panelSize = new Vector2(700, 512);
        _panelPos = new Vector2(screenWidth / 2f - _panelSize.X / 2f, screenHeight / 2f - _panelSize.Y / 2f);
        _content = PanelMetrics.ContentOrigin(_panelPos, _panelSize);
        _contentSize = PanelMetrics.ContentSize(_panelSize);
        // Sits below the last statistic row (at +268) with a clear gap: the button is
        // 68 tall, so its top edge lands at +306.
        _restartButton = new Button("PLAY AGAIN", new Vector2(screenWidth / 2f, _content.Y + 340f),
                                    new Vector2(288, 68));
    }

    /// <summary>Updates the PLAY AGAIN button and reports whether a new run was requested.</summary>
    /// <param name="input">This frame's input snapshot.</param>
    /// <param name="deltaTime">Elapsed seconds since the previous frame.</param>
    /// <returns>True on the frame the player restarts.</returns>
    public bool Update(InputState input, float deltaTime) => _restartButton.Update(input, deltaTime);

    /// <summary>Draws the final score, run statistics, best score and the restart button.</summary>
    /// <param name="renderer">Drawing abstraction to render through.</param>
    /// <param name="score">Score tracker holding the run's final score and kill count.</param>
    /// <param name="survivalSeconds">How long the run lasted.</param>
    /// <param name="bestScore">Best score across the session, for comparison.</param>
    public void Draw(IRenderer renderer, ScoreTracker score, float survivalSeconds, int bestScore)
    {
        float cx = _width / 2f;
        float top = _content.Y;

        renderer.DrawGlow(new Vector2(cx, top + 60f), 320f, ColorUtils.WithAlpha(new Color(220, 90, 70), 0.22f));
        renderer.FillRectangle(_panelPos + new Vector2(0f, 6f), _panelSize,
            ColorUtils.WithAlpha(Color.Black, 0.18f));
        renderer.DrawPanel(_panelPos, _panelSize, Color.White);

        TextLayout.DrawFitted(renderer, "GAME OVER", new Vector2(cx, top + 44f),
            new Color(198, 66, 54), _contentSize.X, FontSize.Title);

        int seconds = (int)survivalSeconds;
        string time = $"{seconds / 60:00}:{seconds % 60:00}";

        // Final score gets its own emphasised line, then the run's details are laid out
        // as label/value rows so the numbers line up in a column.
        TextLayout.DrawFitted(renderer, $"{score.Score}", new Vector2(cx, top + 116f),
            new Color(150, 100, 30), _contentSize.X * 0.8f, FontSize.Title);
        TextLayout.DrawFitted(renderer, "FINAL SCORE", new Vector2(cx, top + 158f),
            new Color(120, 104, 96), _contentSize.X * 0.6f);

        float rowLeft = _content.X + _contentSize.X * 0.16f;
        float rowRight = _content.X + _contentSize.X * 0.84f;
        StatRow(renderer, "Enemies defeated", $"{score.EnemiesDefeated}", rowLeft, rowRight, top + 204f);
        StatRow(renderer, "Survived", time, rowLeft, rowRight, top + 236f);
        StatRow(renderer, "Best score", $"{bestScore}", rowLeft, rowRight, top + 268f);

        _restartButton.Draw(renderer);
        TextLayout.DrawFitted(renderer, "Press ENTER or click PLAY AGAIN", new Vector2(cx, top + 412f),
            new Color(110, 92, 78), _contentSize.X * 0.86f);
    }

    /// <summary>Draws one label/value statistic row with the label left and value right.</summary>
    private static void StatRow(IRenderer renderer, string label, string value,
                                float left, float right, float centerY)
    {
        TextLayout.DrawLeft(renderer, label, left, centerY, new Color(96, 82, 70));
        TextLayout.DrawRight(renderer, value, right, centerY, new Color(56, 46, 40));
    }
}
