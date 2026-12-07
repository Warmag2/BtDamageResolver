using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions.Extensions;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Api.Constants;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Extensions;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// The turn advancement logic for the game actor.
/// </summary>
public partial class GameActor
{
    /// <summary>
    /// Gets the primary target of the unit.
    /// Primary target is the target of the first weapon bay firing into the front (or nose) arc, or the first weapon bay to have a target, if no weapon bays target that arc.
    /// </summary>
    /// <param name="unitEntry">The unit entry to find primary target for.</param>
    /// <returns>The primary target, or Guid.Empty if no target was found.</returns>
    private static (Guid PrimaryTarget, Arc PrimaryTargetArc) GetPrimaryTarget(UnitEntry unitEntry)
    {
        WeaponBay primaryTargetCandidate = null;

        // If unit is not multi-targeting, always use target of first weapon bay.
        if (!unitEntry.MultiTarget)
        {
            return unitEntry.WeaponBays.Count == 0
                ? (Guid.Empty, Arc.Default)
                : (unitEntry.WeaponBays[0].FiringSolution.Target, unitEntry.WeaponBays[0].FiringSolution.RelativeArc);
        }

        // Units that have a clearly defined front arc and at least one of their targets in that arc must find their primary target from that arc.
        switch (unitEntry.Type)
        {
            case UnitType.AerospaceFighter:
            case UnitType.Mech:
            case UnitType.MechTripod:
                primaryTargetCandidate = unitEntry.WeaponBays
                    .Find(w => w.FiringSolution.RelativeArc is Arc.Front or Arc.Nose && w.FiringSolution.Target != Guid.Empty);
                break;
        }
        
        // Units with turrets can select primary target from any arc
        // This is relevant because vehicles and quad mechs may have weapon systems that are fixed to a direction instead of being relative to the
        // torso-twisted arc, and depending on the choice of primary target, weapons in other locations may be able to fire at targets in the same arc.
        // Also use the same logic for any other unit which did not have a target in its front arc.
        if (primaryTargetCandidate == null)
        {
            var firstBayWithTarget = unitEntry.WeaponBays.Find(w => w.FiringSolution.Target != Guid.Empty);

            return firstBayWithTarget == null ? (Guid.Empty, Arc.Default) : (firstBayWithTarget.FiringSolution.Target, firstBayWithTarget.FiringSolution.RelativeArc);
        }

        return (primaryTargetCandidate.FiringSolution.Target, primaryTargetCandidate.FiringSolution.RelativeArc);
    }

    internal static void ProcessUnitAmmo(List<DamageReport> damageReports, UnitEntry unit)
    {
        foreach (var damageReport in damageReports)
        {
            if (damageReport.FiringUnitIds.Contains(unit.Id) && damageReport.ConsumablesAttackers.TryGetValue(unit.Id, out var attackerConsumables))
            {
                foreach (var (ammoType, ammoAmount) in attackerConsumables.AmmoUsage)
                {
                    unit.Consumables.SpendAmmo(ammoType, ammoAmount);
                }
            }

            if (damageReport.TargetUnitId == unit.Id)
            {
                foreach (var (ammoType, ammoAmount) in damageReport.ConsumablesDefender.AmmoUsage)
                {
                    unit.Consumables.SpendAmmo(ammoType, ammoAmount);
                }
            }
        }
    }

    private static void ProcessUnitHeat(List<DamageReport> damageReports, UnitEntry unit)
    {
        var heatGeneratedByThisUnit = damageReports.Where(d => d.FiringUnitIds.Contains(unit.Id)).Sum(damageReport =>
            {
                if (damageReport.ConsumablesAttackers.TryGetValue(unit.Id, out var consumablesForAttacker))
                {
                    return consumablesForAttacker.Heat;
                }

                return 0;
            });

        // Only apply heat if the generation is positive and the unit tracks heat.
        // However, combat computer and other heat generation reductions never take the heat generated below 0.
        if (heatGeneratedByThisUnit > 0)
        {
            unit.Consumables.Heat += heatGeneratedByThisUnit;
        }

        unit.Consumables.Heat -= unit.Sinks;

        // Sinks won't take the heat to negative levels
        if (unit.Consumables.Heat < 0)
        {
            unit.Consumables.Heat = 0;
        }
    }

    private async Task CheckGameStateUpdateEvents(List<Guid> updatedUnits = null, bool refreshGameEntry = false)
    {
        try
        {
            // No need to check against the player timestamp. If we are here, then this actor state has updated by definition
            _gameActorState.State.TimeStamp = DateTime.UtcNow;

            var gameWasReset = CheckForPlayerCountEvents();

            var fireEventHappened = CheckForFireEvent();

            // If fire event happened or when given an empty unit set, process updated target numbers for everything.
            // Otherwise, only for affected units.
            var targetNumberUpdates = fireEventHappened || updatedUnits == null
                ? ProcessTargetNumberUpdatesForUnits()
                : ProcessTargetNumberUpdatesForUnits(updatedUnits);

            // Save states before distributing so clients never get ahead of persisted state.
            await _gameActorState.WriteStateAsync();

            if (fireEventHappened || gameWasReset)
            {
                await _gameActorDamageReportState.WriteStateAsync();
            }

            DistributeGameStateToPlayers(fireEventHappened);
            DistributeTargetNumberUpdatesToPlayers(targetNumberUpdates);

            if (fireEventHappened)
            {
                DistributeDamageReportsToPlayers(_gameActorDamageReportState.State.DamageReports.GetReportsForTurn(_gameActorState.State.Turn));
            }

            // Remark game existence only on events that change lobby-relevant state (join/leave/turn).
            // Per-keystroke player-state edits do not need to refresh the lobby entry, which would otherwise
            // trigger a broadcast storm via GameEntryRepository.AddOrUpdate -> Distribute().
            if (refreshGameEntry || fireEventHappened)
            {
                await GrainFactory.GetGameEntryRepository().AddOrUpdate(
                    new GameEntry
                    {
                        Name = this.GetPrimaryKeyString(),
                        PasswordProtected = _gameActorState.State.PasswordHash != null,
                        Players = _gameActorState.State.PlayerStates.Count,
                        TimeStamp = DateTime.UtcNow
                    });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Game {GameId} experienced a critical failure while running game state update events.", this.GetPrimaryKeyString());

            throw new InvalidOperationException($"Game {this.GetPrimaryKeyString()} experienced a critical failure while running game state update events.", ex);
        }
    }

    /// <summary>
    /// Checks whether fire event should happen.
    /// </summary>
    /// <returns><b>True</b> if a fire event happened, <b>false</b> otherwise.</returns>
    private bool CheckForFireEvent()
    {
        if (_gameActorState.State.PlayerStates.Any(p => !p.Value.IsSpectator) && _gameActorState.State.PlayerStates.Where(p => !p.Value.IsSpectator).All(p => p.Value.IsReady))
        {
            _logger.LogInformation("All players in game {GameId} are ready. Performing fire event for turn {Turn}.", this.GetPrimaryKeyString(), _gameActorState.State.Turn + 1);

            // Clear tagged state before firing tagging weapons
            ClearUnitPenalties(false, true);
            _logger.LogInformation("Firing all tagging weapons in game {GameId}.", this.GetPrimaryKeyString());
            var tagDamageReports = ProcessFireEvent(true);

            // Apply effects from this turn's damage reports for tagging attacks
            ModifyGameStateBasedOnNarcAndTag(tagDamageReports);

            // Fire non-tagging weapons
            _logger.LogInformation("Firing all non-tagging weapons in game {GameId}.", this.GetPrimaryKeyString());
            var damageReports = ProcessFireEvent(false);

            // Apply effects from this turns damage reports for narc attacks
            ModifyGameStateBasedOnNarcAndTag(damageReports);

            // Commit the turn only after both firing passes have succeeded, so that a failed fire event can be retried cleanly
            _gameActorState.State.Turn++;
            _gameActorState.State.TurnTimeStamp = DateTime.UtcNow;

            List<DamageReport> allDamageReports = [.. tagDamageReports, .. damageReports];
            allDamageReports.ForEach(d => d.Turn = _gameActorState.State.Turn); // Set the turn for all produced damage reports to the current turn
            _gameActorDamageReportState.State.DamageReports.AddRange(allDamageReports);

            // Apply all effects and heat from this turn's damage reports
            ClearUnitPenalties(true, false);
            ModifyGameStateBasedOnDamageReports(allDamageReports);

            // Unmark ready in local memory
            foreach (var playerState in _gameActorState.State.PlayerStates.Values)
            {
                playerState.IsReady = false;
                playerState.TimeStamp = _gameActorState.State.TurnTimeStamp;
            }

            return true;
        }

        return false;
    }

    private DamageReport ProcessDamageInstance(DamageInstance damageInstance)
    {
        var logicUnit = GetUnitLogic(damageInstance.UnitId);

        return logicUnit.ResolveDamageInstance(damageInstance, Phase.End, false);
    }

    private List<DamageReport> ProcessFireEvent(bool processOnlyTags)
    {
        var damageReports = new List<DamageReport>();

        // Reset firing solutions with invalid targets
        foreach (var (_, playerState) in _gameActorState.State.PlayerStates.Where(p => !p.Value.IsSpectator))
        {
            foreach (var unit in playerState.UnitEntries)
            {
                foreach (var bay in unit.WeaponBays.Where(b => b.FiringSolution.Target != Guid.Empty && !IsUnitInGame(b.FiringSolution.Target)))
                {
                    var invalidTarget = bay.FiringSolution.Target;
                    bay.FiringSolution.Target = Guid.Empty;
                    bay.TimeStamp = DateTime.UtcNow;
                    _logger.LogWarning(
                        "In game {GameId}, Player {PlayerId} unit {UnitId} tried to fire at an unit {TargetUnitId} which does not exist or is not in the same game.",
                        this.GetPrimaryKeyString(),
                        playerState.PlayerId,
                        unit.Id,
                        invalidTarget);
                }
            }
        }

        // Fire
        foreach (var unit in _gameActorState.State.PlayerStates.Where(p => !p.Value.IsSpectator).SelectMany(p => p.Value.UnitEntries))
        {
            damageReports.AddRange(ProcessUnitFireEvent(unit, processOnlyTags));
        }

        return damageReports;
    }

    private List<DamageReport> ProcessUnitFireEvent(UnitEntry unitEntry, bool processOnlyTags)
    {
        var damageReports = new List<DamageReport>();

        var logicUnitAttacker = GetUnitLogic(unitEntry);

        var (primaryTarget, primaryTargetArc) = GetPrimaryTarget(unitEntry);

        foreach (var weaponBay in unitEntry.WeaponBays)
        {
            // Only fire solutions with targets
            if (unitEntry.MultiTarget)
            {
                if (weaponBay.FiringSolution.Target != Guid.Empty)
                {
                    var logicUnitDefender = GetUnitLogic(weaponBay.FiringSolution.Target);
                    var isPrimaryTarget = weaponBay.FiringSolution.Target == primaryTarget;
                    damageReports.AddRange(logicUnitAttacker.ResolveCombatForBay(logicUnitDefender, primaryTargetArc, weaponBay.FiringSolution, isPrimaryTarget, processOnlyTags, weaponBay));
                }
            }
            else
            {
                // When not multi-targeting, only fire at the primary target.
                // Always use the firing solution from the first bay.
                if (primaryTarget != Guid.Empty)
                {
                    var logicUnitDefender = GetUnitLogic(primaryTarget);
                    damageReports.AddRange(logicUnitAttacker.ResolveCombatForBay(logicUnitDefender, primaryTargetArc, unitEntry.WeaponBays[0].FiringSolution, true, processOnlyTags, weaponBay));
                }
            }
        }

        if (!processOnlyTags && logicUnitAttacker.IsHeatTracking())
        {
            damageReports.Add(logicUnitAttacker.ResolveNonWeaponHeat());
        }

        return damageReports;
    }

    /// <summary>
    /// Processes the target numbers for a given unit.
    /// </summary>
    /// <param name="unitEntry">The unit to calculate target numbers for.</param>
    /// <returns>A list of target number updates.</returns>
    private TargetNumberUpdate ProcessUnitTargetNumbers(UnitEntry unitEntry)
    {
        var targetNumberUpdate = new TargetNumberUpdate
        {
            AmmoEstimate = [],
            AmmoWorstCase = [],
            TargetNumbers = [],
            TimeStamp = DateTime.UtcNow,
            UnitId = unitEntry.Id
        };

        bool setBlankNumbers;
        var logicUnitAttacker = GetUnitLogic(unitEntry);
        ILogicUnit logicUnitDefender = null;

        var (primaryTarget, primaryTargetArc) = GetPrimaryTarget(unitEntry);

        foreach (var weaponBay in unitEntry.WeaponBays)
        {
            var target = unitEntry.MultiTarget ? weaponBay.FiringSolution.Target : primaryTarget;

            // Only calculate for units which are in the game
            if (target != Guid.Empty && IsUnitInGame(target))
            {
                logicUnitDefender = GetUnitLogic(target);
                setBlankNumbers = false;
            }
            else
            {
                setBlankNumbers = true;

                if (target != Guid.Empty)
                {
                    _logger.LogWarning(
                        "In Game {GameId}, unit {UnitId} tried to calculate target numbers for target {TargetUnitId} which does not exist or is not in the same game.",
                        this.GetPrimaryKeyString(),
                        unitEntry.Id,
                        target);
                }
            }

            foreach (var weaponEntry in weaponBay.Weapons.Where(w => w.State == WeaponState.Active))
            {
                if (!setBlankNumbers)
                {
                    var attackLog = new AttackLog();
                    var isPrimaryTarget = target == primaryTarget;

                    var firingSolution = unitEntry.MultiTarget ? weaponBay.FiringSolution : unitEntry.WeaponBays[0].FiringSolution;
                    var (targetNumber, rangeBracket) = logicUnitAttacker.ResolveHitModifier(attackLog, logicUnitDefender, primaryTargetArc, firingSolution, isPrimaryTarget, weaponEntry);

                    var (ammoEstimate, ammoMax) = logicUnitAttacker.ProjectAmmo(targetNumber, rangeBracket, weaponEntry);
                    var (heatEstimate, heatMax) = logicUnitAttacker.ProjectHeat(targetNumber, rangeBracket, weaponEntry);

                    var weaponAmmoCombinedString = string.IsNullOrEmpty(weaponEntry.Ammo) ? $"{weaponEntry.WeaponName}" : $"{weaponEntry.WeaponName} {weaponEntry.Ammo}";
                    targetNumberUpdate.AmmoEstimate.AddIfNotZero(weaponAmmoCombinedString, ammoEstimate);
                    targetNumberUpdate.AmmoWorstCase.AddIfNotZero(weaponAmmoCombinedString, ammoMax);

                    if (logicUnitAttacker.IsHeatTracking())
                    {
                        targetNumberUpdate.HeatEstimate += heatEstimate;
                        targetNumberUpdate.HeatWorstCase += heatMax;
                    }

                    targetNumberUpdate.TargetNumbers.Add(
                        weaponEntry.Id,
                        new TargetNumberUpdateSingleWeapon
                        {
                            CalculationLog = attackLog,
                            TargetNumber = targetNumber,
                        });
                }
                else
                {
                    targetNumberUpdate.TargetNumbers.Add(
                        weaponEntry.Id,
                        new TargetNumberUpdateSingleWeapon
                        {
                            CalculationLog = new AttackLog(),
                            TargetNumber = LogicConstants.InvalidTargetNumber,
                        });
                }
            }
        }

        if (logicUnitAttacker.IsHeatTracking())
        {
            var nonWeaponHeatDamageReport = logicUnitAttacker.ResolveNonWeaponHeat();

            var attackerHeat = nonWeaponHeatDamageReport.ConsumablesAttackers[logicUnitAttacker.Unit.Id].Heat;

            targetNumberUpdate.HeatEstimate += attackerHeat;
            targetNumberUpdate.HeatWorstCase += attackerHeat;
        }

        _logger.LogInformation("GameActor {GameId} calculated new target number values for unit {UnitId}.", this.GetPrimaryKeyString(), unitEntry.Id);

        return targetNumberUpdate;
    }

    private void ModifyGameStateBasedOnNarcAndTag(List<DamageReport> damageReports)
    {
        // Comb through damage reports to find incoming heat damage and EMP damage effects
        foreach (var damageReport in damageReports)
        {
            var narcToTarget = damageReport.DamagePaperDoll.GetTotalDamageOfType(SpecialDamageType.Narc);
            var tagToTarget = damageReport.DamagePaperDoll.GetTotalDamageOfType(SpecialDamageType.Tag);

            var unitEntry = GetUnit(damageReport.TargetUnitId);

            if (narcToTarget > 0)
            {
                unitEntry.Narced = true;
            }

            if (tagToTarget > 0)
            {
                unitEntry.Tagged = true;
            }
        }
    }

    /// <summary>
    /// Applies incoming heat and EMP damage from damage reports to the target units.
    /// </summary>
    /// <param name="damageReports">The damage reports.</param>
    /// <returns>The set of unit IDs whose consumables were changed.</returns>
    private HashSet<Guid> ApplyIncomingHeatAndEmp(List<DamageReport> damageReports)
    {
        var affectedUnits = new HashSet<Guid>();

        foreach (var damageReport in damageReports)
        {
            var heatToTarget = damageReport.DamagePaperDoll.GetTotalDamageOfType(SpecialDamageType.Heat);
            var empToTarget = damageReport.DamagePaperDoll.GetTotalDamageOfType(SpecialDamageType.Emp);

            if (heatToTarget == 0 && empToTarget == 0)
            {
                continue;
            }

            var unitEntry = GetUnit(damageReport.TargetUnitId);

            unitEntry.Consumables.Heat += heatToTarget;
            unitEntry.Consumables.Penalty += empToTarget;
            affectedUnits.Add(unitEntry.Id);
        }

        return affectedUnits;
    }

    private void ModifyGameStateBasedOnDamageReports(List<DamageReport> damageReports)
    {
        ApplyIncomingHeatAndEmp(damageReports);

        // Heat sinks for all units operate after damage resolution
        foreach (var (_, playerState) in _gameActorState.State.PlayerStates)
        {
            foreach (var unitEntry in playerState.UnitEntries)
            {
                if (unitEntry.IsAmmoTracking())
                {
                    ProcessUnitAmmo(damageReports, unitEntry);
                }

                if (unitEntry.IsHeatTracking())
                {
                    ProcessUnitHeat(damageReports, unitEntry);
                }
                else
                {
                    unitEntry.Consumables.Heat = 0;
                }

                unitEntry.TimeStamp = _gameActorState.State.TurnTimeStamp;
            }
        }
    }

    private void ClearUnitPenalties(bool clearPenalty, bool clearTag)
    {
        foreach (var (_, playerState) in _gameActorState.State.PlayerStates)
        {
            foreach (var unitEntry in playerState.UnitEntries)
            {
                if (clearPenalty && unitEntry.Consumables.Penalty != 0)
                {
                    unitEntry.Consumables.Penalty = 0;
                }

                if (clearTag && unitEntry.Tagged)
                {
                    unitEntry.Tagged = false;
                }
            }
        }
    }
}