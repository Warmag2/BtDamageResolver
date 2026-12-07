using System.Collections.Generic;
using System.Linq;
using Faemiyah.BtDamageResolver.Actors.Logic.Entities;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Extensions;

namespace Faemiyah.BtDamageResolver.Actors.Logic;

/// <summary>
/// General top-level methods for resolving combat.
/// </summary>
public partial class LogicUnit
{
    /// <inheritdoc />
    public virtual List<DamageReport> ResolveCombatForBay(ILogicUnit target, Arc primaryTargetArc, FiringSolution firingSolution, bool isPrimaryTarget, bool processOnlyTags, WeaponBay weaponBay)
    {
        var allDamageReports = new List<DamageReport>();
        var damageReportCombatActionPairs = new List<(DamageReport DamageReport, CombatAction CombatAction)>();

        foreach (var (weapon, weaponEntry) in GetActiveWeaponsFromBay(weaponBay))
        {
            // If processing tags, skip non-tag weapons
            if (processOnlyTags && weapon.AttackType != AttackType.TargetAcquisition)
            {
                continue;
            }

            // If not processing tags, skip tag weapons
            if (!processOnlyTags && weapon.AttackType == AttackType.TargetAcquisition)
            {
                continue;
            }

            // Use the firing solution parameter, not weaponBay.FiringSolution: when not multi-targeting, all bays fire using the firing solution of the first bay.
            var hitCalculationDamageReport = new DamageReport
            {
                Phase = weapon.UsePhase,
                DamagePaperDoll = GetDamagePaperDoll(target, AttackType.Normal, firingSolution.Direction, weapon.SpecialFeatures.Select(w => w.Type).ToList()),
                FiringUnitIds = [Unit.Id],
                FiringUnitNames = new() { { Unit.Id, Unit.Name } },
                TargetUnitId = target.Unit.Id,
                TargetUnitName = target.Unit.Name,
                InitialTroopers = target.Unit.Troopers
            };

            var combatAction = ResolveHit(hitCalculationDamageReport, target, primaryTargetArc, firingSolution, isPrimaryTarget, weapon, weaponBay, weaponEntry);

            damageReportCombatActionPairs.Add((hitCalculationDamageReport, combatAction));
        }

        // Add damage resolution to damage reports based on combat actions
        foreach (var damageReportCombatActionPairsByPhase in damageReportCombatActionPairs.GroupBy(d => d.CombatAction.Weapon.UsePhase))
        {
            var targetDamageReportsForPhase = new List<DamageReport>();
            var selfDamageReportsForPhase = new List<DamageReport>();

            foreach (var (damageReport, combatAction) in damageReportCombatActionPairsByPhase)
            {
                // Do damage resolution only for combat actions which actually happened
                if (combatAction.ActionHappened)
                {
                    // Target is unharmed if no hit happened
                    if (combatAction.HitHappened)
                    {
                        damageReport.Merge(ResolveCombatAction(target, combatAction));
                    }

                    // Attacker may be harmed even if a hit did not occur
                    selfDamageReportsForPhase.AddIfNotNull(ResolveCombatActionSelf(target, combatAction));
                }

                // Hit calculation and combat action pre-calculations are always included
                targetDamageReportsForPhase.Add(damageReport);
            }

            allDamageReports.AddIfNotNull(targetDamageReportsForPhase.Merge());
            allDamageReports.AddIfNotNull(selfDamageReportsForPhase.Merge());
        }

        return allDamageReports;
    }

    /// <summary>
    /// Form the weapon list from weapon entries in a bay.
    /// </summary>
    /// <param name="weaponBay">The bay to form the weapon list from.</param>
    /// <returns>The weapon list formed from weapons in the bay.</returns>
    protected virtual List<(Weapon Weapon, WeaponEntry WeaponEntry)> GetActiveWeaponsFromBay(WeaponBay weaponBay)
    {
        var weapons = new List<(Weapon, WeaponEntry)>();

        foreach (var weaponEntry in weaponBay.Weapons.Where(w => w.State == WeaponState.Active))
        {
            weapons.Add((FormWeapon(weaponEntry), weaponEntry));
        }

        return weapons;
    }
}