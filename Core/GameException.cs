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
    /// <summary>Creates the exception with an actionable message.</summary>
    /// <param name="message">Description of what failed and, where useful, how to fix it.</param>
    public GameException(string message) : base(message) { }

    /// <summary>Creates the exception wrapping the underlying cause.</summary>
    /// <param name="message">Description of what failed.</param>
    /// <param name="innerException">The original exception that triggered this failure.</param>
    public GameException(string message, Exception innerException) : base(message, innerException) { }
}
