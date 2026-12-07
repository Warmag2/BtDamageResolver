# Task: Add vehicle paper dolls without Improved Vehicle Survivability (deferred)

## Problem

Every vehicle and VTOL paper doll in `data/paperdoll/` carries
`"Rules": [ "ImprovedVehicleSurvivability" ]`. There are 12 of them: `Vehicle_*` and `VehicleVtol_*`
for each of `Front`, `Left`, `Right`, `Rear`, `Top` and `Bottom`. There are no plain variants.

`LogicUnit.TransformRules` adds the rule to the paper-doll ID only while the game option is active.
The option defaults to on, but an admin can turn it off (`FormOptions.razor`). With it off, the
lookup asks for `Vehicle_Normal_<Direction>` / `VehicleVtol_Normal_<Direction>`
(`PaperDoll.GetIdFromProperties`). The repository returns `null` and
`LogicUnit.GetDamagePaperDoll` throws a `NullReferenceException`. Every attack on a vehicle or a VTOL
then crashes the fire event.

No code change is planned. Until the data exists, turning the rule off crashes the fire event.

## Work

1. Add 12 JSON files under `data/paperdoll/`, copying the existing
   `*_ImprovedVehicleSurvivability.json` files:
   - Remove the `Rules` entry, or leave it as an empty list.
   - Change `LocationMapping` and `CriticalDamageMapping` to the standard Total Warfare ground-vehicle
     and VTOL hit-location tables. Without the rule, these differ mainly in which rolls cause
     criticals and motive hits.
   - Name them `PaperDoll_Vehicle_<Direction>.json` and `PaperDoll_VehicleVtol_<Direction>.json`.
2. Confirm that `DatabaseInitializer` loads them on a fresh run.

## Acceptance criteria

With "Improved vehicle survivability" both on and off, attacks on tracked, wheeled, hover and VTOL
vehicles resolve without errors, from every direction. With the rule off, they use the
standard tables.
