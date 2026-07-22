using System;

namespace ArenaDefender.Core;

/// <summary>
/// Raised for recoverable, game-specific failures (for example, missing content or
/// an invalid configuration). Using a dedicated type lets the top-level handler and
/// any future callers distinguish the game's own error conditions from unexpected
/// framework or runtime exceptions.
/// </summary>
public sealed class GameException : Exception
{
    public GameException(string message) : base(message) { }
    public GameException(string message, Exception innerException) : base(message, innerException) { }
}
