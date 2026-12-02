using Faemiyah.BtDamageResolver.Actors.Logic.Entities;
using Faemiyah.BtDamageResolver.Actors.Logic.Extensions;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;

namespace Faemiyah.BtDamageResolver.Actors.Logic;

/// <summary>
/// Partial class for unit logic concerning combat action resolution.
/// </summary>
public partial class LogicUnit
{
    /// <inheritdoc />
    public void TransformCombatAction(DamageReport targetDamageReport, CombatAction combatAction)
    {
        // Streak hits do not actually fire if they would not hit.
        if (combatAction.Weapon.HasFeature(WeaponFeature.Streak, out _) && !combatAction.HitHappened)
        {
            combatAction.ActionHappened = false;
            targetDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, Unit.Id, $"{combatAction.Weapon.Name} does not obtain lock and does not fire"));
        }
        else
        {
            targetDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Fire, Unit.Id, $"{combatAction.Weapon.Name}"));
        }

        // Single missile handling. If AMS destroys the only missile, this causes a total miss.
        // In this type of a case, streak missiles such as a hypothetical SRM-1 would still have fired.
        if (Unit.HasFeature(UnitFeature.Ams) && combatAction.HitHappened && IsSingleMissile(combatAction.Weapon, combatAction.RangeBracket))
        {
            if (combatAction.Weapon.HasFeature(WeaponFeature.AmsImmune, out _))
            {
                targetDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, Unit.Id, "Missile is immune to AMS defenses"));
            }
            else
            {
                var singleMissileDefenseRoll = ResolverRandom.DX(6);
                targetDamageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, Unit.Id, "Ams defense roll against single missile", singleMissileDefenseRoll));
                if (singleMissileDefenseRoll >= 4)
                {
                    combatAction.HitHappened = false;
                    targetDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, Unit.Id, "Missile is destroyed by AMS"));
                }
                else
                {
                    targetDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, Unit.Id, "Missile is not destroyed by AMS"));
                }

                targetDamageReport.SpendAmmoDefender("AMS", 1);
            }
        }
    }

    /// <summary>
    /// Gets an estimated hit chance for the given target number.
    /// </summary>
    /// <param name="targetNumber">The target number.</param>
    /// <returns>The hit chance.</returns>
    protected static decimal GetHitChanceForTargetNumber(int targetNumber)
    {
        switch (targetNumber)
        {
            case < 3: return 1m;
            case 3: return 35m / 36m;
            case 4: return 33m / 36m;
            case 5: return 30m / 36m;
            case 6: return 26m / 36m;
            case 7: return 21m / 36m;
            case 8: return 15m / 36m;
            case 9: return 10m / 36m;
            case 10: return 6m / 36m;
            case 11: return 3m / 36m;
            case 12: return 1m / 36m;
            default: return 0m;
        }
    }

    /// <summary>
    /// Checks whether the weapon fires a single missile, which AMS either destroys completely or not at all.
    /// </summary>
    /// <param name="weapon">The weapon.</param>
    /// <param name="rangeBracket">The range bracket the weapon fires at.</param>
    /// <returns><b>True</b> if the weapon fires a single missile, <b>false</b> otherwise.</returns>
    protected static bool IsSingleMissile(Weapon weapon, RangeBracket rangeBracket)
    {
        return weapon.Type == WeaponType.Missile && (weapon.Damage[rangeBracket] == 1 || !weapon.HasFeature(WeaponFeature.Cluster, out _));
    }

    private CombatAction ResolveHit(DamageReport hitCalculationDamageReport, ILogicUnit target, Arc primaryTargetArc, FiringSolution firingSolution, bool isPrimaryTarget, Weapon weapon, WeaponBay weaponBay, WeaponEntry weaponEntry)
    {
        weapon = weapon.InsertVariables(firingSolution, Unit);
        hitCalculationDamageReport.Log(new AttackLogEntry(AttackLogEntryType.FiringSolution, Unit.Id, weapon.Name));

        var (targetNumber, rangeBracket) = ResolveHitModifier(hitCalculationDamageReport.AttackLog, target, primaryTargetArc, firingSolution, isPrimaryTarget, weapon, weaponEntry);

        // Weapons with target numbers above 12 cannot hit
        if (targetNumber > 12)
        {
            hitCalculationDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, Unit.Id, $"{weapon.Name} cannot hit and will not fire"));

            return new CombatAction
            {
                ActionHappened = false,
                FiringSolution = firingSolution,
                HitHappened = false,
                MarginOfSuccess = 0,
                RangeBracket = rangeBracket,
                UnitType = Unit.Type,
                Troopers = Unit.Troopers,
                Weapon = weapon,
                WeaponsAerospace = weaponBay.Weapons
            };
        }

        var hitRoll = ResolverRandom.D26();
        hitCalculationDamageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, Unit.Id, "To-hit roll", hitRoll));

        var combatAction = new CombatAction
        {
            ActionHappened = true,
            FiringSolution = firingSolution,
            HitHappened = hitRoll >= targetNumber,
            MarginOfSuccess = hitRoll - targetNumber,
            RangeBracket = rangeBracket,
            UnitType = Unit.Type,
            Troopers = Unit.Troopers,
            Weapon = weapon,
            WeaponsAerospace = weaponBay.Weapons
        };

        // Transform combat action if necessary
        target.TransformCombatAction(hitCalculationDamageReport, combatAction);

        if (combatAction.HitHappened)
        {
            hitCalculationDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Hit, Unit.Id, weapon.Name));
        }
        else
        {
            hitCalculationDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Miss, Unit.Id, weapon.Name));
        }

        // Calculate heat based on whether action happened / hit happened
        ResolveHeat(hitCalculationDamageReport, combatAction);

        // Calculate ammo based on whether action happened / hit happened
        ResolveAmmo(hitCalculationDamageReport, combatAction);

        return combatAction;
    }
}