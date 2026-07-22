using System;
using ArenaDefender.Core;
using ArenaDefender.Game;

// Application entry point. Boots the MonoGame host that owns the game loop, wrapped
// in a top-level guard: any unhandled exception is written to a crash log before the
// process exits, turning a silent crash into a diagnosable report.
try
{
    using var game = new ArenaDefenderHost();
    game.Run();
}
catch (Exception ex)
{
    CrashLogger.Write(ex);
    throw; // preserve the failing exit code after logging
}
