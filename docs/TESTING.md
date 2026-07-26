# Arena Defender — Testing Strategy

This document describes how Arena Defender is tested: the approach and principles, what is
covered, the edge cases that are deliberately exercised, how to run the suite, and the
results. The architecture it tests is described in [ARCHITECTURE.md](ARCHITECTURE.md).

| | |
| --- | --- |
| **Framework** | xUnit (`xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`) |
| **Test project** | [`UnitTests/ArenaDefender.Tests`](../UnitTests/ArenaDefender.Tests) — a separate project referencing the game |
| **Test methods** | 83 (74 `[Fact]` + 9 `[Theory]`) |
| **Test cases executed** | **99** (theories expand across 25 `[InlineData]` rows) |
| **Result** | All 99 pass — `Failed: 0, Passed: 99, Skipped: 0` |

---

## 1. Approach

Testing is **logic-first**. Because the core logic is deliberately decoupled from MonoGame —
all drawing goes through `IRenderer`, all audio through `ISoundPlayer`, all feedback through
`IGameFeedback` — the great majority of the game can be constructed and exercised headlessly,
with no graphics device and no window. That design decision is what makes the suite possible,
and it is the main reason those abstractions exist.

The suite follows five principles:

1. **Focused on business logic and mathematics, not rendering.** Tests target health and
   damage, scoring, distance, vectors, dot/cross products, collision helpers, spawning,
   difficulty scaling, levelling, upgrades, weapon behaviour and player statistics. No test
   asserts on pixels, textures or window state — matching the brief's instruction to test
   logic rather than graphics.
2. **Independent.** Every test constructs its own objects in its own method body. There is no
   shared mutable fixture, no static state carried between tests, and no ordering dependency,
   so tests can run in any order or in parallel.
3. **Repeatable and deterministic.** Anywhere the production code uses randomness, the test
   either injects a seeded `new Random(1234)` or asserts on an invariant that holds for every
   possible roll (for example, "the three offered upgrades are distinct" rather than "the
   offer is Damage, Pierce, Vitality"). Floating-point comparisons go through an `Approx`
   helper with an explicit epsilon rather than exact equality.
4. **Well named.** Names read as specifications in
   `Subject_Condition_ExpectedResult` form — for example
   `Normalized_ZeroVector_StaysZeroAndDoesNotDivideByZero`,
   `TakeDamage_DuringInvulnerability_IsIgnored`,
   `AddXp_LargeAmount_RollsThroughMultipleLevels`.
5. **Data-driven where it adds value.** `[Theory]` with `[InlineData]` covers many cases per
   test — the dot-product and cross-product sign tables, clamp boundaries, lerp endpoints and
   multi-shot counts — so a single readable test asserts a whole truth table.

### Designed for testability

The tests were possible without "test-only" hacks because the production design already
provided seams:

| Seam | What it enables |
| --- | --- |
| `IEnemyFactory` / `IPowerUpFactory` | Spawning and collision logic can be driven without constructing real sprites. |
| `IGameFeedback` | Gameplay can be exercised with feedback absent (`null`) — no particles, sound or shake needed. |
| `ISoundPlayer` optional (`null` allowed) | Every system runs silently under test. |
| `Random` injected into spawner, factory and collision system | Randomised behaviour becomes deterministic under a fixed seed. |
| Pure `Core` maths types with no framework dependency | `Vector2` and `MathUtils` are testable as plain values. |
| A minimal `Body : ICollidable` test double ([`TestSupport.cs`](../UnitTests/ArenaDefender.Tests/TestSupport.cs)) | Collision helpers are tested against a trivial stand-in rather than real entities. |

---

## 2. What is covered

| Test class | What it verifies |
| --- | --- |
| [`Vector2Tests`](../UnitTests/ArenaDefender.Tests/Core/Vector2Tests.cs) | Distance, dot product, cross product, lerp, normalisation, rotation, angle round-trip and the arithmetic operators |
| [`MathUtilsTests`](../UnitTests/ArenaDefender.Tests/Core/MathUtilsTests.cs) | Clamp, lerp, remap (including out-of-range) and convergence of `SmoothTowards` |
| [`CollisionTests`](../UnitTests/ArenaDefender.Tests/Core/CollisionTests.cs) | Circle-vs-circle overlap — intersecting, apart, and exactly touching — and range checks |
| [`PlayerTests`](../UnitTests/ArenaDefender.Tests/Entities/PlayerTests.cs) | Starting health/lives, damage, invulnerability frames, shield immunity, lives→respawn→death, healing clamp, raising max health, buffed effective stats, and firing cadence |
| [`PlayerStatsTests`](../UnitTests/ArenaDefender.Tests/Entities/PlayerStatsTests.cs) | Default modifiers are neutral, so an un-upgraded player uses base values |
| [`WeaponTests`](../UnitTests/ArenaDefender.Tests/Entities/WeaponTests.cs) | Volley count, projectile speed, spread direction and projectile faction |
| [`ProjectileTests`](../UnitTests/ArenaDefender.Tests/Entities/ProjectileTests.cs) | Pierce accounting — single pierce, double pierce, and never double-counting one target |
| [`LevelSystemTests`](../UnitTests/ArenaDefender.Tests/Systems/LevelSystemTests.cs) | XP thresholds, level-up queueing, multi-level roll-over, the growing requirement and progress fraction |
| [`ScoreTrackerTests`](../UnitTests/ArenaDefender.Tests/Systems/ScoreTrackerTests.cs) | Kill scoring with kill count, power-up pickup points, per-second survival scoring and reset |
| [`DifficultyDirectorTests`](../UnitTests/ArenaDefender.Tests/Systems/DifficultyDirectorTests.cs) | Elapsed-time accumulation, the spawn-rate ramp and its floor, linear health scaling, intensity clamp and the early-game enemy mix |
| [`FactoryTests`](../UnitTests/ArenaDefender.Tests/Systems/FactoryTests.cs) | Correct concrete types produced, health scaling applied, and **input-validation exceptions** |
| [`UpgradePoolTests`](../UnitTests/ArenaDefender.Tests/Systems/UpgradePoolTests.cs) | Three distinct offers, maxed upgrades excluded from offers, and applied upgrades mutating player stats |
| [`UltimateSystemTests`](../UnitTests/ArenaDefender.Tests/Systems/UltimateSystemTests.cs) | Ultimate charge accrual from time and kills, clamping at full, refusal to activate early or twice, countdown and reset |
| [`OrbitingBladeTests`](../UnitTests/ArenaDefender.Tests/Entities/OrbitingBladeTests.cs) | Orbit geometry and blade spacing, the per-target hit cooldown, independent tracking per target, and expiry |

Mapped against the brief's suggested subjects, every one is covered: health and damage
calculations, score calculations, enemy spawning logic, distance calculations, dot/cross
product and vector calculations, collision helper methods, utility classes, power-up and
upgrade effects, player statistics, and difficulty scaling.

---

## 3. Edge cases deliberately tested

Beyond the happy path, the suite exercises boundary and failure conditions:

| Edge case | Test |
| --- | --- |
| **Zero-vector normalisation** returns zero instead of dividing by zero | `Normalized_ZeroVector_StaysZeroAndDoesNotDivideByZero` |
| **Exact-touch collision** (distance == sum of radii) counts as an overlap | `Overlaps_TouchingEdgesCountsAsOverlap` |
| **Out-of-range remap/clamp** inputs saturate at the bounds rather than extrapolating | `Remap_ClampsOutOfRangeInputs` |
| **Lerp endpoints** return exactly `a` at t=0 and `b` at t=1 | `Lerp_InterpolatesLinearly` |
| **Multi-level XP roll-over** — one large award crosses several thresholds and queues the right number of level-ups with the correct remainder | `AddXp_LargeAmount_RollsThroughMultipleLevels` |
| **Level-up queue never goes negative** when consumed more often than earned | `ConsumeLevelUp_DecrementsQueueAndNeverGoesNegative` |
| **Invulnerability window** — a second hit during i-frames is ignored | `TakeDamage_DuringInvulnerability_IsIgnored` |
| **Shield** blocks damage entirely | `Shield_MakesPlayerInvulnerable` |
| **All three lives** must be exhausted before death | `LethalDamage_ConsumesLivesThenDies` |
| **Healing cannot exceed max health** | `Heal_IsClampedToMaxHealth` |
| **Fractional survival time** accumulates across sub-second frames before awarding a point | `AddSurvivalTime_AwardsPointsPerWholeSecond` |
| **Spawn interval never drops below its floor**, however long the run lasts | `SpawnInterval_NeverDropsBelowMinimum` |
| **Difficulty intensity is clamped to 1** past the ramp duration | `Intensity_IsClampedToOne` |
| **Capped upgrades are never offered** once maxed | `PickThree_DoesNotOfferMaxedUpgrades` |
| **A piercing shot never double-counts the same target** | `TryStrike_SameTargetTwice_DoesNotDoubleCount` |
| **Weapon cooldown** blocks a second shot in the same instant | `TryShoot_FiresWhenHeld_ThenRespectsCooldown` |
| **Invalid input** — null dependencies throw `ArgumentNullException`; unknown enemy/power-up types and a non-positive health scale throw `ArgumentOutOfRangeException` | `EnemyFactory_NullPlayer_Throws`, `EnemyFactory_UnknownType_Throws`, `EnemyFactory_NonPositiveHealthScale_Throws`, `PowerUpFactory_NullArguments_Throw`, `PowerUpFactory_UnknownKind_Throws` |

The last row is the link between this document and the exception-handling strategy: the guard
clauses described in [ARCHITECTURE.md §6](ARCHITECTURE.md#6-exception-handling) are not just
written, they are asserted.

---

## 4. What is *not* unit-tested, and why

Rendering (`SpriteBatchRenderer`), the MonoGame host (`ArenaDefenderHost`), audio playback
(`SoundManager`) and the purely presentational systems (`ParticleSystem`, `ScreenShake`,
`JuiceDirector`) are excluded by design. They require a live graphics or audio device, and
asserting on their output would test MonoGame rather than this project's logic. They are
verified instead by **running the game** — the same manual pass that confirms feel, timing and
readability. The architecture ensures that nothing in that excluded set can change a gameplay
rule: removing the entire feedback layer would leave the simulation identical.

---

## 5. Running the tests

```bash
# from the repository root — runs the whole suite
dotnet test

# or the test project directly
dotnet test UnitTests/ArenaDefender.Tests/ArenaDefender.Tests.csproj
```

The solution (`ArenaDefender.sln`) contains the game project and the test project, so
`dotnet test` at the root discovers and runs everything.

---

## 6. Results

```
Passed!  - Failed: 0, Passed: 99, Skipped: 0, Total: 99 - ArenaDefender.Tests.dll (net10.0)
```

All 99 test cases pass. The game project additionally builds with
`<GenerateDocumentationFile>true</GenerateDocumentationFile>`, which makes the compiler flag
any public type or member lacking an XML documentation comment — the build reports
**0 warnings and 0 errors**, so documentation coverage is verified by the toolchain rather
than by inspection.
