namespace ArenaDefender.Game;

/// <summary>The top-level screens/phases the game moves between.</summary>
public enum GameState
{
    /// <summary>Title screen, waiting for the player to begin.</summary>
    Start,
    /// <summary>The simulation is running.</summary>
    Playing,
    /// <summary>Play is paused while the player picks one of three level-up upgrades.</summary>
    ChoosingUpgrade,
    /// <summary>All lives are spent; the results screen is showing.</summary>
    GameOver
}
