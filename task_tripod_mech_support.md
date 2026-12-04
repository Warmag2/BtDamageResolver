# Task: Add full support for tripod mechs (deferred)

## Background

Tripod mechs (`UnitType.MechTripod`) are rare. They appear only on
superheavy mechs and a few other niche designs, so support has been deferred.
Quads (`UnitType.MechQuad`) are fully supported and are the model to follow.

The unit type is half-implemented: the server-side logic and enums exist, but
the data and the client do not. Tripods cannot be selected in the client today
(`CommonData.DictionaryUnitType` does not list `MechTripod`), so the gap is
only reachable by a unit that arrives with that type by some other route.

## Current state

**Present:**
- `UnitType.MechTripod`, `PaperDollType.MechTripod`, `Location.CenterLeg` (Api enums).
- `LogicUnitMechTripod` (only overrides `GetPaperDollType`) and its
  `LogicUnitFactory` case.
- Tripod cases in hit modifiers, primary-target selection, melee/kick/DFA
  transforms, floating criticals, cover (`LogicUnitMechBase.IsBlockedByCover`
  handles `CenterLeg`), unit validation and heat tracking.
  `GetPrimaryTarget` intentionally lists tripods but not quads: tripods have a
  preferred (front) arc, while quads often have a true turret.
- `data/arcdiagram/ArcDiagram_MechTripod.json`,
  `data/criticaldamagetable/CriticalDamageTable_MechTripod_Critical_Structure.json`.
- Client heat display and visual-style switches already include `MechTripod`.

**Missing:**
- **Paper dolls.** No `data/paperdoll/PaperDoll_MechTripod_*.json` exists.
  `LogicUnit.GetDamagePaperDoll` gets `null` from the repository and throws a
  `NullReferenceException`. Because movement heat is resolved for every
  heat-tracking unit each turn, a tripod in a game **crashes every fire event**,
  even if it does not fire or is not targeted.
- **Client paper-doll image.** `FormPaperDoll.razor` has no
  `PaperDollType.MechTripod` case, so it falls through to "Unknown paper doll
  type". There is no `FormPaperDollMechTripod.razor` (inline SVG regions, like
  `FormPaperDollMech.razor` / `FormPaperDollMechQuad.razor`).
- **Unit type selection.** `MechTripod` is not in `CommonData.DictionaryUnitType`.

## Work

1. **Paper-doll data**: add the same 20 files the biped and quad have,
   using the tripod hit-location tables (Interstellar Operations / TacOps):
   - `Normal_{Front,Left,Right,Rear,Top,Bottom}` and their `_Floating` variants (12)
   - `Kick_{Front,Left,Right,Rear}` (4)
   - `Punch_{Front,Left,Right,Rear}` (4)

   Tripod tables add `CenterLeg`; check the kick table and the floating-critical
   mapping in particular.
2. **Rules check**: confirm or override for tripods:
   - `GetCoverModifier` (quad overrides it; tripod inherits the biped value)
   - hull-down and partial-cover leg blocking (`IsBlockedByCover`)
   - `TransformLocation` for critical tables (only a `Structure` table exists, same as quad)
   - any tripod-specific rules (e.g. crew, reduced leg-damage effects) that affect damage resolution
   - add `Location.CenterLeg` to the roll-12 blown-off list in
     `LogicUnitMechBase.ResolveCriticalHit`, ideally by turning the `||` chain into a static
     `HashSet<Location>` of locations that can be blown off
3. **Client**:
   - add `FormPaperDollMechTripod.razor` with SVG regions for every location incl. `CenterLeg`
   - add the `PaperDollType.MechTripod` case in `FormPaperDoll.razor`
   - add `UnitType.MechTripod` to `CommonData.DictionaryUnitType`
   - review the remaining `MechQuad` cases in the client (`CommonData.cs`,
     `VisualStyleController.cs`, `FormUnitEntry.razor`, `FormDamageReport.razor`)
     for any switch that lists `MechQuad` but not `MechTripod`
4. **Data initialization**: the new JSON files are picked up by
   `DatabaseInitializer`; confirm they load into Redis on a fresh run.

## Acceptance criteria

- A game with a tripod completes fire events with the tripod as attacker, as
  target and as bystander, for every `AttackType` × `Direction`, with floating
  criticals on and off.
- Tripod damage reports render with the tripod image and correct locations.
- Tripods can be created and edited in the client.
