# Task: Unit test pass (deferred)

## Background

The suite in `BtDamageResolver/tests/BtDamageResolver.UnitTests` has 88 tests. They cover:
- the expression parser and `MathExpression`
- the repositories
- copying and merging the main entities
- weapon bay merging
- some unit validation
- ammo bookkeeping (`GameActor.ProcessUnitAmmo`)

None of the `LogicUnit` game rules are tested, and the client has no test project.

This file collects:
- **Part A:** the test targets that remain from `REVIEW_OPUS55.md` §6.3.
- **Part B:** further gaps found by surveying the code.

## Conventions

- **Framework:** NUnit, AwesomeAssertions and Moq.
- **Structure:** Arrange-Act-Assert with `// Arrange`, `// Act` and `// Assert` comments, and one act per test. Use `[TestCase]`/`[TestCaseSource]` instead of acting twice.
- **Scope:** test small isolated units, but assert whole objects with `BeEquivalentTo` over realistic scenarios rather than narrow single-field checks.
- **Placement:** add tests to the existing file for the type when one exists (`WeaponTests`, `DamageReportTests`, `UnitEntryTests`, ...).
- **Internals:** `Actors.csproj` already has `InternalsVisibleTo` for the test project.

## Shared infrastructure (build once, before Part A items 2–7 and 9)

Constructing a `LogicUnit` only stores its dependencies, so it can be built directly. `LogicUnitFactory.CreateFrom` can also be used.
- **`RepositoryProvider`:** build it from repositories filled with the minimal test data (paper dolls, cluster tables, critical tables, weapons, ammo). Use either `CachedEntityRepository` over a Moq backing repository whose `GetAll()` returns the data, or a tiny in-memory `IEntityRepository`. Unknown keys must throw `DataAccessException(NotFound)`, the same as `Get` does now.
- **`IResolverRandom`:** use a queue-based fake that returns scripted rolls and **fails the test when the queue runs out or is left unconsumed**. `Mock.SetupSequence` also works, but a silent default of 0 when the sequence runs out hides call-order mistakes. The hard part is knowing the order the dice are rolled in, so keep each scenario to one weapon and one hit wherever possible.
- **`MathExpression`:** use the real class, backed by the same fake random.
- **`GameOptions`:** use the defaults, and toggle `Rule`s per test case.

## Part A: remaining targets from the review (highest value first)

1. **Data integrity** (no harness needed; load the JSON files from `BtDamageResolver/data/`):
   - Every weapon/ammo expression parses after `InsertVariables`.
   - Every paper doll and critical table that `GetPaperDollNameFromAttackParameters` can request exists, for every `UnitType` × `AttackType` × `Direction` × rules combination. Tripods will fail until `task_tripod_mech_support.md` is done, so mark them `[Ignore]` with a reference to that task.
2. **Heat:** `ProcessUnitHeat`/`ResolveNonWeaponHeat` with 1 bay vs N bays, and with no target.
3. **`IsBlockedByCover`:** Location × Cover for biped, quad and tripod.
4. **`ResolveHitModifier`:**
   - base skill per `AttackType`
   - multi-target penalty per unit type and arc, including the fighter Nose arc
   - prone
   - minimum range at distance 0, 1, 6 and 7
   - TMM boundaries
5. **`GetPrimaryTarget`.**
6. **Aerospace damage:** with AMS/ECM/glancing applied, the total is never negative.
7. **`LogicUnit.Validate`:** unknown weapons, using the fake weapon repository (it now uses `TryGet`).
8. **`GameActor` membership:** join, leave, rejoin and kick. Needs the Orleans `TestCluster` or a thin harness, which makes it the most expensive item.
9. **Range brackets:** `GetRangeBracketGround`/`Aerospace` boundaries, `GetHitChanceForTargetNumber`, `ProjectAmmo`, `ProjectHeat`.

## Part B: further gaps (pure code, no harness needed unless noted)

### Api entities and extensions
1. **`UnitEntry` heat tables:** `GetHeatAmmoExplosionDifficulty`, `GetHeatAttackPenalty`, `GetHeatPilotDamageDifficulty`, `GetHeatRandomMovementDifficulty`, `GetHeatShutdownDifficulty`, `GetHeatSpeedPenalty`.
   - Check the value at each threshold and one below it.
   - A unit that doesn't track heat (vehicle) always returns 0.
   - These are rules tables, so a typo in them goes unnoticed in play.
2. **`UnitEntry.GetCurrentSpeed`:**
   - every `MovementClass`
   - `accountForHeat` true/false with the heat speed penalty applied
   - `GetFastSpeed` rounding up odd speeds
   - `Jump` returning `JumpJets`
3. **`Weapon.ApplyAmmo`:**
   - Only non-null ammo fields override the weapon's own.
   - The result has `AppliedAmmo`/`AmmoProxyName` set.
   - Applying a second ammo throws.
   - Source mutation is already covered.
4. **`CollectionExtensions.Fill`**, both overloads:
   - A single-value dictionary is spread to every bracket up to `fillUntil`, with 0 after it.
   - A dictionary with several values is returned unchanged.
   - `null` returns `null` with `acceptNull`, and is filled with defaults without it.

   `Weapon.FillMissingFields` depends on this for every weapon in the database.
5. **`CollectionExtensions.DeepEquals`** (dictionary and list) and **`MergeAdditionally`/`Multiply`/`Insert`/`Merge`:**
   - missing keys on either side
   - equal content in a different order
   - `Merge` of Guid-keyed lists appends instead of replacing
6. **`ClusterTable.GetDamage`:** rolls below 2 and above 12 are clamped. Row 0 is used by the single-argument overload.
7. **`PaperDoll.GetIdFromProperties`:** the ID doesn't depend on rule order, and `null` and empty rule lists both give the rule-less ID. The ID must match the data file naming exactly, otherwise lookups fail with NotFound.
8. **`Unit.CanMountWeapon`/`IsHeatTracking`/`IsAmmoTracking`:**
   - every `UnitType`
   - the BA and infantry prefixes
   - a normal unit rejecting BA/infantry weapons
9. **`VariableExtensions.InsertVariables`:**
   - `$distance` and `$tonnage` are replaced in both special damage and special features.
   - `null` data is left alone.
   - The source weapon is not mutated (it is a shared repository instance).
10. **`DamageReportContainer`:**
    - `Add` rejects a duplicate ID.
    - The first report of a turn makes the turn visible.
    - `ToggleVisible` flips the turn's visibility.
    - Removing the last report of a turn removes the turn and its visibility entry.
    - `Remove(int)` on a missing turn returns false.
    - **Note:** `Remove(DamageReport)` indexes `DamageReports[turn]` directly. It throws `KeyNotFoundException` when the turn no longer exists, for example when the delete button in `FormDamageReport.razor:191` is clicked twice on the last report of a turn. It should probably return false; fix it together with its test.
11. **`DataHelper.Pack`/`Unpack` round trip** for `GameState`, `DamageReport` and `UnitEntry` with the production `JsonSerializerOptions`.
    - This guards the wire format between client and server across Api NuGet versions.
    - Also check that enums serialize as strings.

### Actors
12. **`LogicUnitFactory.CreateFrom`:** every `UnitType` value except intentional exclusions creates a logic unit of the expected type. This catches new enum values that never got a factory case. Use mocks for every dependency; constructors don't touch them.
13. **`UnitList`:**
    - `AreNewOrNewer` returns new IDs and IDs with a newer `TimeStamp`, but not an equal or older one.
    - `ToList` keeps the `UnitIds` order.
14. **`AuthenticationToken.IsExpired`:** exactly at `Lifetime` the token is not expired, and one tick later it is.
15. **`FaemiyahPasswordHasher`:**
    - Hashing and verifying round-trip.
    - A wrong password fails.
    - The same password hashed twice gives different salts and hashes.
16. **`PlayerActor` connection/authentication** (`PlayerActor.Connections.cs`): correct and wrong password, expired token, reconnect with a valid token. This is grain-level, so do it together with Part A item 8.

### Client (needs a new `BtDamageResolver.Client.UnitTests` project)
17. **`ListExtensions.MoveUp`/`MoveDown`:** first, last, middle, and an item not in the list.
18. **`TimeSpanExtensions.GetLargestTimeUnit`:** the boundary at exactly 1 minute, 1 hour and 1 day.
19. **`CommonData.DictionaryUnitType`** contains every selectable `UnitType`. Tripods are knowingly missing; see `task_tripod_mech_support.md`.

## Suggested order

1. **Part B items 1–15 and Part A item 1.** These are pure, need no harness, and catch rules-table and data errors.
2. **The `LogicUnit` harness, then Part A items 2–7 and 9.**
3. **The `TestCluster` work:** Part A item 8 and Part B item 16.
4. **The client test project:** Part B items 17–19.

## Acceptance criteria

- Every item above has tests, or a recorded reason for skipping it.
- Every test runs deterministically with no Redis, Postgres or network access. The `TestCluster` tests may use in-memory providers.
- `dotnet test tests\BtDamageResolver.UnitTests` passes from a clean checkout.
