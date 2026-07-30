# Arena Defender — Submission

**Student:** Muotoh-Francis David
**Project:** Arena Defender — a 2D survival game built in C# with MonoGame

---

## Deliverable links

| Deliverable | Link |
| --- | --- |
| **GitHub repository** (code + tests) | <https://github.com/davidmuo/arena-defender> |
| **Application Design Document** (architecture) | [docs/ARCHITECTURE.md](https://github.com/davidmuo/arena-defender/blob/main/docs/ARCHITECTURE.md) |
| **Testing Strategy** | [docs/TESTING.md](https://github.com/davidmuo/arena-defender/blob/main/docs/TESTING.md) |
| **Unit tests folder** | [UnitTests/](https://github.com/davidmuo/arena-defender/tree/main/UnitTests) |
| **README** (description, how to play, how to run) | [README.md](https://github.com/davidmuo/arena-defender/blob/main/README.md) |
| **Combined technical report** (optional reading — the two documents above in one file) | [docs/REPORT.md](https://github.com/davidmuo/arena-defender/blob/main/docs/REPORT.md) |
| **Video demonstration** (10–15 min gameplay + code walkthrough) | `<< PASTE YOUR VIDEO LINK HERE — make sure sharing is set to "anyone with the link" >>` |

---

## How to run the project

Requirements: the **.NET 10 SDK**.

```bash
git clone https://github.com/davidmuo/arena-defender.git
cd arena-defender

dotnet tool restore                          # restores the MonoGame content builder (first time only)
dotnet run --project ArenaDefender.csproj    # builds and launches the game

dotnet test                                  # runs the 99-case xUnit suite
```

---

## Requirements checklist

| # | Requirement | Where it is implemented |
| --- | --- | --- |
| 1 | **Player system** — keyboard movement, health, score, lives, sprite | [Entities/Player.cs](../Entities/Player.cs) — WASD/arrows, 100 HP, 3 lives, i-frames, animated sprite |
| 2 | **Enemy system** — continuous spawning, ≥2 types | [Entities/Enemies/](../Entities/Enemies/) — **4** types (Chaser, Dasher, Brute, Turret), spawned by [EnemySpawner.cs](../Systems/EnemySpawner.cs) |
| 3 | **Projectile / attack system** | [Weapon.cs](../Entities/Weapon.cs), [Projectile.cs](../Entities/Projectile.cs) — automatic cooldown-governed volleys, multi-shot spread, pierce; turrets fire back. Second attack mode: the charged ultimate ([UltimateSystem.cs](../Systems/UltimateSystem.cs), [OrbitingBlade.cs](../Entities/OrbitingBlade.cs)) |
| 4 | **Collision system** — player↔enemies, projectiles↔enemies, player↔pickups | [Systems/CollisionSystem.cs](../Systems/CollisionSystem.cs) — plus enemy shots↔player and shots↔barrels |
| 5 | **Power-up system** — ≥1 power-up | [Entities/PowerUps/](../Entities/PowerUps/) — **5**: Heal, Speed, Rapid Fire, Damage, Shield |
| 6 | **Scoring system**, displayed in-game | [Systems/ScoreTracker.cs](../Systems/ScoreTracker.cs) — kills + pickups + survival time, shown live on the HUD |
| 7 | **User interface** — start screen with title and Play button, health, score, lives, game-over screen | [UI/](../UI/) — [StartScreen.cs](../UI/StartScreen.cs), [Hud.cs](../UI/Hud.cs), [GameOverScreen.cs](../UI/GameOverScreen.cs), [UpgradeScreen.cs](../UI/UpgradeScreen.cs) |
| 8a | **Distance** | Circle collisions ([Interfaces.cs](../Core/Interfaces.cs)), pickup/magnet ranges, turret targeting range |
| 8b | **Direction & vectors** | Player movement, enemy homing, projectile velocity, multi-shot spread |
| 8c | **Algebra** | Health/damage clamping, stacked stat multipliers, XP curve, difficulty scaling, barrel blast falloff, trauma² shake |
| 8d | **Dot product** | Turret field-of-view cone: fires only when `Dot(facing, toPlayer) ≥ cos(halfFov)` ([TurretEnemy.cs](../Entities/Enemies/TurretEnemy.cs)); player aim angle |
| 8e | **Cross product** | Turret rotational steering: `sign(Cross(facing, toPlayer))` picks the turn direction; player orientation ([Player.cs](../Entities/Player.cs)) |
| 8f | **Lerp** (≥3 situations) | **10** situations — health bar fill and colour, damage flashes, enemy spawn-in, screen fade and floor tint, magnet pulls, UI hover, spawn-rate ramp, particles, music pitch sweep |
| — | **Software design** — OOP, SOLID, modular, documented | [ARCHITECTURE.md §5](ARCHITECTURE.md#5-object-oriented-design-and-solid); XML docs on every public member, enforced by the compiler (build is warning-free) |
| — | **Unit testing** — separate project, ≥10 meaningful tests | [UnitTests/ArenaDefender.Tests](../UnitTests/ArenaDefender.Tests) — 83 test methods, **99 cases**, all passing ([TESTING.md](TESTING.md)) |
| — | **Exception handling** | Top-level crash guard, `GameException`, defensive asset loading, validated public inputs ([ARCHITECTURE.md §6](ARCHITECTURE.md#6-exception-handling)) |

---

## Verification

Both commands were run from a clean checkout of the submitted commit:

```
dotnet build   →  Build succeeded.  0 Warning(s)  0 Error(s)
dotnet test    →  Passed!  Failed: 0, Passed: 99, Skipped: 0, Total: 99
```

The build runs with XML documentation generation enabled, so a missing documentation comment
on any public type or member would appear as a warning — zero warnings means documentation
coverage is complete.
