# Arena Defender

A 2D top-down survival game built in **C# with MonoGame (DesktopGL)**. Survive endless
waves of enemies, defeat them for points, and collect power-ups while the difficulty
steadily climbs. The project is designed to demonstrate practical game mathematics
(distance, vectors, dot product, cross product, linear interpolation) alongside clean,
object-oriented, SOLID-aligned software design.

> **Documentation**
> - [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — **Application Design Document**: architecture,
>   entity model, mathematics, OOP/SOLID and the data-structure & pattern justifications, with diagrams.
> - [`docs/TESTING.md`](docs/TESTING.md) — **Testing Strategy**: approach, coverage, edge cases and results.
> - [`docs/SUBMISSION.md`](docs/SUBMISSION.md) — submission links and the requirements checklist.
> - [`docs/REPORT.md`](docs/REPORT.md) — the two documents above combined into one report.

The game uses real sprite art (Kenney's CC0 *Top-down Shooter* pack) over a tiled,
vignetted arena, with a full "game feel" layer: screen shake, hit-stop freeze frames,
particle explosions, hit sparks, muzzle flashes, floating damage numbers, walk-cycle
squash-and-stretch animation and colour-flash feedback. It has full audio — Kenney
CC0 sound effects plus a looping soundtrack **synthesized from sine waves in code** —
and a Brotato-style progression loop: enemies drop XP gems, levelling up pauses the
fight and offers a choice of three stacking upgrades.

---

## How to run

Requirements: the **.NET 10 SDK**.

```bash
dotnet tool restore                        # restores the MonoGame content builder (first time only)
dotnet run --project ArenaDefender.csproj  # builds and launches the game
```

The build compiles the SpriteFonts and audio through the MonoGame content pipeline
automatically, so no manual asset steps are needed.

## How to test

```bash
dotnet test                                # runs the full xUnit suite (99 test cases)
```

The solution (`ArenaDefender.sln`) contains the game project and the
`UnitTests/ArenaDefender.Tests` xUnit project.

## Controls

| Action | Keys |
| --- | --- |
| Move | **W A S D** or **Arrow keys** |
| Aim | **Mouse** |
| Shoot | *Automatic* — the weapon fires continuously wherever you aim |
| Ultimate (orbiting blades) | **Space**, once the POWER bar is full |
| Start / Restart | **Enter** or click the on-screen button |
| Quit | **Esc** |

---

## How to play

Move with **WASD**/arrows and aim with the mouse — your weapon fires **automatically**, so
you concentrate on positioning (see the Controls table above). Then:

- Enemies spawn from the screen edges and home in on you.
- Shoot them to earn points; you also earn points continuously for surviving.
- The **POWER** bar fills as you survive and defeat enemies. When it is full, press
  **Space** to unleash a ring of spinning shurikens that orbit you and shred anything
  they touch for a few seconds.
- Some defeated enemies drop power-ups — grab them for temporary buffs (and bonus points).
- You have **3 lives** and a **health bar**. When health hits zero you lose a life and
  respawn at full health; lose all lives and it's **Game Over**.
- The longer you last, the faster and tougher the waves become.

---

## Required features — where each one lives

### 1. Player system — [Entities/Player.cs](Entities/Player.cs)
- Keyboard movement (WASD/arrows) → [Game/ArenaDefenderHost.cs](Game/ArenaDefenderHost.cs) builds a
  direction vector, applied in `Player.Update`.
- Health, **lives** (3), score tracking, damage i-frames, a real character sprite that
  rotates to face the aim with a walk-cycle animation, and a shield bubble when shielded.

### 2. Enemy system — [Entities/Enemies/](Entities/Enemies/)
Continuous spawning via [Systems/EnemySpawner.cs](Systems/EnemySpawner.cs). **Four** distinct types
(minimum required is two):

| Type | File | Behaviour |
| --- | --- | --- |
| **Chaser** | [ChaserEnemy.cs](Entities/Enemies/ChaserEnemy.cs) | Standard: balanced, homes straight in |
| **Dasher** | [DasherEnemy.cs](Entities/Enemies/DasherEnemy.cs) | Fast but weak: periodic speed-burst dashes |
| **Brute** | [BruteEnemy.cs](Entities/Enemies/BruteEnemy.cs) | Slow but strong: large, tanky, high contact damage |
| **Turret** | [TurretEnemy.cs](Entities/Enemies/TurretEnemy.cs) | Ranged: keeps distance and fires within a field-of-view cone |

### 3. Projectile / attack system — [Entities/Projectile.cs](Entities/Projectile.cs), [Entities/Weapon.cs](Entities/Weapon.cs)
The player's weapon is **fully automatic**: a cooldown-governed `Weapon` fires a volley toward
the aim direction whenever it is off cooldown. Turret enemies fire their own projectiles.
Projectiles carry a `Faction` so they only harm the opposing side. A second attack mode —
the **ultimate** ([Systems/UltimateSystem.cs](Systems/UltimateSystem.cs),
[Entities/OrbitingBlade.cs](Entities/OrbitingBlade.cs)) — charges from survival time and kills,
and on **Space** surrounds the player with orbiting blades that damage enemies on contact.

### 4. Collision system — [Systems/CollisionSystem.cs](Systems/CollisionSystem.cs)
All required interactions, using circle-vs-circle distance tests
([Core/Interfaces.cs](Core/Interfaces.cs) `Collision.Overlaps`):
- Player ↔ enemies → player takes contact damage.
- Player projectiles ↔ enemies → damage, destruction, score, and a chance to drop a power-up.
- Player ↔ power-ups → effect applied and points awarded.
- (Bonus) Enemy projectiles ↔ player → player takes damage.

### 5. Power-up system — [Entities/PowerUps/](Entities/PowerUps/)
**Five** power-ups, each applying its effect polymorphically via `Collect(Player)`:
Heal (`+`), Speed (`S`), Rapid Fire (`R`), Damage (`D`), Shield (`O`). They have a limited
lifetime and a magnet that pulls them toward a nearby player.

### 6. Scoring system — [Systems/ScoreTracker.cs](Systems/ScoreTracker.cs)
Points from three sources: defeating enemies (per-type value), collecting power-ups, and
surviving over time. Score, kills and timer are shown live on the HUD.

### 7. User interface — [UI/](UI/)
- **Start screen** with the game name and a clickable **START** button ([StartScreen.cs](UI/StartScreen.cs)).
- **HUD** ([Hud.cs](UI/Hud.cs)): animated health bar, lives, score, kills, survival timer,
  difficulty meter, and active power-up indicators.
- **Game Over screen** ([GameOverScreen.cs](UI/GameOverScreen.cs)) with final score, stats,
  best score, and a **PLAY AGAIN** button.

### 8. Increasing difficulty — [Systems/DifficultyDirector.cs](Systems/DifficultyDirector.cs)
Over time the spawn interval shortens, enemy health scales up, and the enemy mix shifts from
easy chasers toward the full roster. The arena floor tint also shifts toward red as the
danger rises.

### 9. XP, levelling & upgrades
- Defeated enemies drop **XP gems** ([Entities/XpGem.cs](Entities/XpGem.cs)) that scatter,
  then home to the player inside a magnet radius (stronger pull the closer they are).
- [Systems/LevelSystem.cs](Systems/LevelSystem.cs) tracks XP with a linearly growing
  requirement per level; the HUD shows an animated XP bar and level.
- On level-up the game pauses and offers **three upgrade cards**
  ([UI/UpgradeScreen.cs](UI/UpgradeScreen.cs), [Systems/Upgrades.cs](Systems/Upgrades.cs)):
  Damage, Fire Rate, Multi-Shot (spread volleys), Pierce (shots pass through enemies),
  Vitality (max HP), Swiftness, Critical (2x crits) and Magnetism. Effects stack across
  a run via [Entities/PlayerStats.cs](Entities/PlayerStats.cs).

### 10. Audio
- Nine sound effects (gunfire, impacts, explosions, pickups, XP blips, level-up, UI)
  from Kenney's CC0 audio packs, played with random pitch variation
  ([Systems/SoundManager.cs](Systems/SoundManager.cs)).
- The looping background track is **procedurally synthesized at start-up** from sine
  waves — an Am–F–C–G pad, plucked bass, kick pulse and arpeggio rendered to 16-bit
  PCM ([Systems/MusicSynthesizer.cs](Systems/MusicSynthesizer.cs)) — applied
  trigonometry, envelopes and algebra instead of a music file.

### 11. Exploding barrels
Barrels spawn around the arena ([Entities/Barrel.cs](Entities/Barrel.cs)); shooting one
detonates an area blast whose damage **falls off linearly with distance** from the
centre — heavy damage to enemies, and a careless player standing close gets clipped too.

### 12. Graphics & game feel
- **Sprites** — player and enemies are real top-down character sprites, rotated to face
  their movement/aim, drawn over soft drop shadows ([Rendering/SpriteBatchRenderer.cs](Rendering/SpriteBatchRenderer.cs),
  [Entities/Enemies/Enemy.cs](Entities/Enemies/Enemy.cs)). Sprites live in `Sprites/` and are
  loaded at runtime; a missing file safely falls back to placeholder shapes.
- **Particles** — death bursts, hit sparks, muzzle flashes, pickup rings, speed-boost
  trails and floating damage numbers ([Systems/ParticleSystem.cs](Systems/ParticleSystem.cs)).
- **Screen shake** — trauma-based (offset ∝ trauma², decaying linearly); the world pass is
  shaken while the HUD stays steady ([Systems/ScreenShake.cs](Systems/ScreenShake.cs)).
- **Feedback wiring** — gameplay reports events through the [IGameFeedback](Systems/JuiceDirector.cs)
  abstraction; [JuiceDirector](Systems/JuiceDirector.cs) turns them into effects, so the
  rules never depend on presentation (Dependency Inversion).
- **Arena** — tiled sprite floor, vignette, border walls, and a red hurt-flash vignette
  pulse when the player takes damage ([Game/GameController.cs](Game/GameController.cs)).

---

## Mathematics requirements — exact locations

All core math is implemented from scratch in [Core/Vector2.cs](Core/Vector2.cs) and
[Core/MathUtils.cs](Core/MathUtils.cs), then used throughout gameplay.

| Concept | Where it is used |
| --- | --- |
| **Distance** | Circle collisions ([Core/Interfaces.cs:46](Core/Interfaces.cs#L46)); power-up pickup/magnet range ([PowerUp.cs:51](Entities/PowerUps/PowerUp.cs#L51)); turret target distance ([Enemy.cs:62](Entities/Enemies/Enemy.cs#L62), [TurretEnemy.cs](Entities/Enemies/TurretEnemy.cs)) |
| **Direction & Vectors** | Player movement (`Velocity = MoveDirection * speed`, [Player.cs](Entities/Player.cs)); enemy homing (`DirectionToTarget()`, [Enemy.cs](Entities/Enemies/Enemy.cs)); projectile velocity ([Weapon.cs](Entities/Weapon.cs), [Projectile.cs](Entities/Projectile.cs)) |
| **Algebra** | Health/damage clamping ([Player.cs](Entities/Player.cs)); stacked stat multipliers (base × upgrades × power-ups); crit rolls against a probability stat and barrel blast falloff `dmg × (1 − d/r)` ([CollisionSystem.cs](Systems/CollisionSystem.cs)); XP curve `base + (level−1)×growth` ([LevelSystem.cs](Systems/LevelSystem.cs)); difficulty scaling ([DifficultyDirector.cs](Systems/DifficultyDirector.cs)); trauma² screen shake ([ScreenShake.cs](Systems/ScreenShake.cs)); additive audio synthesis ([MusicSynthesizer.cs](Systems/MusicSynthesizer.cs)) |
| **Dot Product** | Turret **field-of-view cone** — only fires when `Dot(facing, toPlayer) ≥ cos(halfFov)` ([TurretEnemy.cs:68](Entities/Enemies/TurretEnemy.cs#L68)); player facing angle ([Player.cs:97](Entities/Player.cs#L97)) |
| **Cross Product** | Turret **rotational steering** — `sign(Cross(facing, toPlayer))` picks turn direction ([TurretEnemy.cs:67](Entities/Enemies/TurretEnemy.cs#L67)); player orientation ([Player.cs:96](Entities/Player.cs#L96)) |
| **Linear Interpolation (Lerp)** | Used in well over three situations — see below |

### Lerp is used in many places (requirement: at least three)
1. **Health-bar animation** — displayed health eases toward true health ([Hud.cs:41](UI/Hud.cs#L41)).
2. **Health-bar colour gradient** — red→green by fraction ([Hud.cs:64](UI/Hud.cs#L64)).
3. **Damage flashes** — player and enemy sprites tint toward red and fade back ([Player.cs](Entities/Player.cs), [Enemy.cs](Entities/Enemies/Enemy.cs)).
4. **Enemy spawn-in** — radius Lerps up from a point ([Enemy.cs:68](Entities/Enemies/Enemy.cs#L68)).
5. **Screen fade-in** on run start and **difficulty floor tint** — arena Lerps green→red ([GameController.cs](Game/GameController.cs)).
6. **Power-up magnet** — position Lerps toward the player ([PowerUp.cs:55](Entities/PowerUps/PowerUp.cs#L55)).
7. **Button hover** highlight and **difficulty meter** colour ([Button.cs:46](UI/Button.cs#L46), [Hud.cs:102](UI/Hud.cs#L102)).
8. **Spawn-rate ramp** — spawn interval Lerps from slow to fast ([DifficultyDirector.cs:28](Systems/DifficultyDirector.cs#L28)).
9. **Every particle** — size and colour Lerp across each particle's lifetime ([ParticleSystem.cs](Systems/ParticleSystem.cs)).

---

## Software design (OOP & SOLID)

The code is organised into focused namespaces, each with one responsibility:

```
Core/        Vector2, MathUtils, interfaces, InputState   (framework-independent math & contracts)
Config/      GameBalance                                  (all tunable numbers in one place)
Entities/    GameObject base + Player, Enemies, PowerUps, Projectile, Weapon
Systems/     Spawner, Difficulty, Collision, Scoring, Factories
Rendering/   IRenderer abstraction + SpriteBatchRenderer + colour helpers
UI/          Hud, StartScreen, GameOverScreen, Button
Game/        World, GameController (state machine), ArenaDefenderHost (MonoGame loop)
```

- **Single Responsibility** — spawning, collisions, scoring, difficulty, HUD and rendering
  each live in their own class; `GameController` is a thin coordinator; `World` only holds state.
- **Open/Closed** — new enemies or power-ups are added by subclassing `Enemy` / `PowerUp` and
  registering one delegate in a factory ([EnemyFactory.cs](Systems/EnemyFactory.cs),
  [PowerUpFactory.cs](Systems/PowerUpFactory.cs)); no existing system changes.
- **Liskov Substitution** — every enemy/power-up is used purely through its abstract base type.
- **Interface Segregation** — small, focused interfaces (`IUpdatable`, `IRenderable`,
  `ICollidable`, `IRenderer`) in [Core/Interfaces.cs](Core/Interfaces.cs) and
  [Rendering/IRenderer.cs](Rendering/IRenderer.cs).
- **Dependency Inversion** — gameplay depends on abstractions: systems take `IEnemyFactory` /
  `IPowerUpFactory`, feedback flows through `IGameFeedback`, and all drawing and audio go
  through `IRenderer` / `ISoundPlayer`, so the simulation never references MonoGame's
  rendering, audio or input classes directly.

Other practices: immutable `Vector2` value type, composition (the player *has-a* `Weapon`),
centralised configuration, systematic input validation and a top-level crash handler
([Core/CrashLogger.cs](Core/CrashLogger.cs)), and XML documentation comments on **every**
public type and member — the project builds with `GenerateDocumentationFile` enabled, so the
compiler flags any undocumented public member and the build is warning-free. Logic is covered
by an xUnit suite of 99 test cases (`dotnet test`).

---

## Project layout

| Folder | Contents |
| --- | --- |
| `Core/` | `Vector2`, `MathUtils`, `Interfaces`, `InputState` |
| `Config/` | `GameBalance` (tunable constants) |
| `Entities/` | `GameObject`, `Player`, `Weapon`, `Projectile`, `Enemies/`, `PowerUps/` |
| `Systems/` | `EnemyFactory`, `PowerUpFactory`, `EnemySpawner`, `DifficultyDirector`, `CollisionSystem`, `ScoreTracker` |
| `Rendering/` | `IRenderer`, `SpriteBatchRenderer`, `ColorUtils` |
| `UI/` | `Hud`, `StartScreen`, `GameOverScreen`, `Button` |
| `Game/` | `World`, `GameController`, `GameState`, `ArenaDefenderHost` |
| `Content/` | SpriteFonts and sounds built by the MonoGame content pipeline |
| `Sprites/` | PNG sprite art loaded at runtime |
| `UnitTests/` | `ArenaDefender.Tests` — xUnit project (99 test cases) |
| `docs/` | `ARCHITECTURE.md` (design document), `TESTING.md` (testing strategy), `SUBMISSION.md` (deliverable links), `REPORT.md` (combined report) |

---

## Asset credits

All external assets are licensed **Creative Commons CC0** (public domain):
- Pixel art — ninja hero, monster enemies (slime, bat, spirit, bear), shuriken/energy
  projectiles, gems, potions, grass tile, UI panel, hearts, input icons and the pixel
  font: **Ninja Adventure Asset Pack** by *Pixel-Boy & AAA*.
- Sound effects: **[Kenney](https://kenney.nl)** *Sci-fi Sounds*, *Impact Sounds*,
  *Digital Audio*, *Interface Sounds*.

Everything else — glows, particles, vignette, crosshair, barrels, the HUD/menu layout,
and the entire music track — is generated procedurally in code.
