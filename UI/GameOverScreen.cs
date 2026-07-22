using ArenaDefender.Core;
using Color = Microsoft.Xna.Framework.Color;
using ArenaDefender.Rendering;
using ArenaDefender.Systems;

namespace ArenaDefender.UI;

/// <summary>
/// The end-of-run screen: shows the final score, run statistics and the best score
/// so far, with a button to play again. Returns true when the player restarts.
/// </summary>
public sealed class GameOverScreen
{
    private readonly Button _restartButton;

    public GameOverScreen(int screenWidth, int screenHeight)
    {
        _restartButton = new Button("PLAY AGAIN",
            new Vector2(screenWidth / 2f, screenHeight * 0.66f),
            new Vector2(260, 60));
    }

    public bool Update(InputState input, float deltaTime) => _restartButton.Update(input, deltaTime);

    public void Draw(IRenderer renderer, ScoreTracker score, float survivalSeconds, int bestScore)
    {
        float cx = renderer.ScreenWidth / 2f;

        renderer.DrawTextCentered("GAME OVER", new Vector2(cx, renderer.ScreenHeight * 0.26f),
            new Color(235, 90, 80), FontSize.Title);

        int seconds = (int)survivalSeconds;
        string time = $"{seconds / 60:00}:{seconds % 60:00}";

        renderer.DrawTextCentered($"Final Score:  {score.Score}",
            new Vector2(cx, renderer.ScreenHeight * 0.40f), Color.White);
        renderer.DrawTextCentered($"Enemies Defeated:  {score.EnemiesDefeated}      Survived:  {time}",
            new Vector2(cx, renderer.ScreenHeight * 0.47f), new Color(190, 200, 215));
        renderer.DrawTextCentered($"Best Score:  {bestScore}",
            new Vector2(cx, renderer.ScreenHeight * 0.54f), new Color(255, 220, 120));

        _restartButton.Draw(renderer);
        renderer.DrawTextCentered("Press ENTER or click PLAY AGAIN",
            new Vector2(cx, renderer.ScreenHeight * 0.76f), new Color(170, 180, 195));
    }
}
