# Arena Defender — Technical Report

**A 2D survival game built in C# with MonoGame**

---

## 1. Overview

Arena Defender is a top-down survival shooter. The player controls a character in a
closed arena and must survive endless, escalating waves of enemies. Enemies are
defeated with a projectile weapon; defeating them awards score and drops experience
gems and occasional power-ups. Collecting enough experience triggers a level-up, which
pauses the action and lets the player choose one of three permanent upgrades — a
progression loop inspired by the "survivor" genre. Difficulty rises continuously with
survival time.

This report documents the system architecture, the mathematics used in gameplay, the
object-oriented design and SOLID principles applied, the exception-handling strategy,
the automated testing approach, and the development process.

> **The two required documents are also published separately, and those are the
> submission links:**
> - **Application Design Document** → [`ARCHITECTURE.md`](ARCHITECTURE.md) (sections 2–6 below, plus the design-decision justifications in §5.1)
> - **Testing Strategy** → [`TESTING.md`](TESTING.md) (section 7 below, expanded)
>
> This file is the combined version of the two, kept for readers who want everything in
> one place. All deliverable links are collected in [`SUBMISSION.md`](SUBMISSION.md).

### Build, run and test

Requirements: the **.NET 10 SDK**.

```bash
# from the repository root
dotnet tool restore          # restores the MonoGame content builder (first time only)
dotnet build                 # builds the game and compiles the content pipeline
dotnet run --project ArenaDefender.csproj    # plays the game

dotnet test                  # runs the full unit-test suite
```

### Controls

| Action | Input |
| --- | --- |
| Move | **W A S D** or **Arrow keys** |
| Aim | **Mouse** |
| Shoot | *Automatic* — the weapon fires continuously toward the aim |
| Ultimate (orbiting blades) | **Space**, once the POWER bar is full |
| Choose upgrade | **Click** a card |
| Start / Restart | **Enter** or click the button |
| Quit | **Esc** |

---

## 2. System architecture

The code is organised into layers with a strict dependency direction: the framework
host depends on the game controller, which depends on the systems and the world, which
depend on the entities, which depend only on the framework-independent core. Rendering
and audio are reached exclusively through the `IRenderer` and `ISoundPlayer`
abstractions, so the simulation never references MonoGame's drawing or audio classes
directly.

```mermaid
graph TD
    Host["ArenaDefenderHost<br/>(MonoGame loop, input, window)"]
    Controller["GameController<br/>(state machine, orchestration)"]
    Renderer["SpriteBatchRenderer : IRenderer"]
    Sound["SoundManager : ISoundPlayer"]
    World["World<br/>(entity lists)"]

    Host --> Controller
    Host --> Renderer
    Host --> Sound
    Controller --> World

    subgraph Systems
      Spawner["EnemySpawner"]
      Difficulty["DifficultyDirector"]
      Collision["CollisionSystem"]
      Score["ScoreTracker"]
      Levels["LevelSystem"]
      Ultimate["UltimateSystem"]
      Juice["JuiceDirector : IGameFeedback"]
      Upgrades["UpgradePool"]
    end

    Controller --> Systems
    Spawner --> Factory["IEnemyFactory"]
    Collision --> Feedback["IGameFeedback"]
    Collision --> PFactory["IPowerUpFactory"]
    World --> Entities["GameObject subclasses"]
    Entities --> Core["Core: Vector2, MathUtils, interfaces"]
    Juice --> Sound
    Juice --> Particles["ParticleSystem, ScreenShake"]
    Renderer -. draws .-> Entities
```

### Folder layout

| Folder | Responsibility |
| --- | --- |
| `Core/` | Framework-independent maths (`Vector2`, `MathUtils`), interfaces (`IUpdatable`, `IRenderable`, `ICollidable`), `InputState`, error types |
| `Config/` | `GameBalance` — every tunable constant in one place |
| `Entities/` | `GameObject` base and all game objects: `Player`, `Enemies/`, `PowerUps/`, `Projectile`, `Weapon`, `XpGem`, `Barrel`, `OrbitingBlade`, `PlayerStats` |
| `Systems/` | Spawning, difficulty, collision, scoring, levelling, the ultimate meter, factories, audio, particles, screen shake, feedback, upgrades |
| `Rendering/` | `IRenderer` abstraction, `SpriteBatchRenderer`, `PanelMetrics` (shared nine-slice geometry), colour helpers |
| `UI/` | `Hud`, `StartScreen`, `GameOverScreen`, `UpgradeScreen`, `Button`, `TextLayout` (measured text placement) |
| `Game/` | `World`, `GameController`, `GameState`, `ArenaDefenderHost` |
| `UnitTests/` | xUnit test project |
| `docs/` | `ARCHITECTURE.md`, `TESTING.md`, `SUBMISSION.md` and this combined report |

### Game state machine

The controller is a small state machine. Play is interrupted (not ended) by a level-up,
then resumes on the same world.

```mermaid
stateDiagram-v2
    [*] --> Start
    Start --> Playing: Start / Enter
    Playing --> ChoosingUpgrade: level-up queued
    ChoosingUpgrade --> Playing: upgrade selected
    Playing --> GameOver: lives exhausted
    GameOver --> Playing: Play Again
```

### The per-frame update pipeline

Each frame during play, `GameController.UpdatePlaying` runs a fixed sequence. Presentation
(particles, shake) is updated last and only reads game state, never the reverse.

```mermaid
flowchart TD
    A[Read InputState from host] --> B[DifficultyDirector.Update]
    B --> B2[UltimateSystem.Update<br/>charge meter, unleash blades on Space]
    B2 --> C[World.UpdateEntities<br/>move, auto-fire weapon, drain enemy shots]
    C --> D[EnemySpawner.Update]
    D --> E[Barrel spawning]
    E --> F[CollisionSystem.Resolve<br/>damage, kills, pickups, XP]
    F --> G[ScoreTracker.AddSurvivalTime]
    G --> H[World.RemoveDead]
    H --> I[Particles / Shake / Juice update]
    I --> J{Player dead?}
    J -- yes --> K[GameOver]
    J -- no --> L{Level-up queued?}
    L -- yes --> M[ChoosingUpgrade]
    L -- no --> A
```

---

## 3. Entity model

All game objects derive from the abstract `GameObject`, which owns position, velocity,
radius and lifetime and implements the three small core interfaces. Behaviour and
appearance are defined by subclasses — new enemies or power-ups are added purely by
subclassing, without editing any existing system.

```mermaid
classDiagram
    class GameObject {
        <<abstract>>
        +Vector2 Position
        +Vector2 Velocity
        +float Radius
        +bool IsAlive
        +Update(dt)*
        +Draw(IRenderer)*
    }
    class Enemy {
        <<abstract>>
        +float Health
        +TakeDamage(amount) bool
        #UpdateBehaviour(dt)*
    }
    class PowerUp {
        <<abstract>>
        +Collect(Player)*
    }
    GameObject <|-- Player
    GameObject <|-- Projectile
    GameObject <|-- XpGem
    GameObject <|-- Barrel
    GameObject <|-- OrbitingBlade
    GameObject <|-- Enemy
    GameObject <|-- PowerUp
    Enemy <|-- ChaserEnemy
    Enemy <|-- DasherEnemy
    Enemy <|-- BruteEnemy
    Enemy <|-- TurretEnemy
    PowerUp <|-- HealthPowerUp
    PowerUp <|-- SpeedPowerUp
    PowerUp <|-- RapidFirePowerUp
    PowerUp <|-- DamagePowerUp
    PowerUp <|-- ShieldPowerUp
```

**Enemy types** — Chaser (balanced homing), Dasher (fast, fragile, periodic dashes),
Brute (slow, high health, heavy contact damage), Turret (ranged; keeps distance and
fires within a field-of-view cone).

**Power-ups** — Heal, Speed, Rapid Fire, Damage, Shield.

**The ultimate** — the player's weapon fires automatically, which frees a key for a second
attack mode. [`UltimateSystem`](../Systems/UltimateSystem.cs) holds the "power" meter, which
fills from survival time and kills; spending a full meter spawns six
[`OrbitingBlade`](../Entities/OrbitingBlade.cs) shurikens that circle the player and damage
whatever they sweep through. The meter's rules are pure logic with no engine dependency, so
they are directly unit-tested.

---

## 4. Mathematics in gameplay

All core mathematics are implemented from first principles in
[`Core/Vector2.cs`](../Core/Vector2.cs) and [`Core/MathUtils.cs`](../Core/MathUtils.cs)
and then used throughout the gameplay code.

### 4.1 Distance

Circle-vs-circle collision uses squared distance to avoid a square root:

```
overlap  ⟺  |A − B|²  ≤  (rA + rB)²
```

Implemented in `Vector2.DistanceSquared` and `Collision.Overlaps`
([`Core/Interfaces.cs`](../Core/Interfaces.cs)). Distance also drives the XP-gem and
power-up magnet ranges and the turret's targeting range.

### 4.2 Direction and vectors

Movement is expressed as *unit direction × speed*. Player movement, enemy homing
(`unit(target − self) · speed`), projectile velocity and multi-shot spread are all
vector operations. Diagonal input is normalised so it is not faster than axis movement.

The ultimate's blades are placed from polar coordinates: blade *i* of *n* sits at
`player + FromAngle(τ·i/n) × radius`, so dividing a full turn by the blade count spaces
them evenly around the ring, and advancing the shared angle each frame rotates the whole
formation.

### 4.3 Algebra

Damage, health clamping, and stacked stat multipliers (`base × upgrade × power-up`) are
algebraic. Difficulty scaling, the XP curve `need = base + (level − 1) × growth`, crit
rolls, the barrel blast falloff, and the trauma-squared shake curve are all algebra.

### 4.4 Dot product

The Turret enemy fires only when the player lies inside a forward cone:

```
inFieldOfView  ⟺  dot(facing, toPlayer)  ≥  cos(halfFov)
```

(`Vector2.Dot`, used in [`Entities/Enemies/TurretEnemy.cs`](../Entities/Enemies/TurretEnemy.cs)).
For unit vectors the dot product equals the cosine of the angle between them, so this is
a direct angle test. The player's smooth aim rotation uses the same dot product to
measure the remaining angle to the cursor.

### 4.5 Cross product

The Turret decides which way to rotate its barrel from the sign of the 2D cross product:

```
cross(facing, toPlayer) > 0  →  target is to the left  → rotate CCW
cross(facing, toPlayer) < 0  →  target is to the right → rotate CW
```

(`Vector2.Cross`). The same technique orients the player toward the mouse.

### 4.6 Linear interpolation (Lerp)

Lerp appears in far more than the required three places:

1. Health-bar fill and score both **ease** toward their true values (`Hud`).
2. Health-bar colour **gradient** red→green (`ColorUtils.Lerp`).
3. Damage **flashes** on player and enemies fade from red back to normal.
4. Enemy **spawn-in** scales the radius up from zero.
5. Screen **fade-in** and difficulty **floor tint**.
6. Power-up and XP-gem **magnet** pulls (position lerped toward the player).
7. Button/upgrade-card **hover** highlights and the XP bar.
8. The spawn-rate **ramp** interpolates the spawn interval from slow to fast.
9. **Every particle** interpolates its size and colour across its lifetime.
10. The synthesized music uses interpolation in its kick-drum pitch sweep.

---

## 5. Object-oriented design and SOLID

| Principle | Application |
| --- | --- |
| **Single Responsibility** | Each system has one job — `EnemySpawner` spawns, `CollisionSystem` resolves overlaps, `ScoreTracker` scores, `LevelSystem` levels, `Hud` draws the HUD. `GameController` only orchestrates; `World` only holds state. |
| **Open/Closed** | New enemies, power-ups and upgrades are added by subclassing plus one registry entry in a factory / pool — no existing code changes. `GameObject` and `Enemy`/`PowerUp` define the extension points. |
| **Liskov Substitution** | Every enemy and power-up is used only through its abstract base type; the world stores `List<Enemy>` and `List<PowerUp>` and never checks concrete types. |
| **Interface Segregation** | Small, focused interfaces: `IUpdatable`, `IRenderable`, `ICollidable`, `IRenderer`, `ISoundPlayer`, `IGameFeedback`, `IEnemyFactory`, `IPowerUpFactory`. |
| **Dependency Inversion** | Gameplay depends on abstractions: systems take `IEnemyFactory`/`IPowerUpFactory`, feedback flows through `IGameFeedback`, and all drawing/audio go through `IRenderer`/`ISoundPlayer`. Concrete framework classes are injected by the host. |

Other practices: an immutable `Vector2` value type; composition (`Player` *has-a*
`Weapon` and a `PlayerStats`); a single `GameBalance` configuration file; and
XML-documentation comments on **every** public type and member — the game project sets
`<GenerateDocumentationFile>true</GenerateDocumentationFile>`, so the compiler reports any
undocumented public member as a warning and the build is warning-free.

### 5.1 Design decisions — data structures and patterns justified

| Choice | Why it was chosen |
| --- | --- |
| **`Vector2` as an immutable `readonly struct`** | Positions and velocities are small, copied constantly, and semantically *values*. A struct avoids heap allocations and garbage-collection pressure in the per-frame hot path, and immutability removes a whole class of aliasing bugs (returning a new vector instead of mutating in place). |
| **`List<T>` for entity collections** (`Enemies`, `Projectiles`, `Gems`, …) | The game needs fast index/`foreach` iteration every frame and cheap append on spawn; `List<T>` gives O(1) amortised add and contiguous iteration. End-of-frame cleanup uses `List.RemoveAll`, which compacts in a single pass, avoiding the cost and bugs of removing while iterating. |
| **`Dictionary<Enum, Func<…>>` registry factories** | `EnemyFactory` / `PowerUpFactory` map a type key to a creation delegate. This is the Factory pattern realised so that adding a new type is one dictionary entry — an Open/Closed extension point — while `TryGetValue` gives clean validation of unknown keys. |
| **Enum + `switch` state machine** (`GameState`) | With only four top-level phases, an explicit enum state machine in `GameController` is the simplest correct design: it is trivial to read, makes the legal transitions obvious, and needs no extra allocation or indirection compared with a polymorphic state-object pattern. |
| **Interface abstractions** (`IRenderer`, `ISoundPlayer`, `IGameFeedback`, `IEnemyFactory`) | Dependency Inversion: gameplay depends on small interfaces, not MonoGame types. This is what makes ~85% of the game **unit-testable without a graphics device**, and lets presentation (particles, shake, audio) be swapped or removed without touching rules. |
| **`Dictionary<PlayerEffect,float>` for timed buffs** | Power-up effects are sparse (usually zero or one active) and keyed by kind; a dictionary of remaining-time makes "refresh, don't stack" and per-effect queries natural. |
| **`HashSet<GameObject>` inside a piercing projectile** | A pierce shot must hit each enemy at most once; a set gives O(1) "already struck?" checks. |
| **`Dictionary<GameObject,float>` inside an orbiting blade** | A blade overlaps an enemy for many consecutive frames, so "have I hit this one *recently*?" needs a remaining-cooldown per target, not just membership. A dictionary of expiry timers turns a continuous overlap into discrete hits without any per-enemy state living on the enemy. |
| **Central `GameBalance` static config** | Every tunable constant lives in one file, so balancing never means hunting through logic, and the classes read as intention-revealing formulas rather than magic numbers. |
| **Trauma-based (squared) screen shake** | Storing a single `trauma` scalar and taking `trauma²` gives a natural non-linear response (small hits barely register, big ones are violent) and decays smoothly, which is far simpler and better-feeling than scripting individual shakes. |

---

## 6. Exception handling

The game uses a layered error-handling strategy:

- **Top-level guard.** [`Program.cs`](../Program.cs) wraps the whole run in a try/catch;
  any unhandled exception is written to a timestamped crash log by
  [`CrashLogger`](../Core/CrashLogger.cs) before the process exits, so a failure is
  diagnosable rather than silent. The logger is itself defensive and never throws.
- **Domain exception type.** [`GameException`](../Core/GameException.cs) distinguishes the
  game's own recoverable errors (e.g. missing content) from unexpected runtime faults.
- **Graceful content loading.** `LoadContent` catches asset failures and rethrows a clear,
  actionable `GameException`. Music is isolated in its own try/catch so an audio problem
  never stops the game. Individual sprite and sound files are loaded defensively — a
  missing asset degrades to a placeholder rather than crashing.
- **Input validation (guard clauses).** Public constructors and factory methods validate
  their arguments — `ArgumentNullException.ThrowIfNull` for injected dependencies and
  `ArgumentOutOfRangeException` for unknown enemy/power-up types or non-positive health
  scales. These guards are covered by unit tests.

---

## 7. Testing strategy

Testing uses **xUnit**. Because the core logic is deliberately decoupled from MonoGame,
the majority of the game can be tested headlessly, with no graphics device. The suite
lives in a separate project, `UnitTests/ArenaDefender.Tests`, and follows four principles:

- **Focused on logic, not rendering.** Tests target business logic and mathematics
  (health/damage, scoring, distance, vectors, collision helpers, difficulty, upgrades),
  never drawing or window code — matching the brief.
- **Independent & repeatable.** Every test constructs its own objects and shares no state;
  randomness is either seeded (`new Random(1234)`) or asserted over invariants, so runs are
  deterministic.
- **Well named.** Names read as specifications, e.g.
  `LethalDamage_ConsumesLivesThenDies`, `AddXp_LargeAmount_RollsThroughMultipleLevels`.
- **Data-driven where useful.** `[Theory]` with `[InlineData]` covers many cases per test
  (e.g. the dot/cross product sign table, clamp bounds, multi-shot counts).

| Test class | What it verifies |
| --- | --- |
| `Vector2Tests` | Distance, dot, cross, lerp, normalisation, rotation, operators |
| `MathUtilsTests` | Clamp, lerp, remap, and convergence of `SmoothTowards` |
| `CollisionTests` | Circle overlap (including exact-touch) and range checks |
| `LevelSystemTests` | XP thresholds, multi-level roll-over, growing requirement |
| `ScoreTrackerTests` | Kill/power-up/survival scoring and reset |
| `DifficultyDirectorTests` | Spawn-rate ramp, health scaling, intensity clamp, early enemy mix |
| `FactoryTests` | Correct types, health scaling, and **input-validation exceptions** |
| `UpgradePoolTests` | Three distinct offers, capped upgrades excluded, effects apply |
| `PlayerTests` | Damage, i-frames, shield, lives/respawn/death, healing, buffed stats, firing cadence |
| `PlayerStatsTests` | Neutral default modifiers |
| `WeaponTests` | Volley count, projectile speed, spread direction, faction |
| `ProjectileTests` | Pierce accounting (single/double pierce, no double-hit) |

### Edge cases explicitly tested

Beyond the happy path, the suite deliberately exercises boundary and failure conditions:

- **Zero-vector normalisation** returns zero instead of dividing by zero (`Vector2Tests`).
- **Exact-touch collision** (distance == sum of radii) counts as an overlap (`CollisionTests`).
- **Clamp/Remap out-of-range** inputs saturate at the bounds rather than extrapolating.
- **Multi-level XP roll-over** — a single large XP award crosses several thresholds and queues
  the correct number of level-ups with the right remainder (`LevelSystemTests`).
- **Invulnerability window** — a second hit during i-frames is ignored; a shield blocks all
  damage; three lethal hits are needed to exhaust all lives (`PlayerTests`).
- **Fractional survival time** accumulates across sub-second frames before awarding a point.
- **Capped upgrades** are never offered once maxed; a piercing shot never double-counts the
  same target (`UpgradePoolTests`, `ProjectileTests`).
- **Invalid input** — null dependencies and unknown enemy/power-up types throw the expected
  `ArgumentNullException` / `ArgumentOutOfRangeException` (`FactoryTests`).

### Results

All **99** test cases pass:

```
Passed!  - Failed: 0, Passed: 99, Skipped: 0, Total: 99
```

Run them with `dotnet test` from the repository root.

---

## 8. Development process

The project was developed iteratively:

1. **Core and architecture first.** The framework-independent `Vector2`/`MathUtils` and
   the entity/interface model were built and compiled before any gameplay, establishing
   clean seams.
2. **Gameplay systems.** Player, enemies, projectiles, collisions, spawning, scoring and
   difficulty were added incrementally, each verified by building and running.
3. **Presentation pass.** Sprite art (Kenney CC0), particles, screen shake, hit-stop,
   animation and audio were layered on through the `IRenderer`/`ISoundPlayer`/
   `IGameFeedback` abstractions, without touching gameplay rules.
4. **Progression loop.** XP gems, levelling and the upgrade screen were added on top of the
   stable base.
5. **Hardening for delivery.** Exception handling was made systematic, a full xUnit suite
   was written and brought to green, and the project was organised into a solution with
   documentation for submission.

Each stage ended with a clean build; gameplay was verified by running the game, and logic
was verified by the automated tests.

---

## 9. Asset credits

All external assets are licensed **Creative Commons CC0** (public domain):

- Pixel art (ninja hero, monster enemies, shuriken/energy projectiles, gems, potions,
  grass tile, UI panel, hearts, input icons and the pixel font) — **Ninja Adventure Asset
  Pack** by *Pixel-Boy & AAA*.
- Sound effects — **[Kenney](https://kenney.nl)** *Sci-fi Sounds*, *Impact Sounds*,
  *Digital Audio*, *Interface Sounds*.

Everything else — glows, particles, the vignette, the crosshair, the barrels, the
HUD/menu layout, and the entire looping music track (synthesized from sine waves at
start-up) — is generated procedurally in code.
