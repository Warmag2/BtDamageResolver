# BtDamageResolver — Code Review (Opus 5.5)

- **Date:** 2026-12-01
- **Commit:** `241f23d` on branch `retrylocalstoragebranch`, plus the uncommitted working-tree changes (deleted `appsettings.Release.json` files, csproj/compose edits)
- **Scope:** the whole repo, excluding `BtDamageResolver/data/*` values, the vendored 7-Zip port and vendored CSS. The focus is **correctness, clarity and reuse**.
- **Method:** Five parallel area reviews: grains, game rules, Api/communication, Blazor client, and host/infra/CI. All high findings and a sample of the mediums were then checked against the source; those are marked **VERIFIED**. Nothing was executed apart from read-only `git`/`gh` queries, and no repository files were changed.
- **Status:** This is a draft that needs human review. Each finding has a **Confidence** level. Items marked **(rules check)** depend on reading the BattleTech rules, and some may be deliberate house rules.

## How to use this document (for the implementing agent)

- **IDs:** each finding has a stable ID (`1.1`, `3.4`, …) and a severity:
  - **HIGH:** a real bug with significant user impact, or a security issue.
  - **MEDIUM:** a real bug with narrower impact, or a significant design problem.
  - **LOW:** a minor bug, clarity issue, reuse issue or hygiene item.
- **Prior status:** marks items that the previous Opus 4.7 review closed as no-action, deliberately left, or deferred. The owner asked for these to be listed again. Many are large or risky, so **do not implement them without asking the owner.**
- **Context:** the previous review's documents were deleted in commit `11b6604`. Read them with `git show 11b6604^:opus47_review.md` (also `_completed_a.md`, `_b.md`, `_c.md`).
- **Breaking changes:** the `Api` project is consumed by the client as a NuGet package from the local `CustomNugets` feed. Changes to Api source don't reach the client until the owner publishes a new package and bumps the version. **The owner does the publishing.** Don't revert Api edits to make the client build pass. Flag any public-API or wire-format change as breaking.
- **Owner's code preferences:**
  - Keep fixes minimal.
  - Don't add explanatory `<remarks>`/comment blocks.
  - Follow `.editorconfig`.
  - Add unit tests (NUnit + AwesomeAssertions, AAA pattern) for every logic fix.

## Executive summary

The codebase is in better shape than before the 4.7 review. Persistence ordering, event-subscription hygiene, PBKDF2 hashing and the string-serialized enums are all solid. The remaining risks fall into one theme:

1. **Game-membership bookkeeping was wrong** (1.1, 1.2, 1.8 — fixed).

Tests: the repo has 33 test methods covering only the expression parser and the configuration builder. There is deliberately no CI; the owner tests locally before pushing.

---

## 5. Hosting, tooling, build, ops (Silo host, tools, tests, infra, CI, docs)

### Status of previous PART C open items
| Item | Status |
|---|---|
| C3 workflows | Workflow deleted by owner decision; no CI |
| C3 Dependabot/CodeQL | Declined (Dependabot can't see the Faemiyah feed) |
| C3 Windows-only scripts / BuildPipeline.exe | Declined (author-only tooling) |
| C3 broken `refresh.bat`; `refresh.sh` CRLF | Fixed |
| C4 `:latest` tags | Still applies (resolversdk, faemiyahsdk) |
| C4 `.dockerignore`, `EXPOSE 8080`, importer COPY, importer restart | Fixed |
| C4 HEALTHCHECK | Redis moved to host; dev Redis healthcheck fixed; silo readiness left by owner decision |
| C4 restore caching | Declined (cache mount would serve stale same-version Api package) |
| C4 container_name/limits | Still applies |
| C4 shared password, exposed ports, redis requirepass | Fixed (separate `REDIS_PASSWORD`, host Redis) |
| C5 thin tests / no integration tests | Still applies |
| C5 coverage tooling, NUnit.Analyzers | Fixed |
| C6 OpenTelemetry/health endpoints, `Console.WriteLine` | Still applies |
| C6 `EnableDetailedErrors` | SignalR gated; Blazor `DetailedErrors` left on by owner decision |
| C7 placeholder credentials | Still applies (5.9) |
| C7 empty Release JSON | Fixed by pending diff |
| C7 hardcoded ClusterId/buffers/timeouts | Still applies (low) |
| C7 dpkeys gitignore, `RESOLVER_ENVIRONMENT` | Fixed |
| C8 README basics, PAT placeholder, `.csproj.user`, double logging | Fixed |
| C8 TODO/CHANGELOG | Partially fixed |
| C8 `.editorconfig` not enforced, BOMs, slnx casing | Still applies (cosmetic) |
| C8 init-script idempotency | Superseded by `DatabaseInitializer`; upgrade path declined |

## 6. Cross-cutting: reuse, clarity and testability

### 6.1 Recurring patterns (fix once, not per site)
- **Copy/Merge completeness:** hand-written copy methods drift from their field lists (as `UnitEntry.Copy()` did with `MultiTarget`). `WeaponTests`, `WeaponBayReferenceTests`, `UnitEntryTests` and `DamageReportTests` show the pattern: `BeEquivalentTo` against a fully populated object. Extend it to every remaining `Copy()`/`Merge()` in Api.
- **Repository lookups that return null:** `CachedEntityRepository.Get` returns `null` on a miss. Call sites then dereference the result directly. Add a `GetRequired(key)` (or `Get…OrThrow`) to `IEntityRepository` that throws `DataAccessException(NotFound, "<type> '<key>' not found")`, and use it in the logic layer. This is a breaking NuGet change if it goes on the interface; an extension method avoids that.
- **Redis wiring is copied in 4 places** (5.12). Add one `AddResolverRedis(IServiceCollection, connectionString)` helper in Api that registers the singleton `IConnectionMultiplexer`, the repositories and the `RepositoryProvider`.

### 6.2 Unresolved design question
- **Defender AMS ammo:** `ProcessUnitAmmo` never reads `ConsumablesDefender`, so a defender's AMS ammo is never decremented in game state. Decide whether this is intended.

### 6.3 Recommended unit-test targets (highest value first)
`IResolverRandom` is an interface. A fake that returns fixed rolls makes all of these tests deterministic.
1. **Data integrity:**
   - Every weapon/ammo expression parses after variable substitution.
   - Every paper doll and critical table that `GetPaperDollNameFromAttackParameters` can request exists, for every `UnitType` × `AttackType` × `Direction` × rules combination.
2. **Copy/Merge completeness** (6.1).
3. **Heat:** `ProcessUnitHeat`/`ResolveNonWeaponHeat` with 1 bay vs N bays, and with no target (2.2).
4. **`IsBlockedByCover`:** Location × Cover for biped, quad and tripod.
5. **`ResolveHitModifier`:**
   - base skill per `AttackType`
   - multi-target penalty per unit type and arc, including the fighter Nose arc
   - prone
   - minimum range at distance 0, 1, 6 and 7
   - TMM boundaries
6. **`GetPrimaryTarget`** (1.3).
7. **Aerospace damage:** with AMS/ECM/glancing applied, the total is never negative.
8. **`Weapon.CreateWeaponBayWeapon`/`MergeIntoBay`** and **`LogicUnit.Validate`** (unknown weapons, unmergeable bays, using a fake weapon repository). Source-mutation tests exist in `WeaponTests`.
9. **`GameActor` membership:** join, leave, rejoin and kick (1.1, 1.2, 1.8, 1.14). Use the Orleans `TestCluster` or a thin harness.
10. **`MathExpression`:** away-from-zero rounding, and memoization only of expressions without dice.
11. **Range brackets:** `GetRangeBracketGround`/`Aerospace` boundaries, `GetHitChanceForTargetNumber`, `ProjectAmmo`, `ProjectHeat`.

## 7. Positives (keep doing this)
- **State persistence:** state is persisted before responding (A3.4/A3.5). `KickPlayer` avoids the deadlock correctly with a same-grain call and `LogAndForget`.
- **Password hashing:** PBKDF2 with a random salt and `FixedTimeEquals`. The hasher is stateless and thread-safe.
- **Client subscriptions:** every client event subscription has a matching unsubscribe. There is no `async void` and no `.Result`/`.Wait()`, and JS interop runs only after the first render.
- **Data-driven rules:** paper dolls, cluster tables and critical tables are data-driven with consistent naming. The virtual-hook design keeps per-unit-type rules local, and the hit-modifier table is easy to audit.
- **Fail-fast configuration and startup:** missing connection strings fail fast, compose `${VAR:?err}` guards are in place, `DatabaseInitializer` is transactional with an advisory lock, and runtime images are Alpine-based and non-root.
- **Enums on the wire:** enums are serialized as strings, so appending values to `UnitFeature` and similar enums is safe for persisted state.

