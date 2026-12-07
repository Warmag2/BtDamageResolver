using Faemiyah.BtDamageResolver.Actors.Logic.Entities;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;

namespace Faemiyah.BtDamageResolver.Actors.Logic;

/// <summary>
/// Partial unit logic class concerning ammo.
/// </summary>
public partial class LogicUnit
{
    /// <inheritdoc/>
    public (decimal Estimate, int Max) ProjectAmmo(int targetNumber, RangeBracket rangeBracket, WeaponEntry weaponEntry)
    {
        var hitChance = GetHitChanceForTargetNumber(targetNumber);

        int ammoUsed;

        // This can only be a single weapon or a multiplied weapon.
        // No need to loop through different ammo usages in the bay.
        var weapon = FormWeapon(weaponEntry);

        if (!weapon.UsesAmmo || hitChance == 0m)
        {
            return (0m, 0);
        }

        ammoUsed = weapon.HasFeature(WeaponFeature.Rapid, out var rapidFeatureEntry) ? MathExpression.Parse(rapidFeatureEntry.Data) : 1;

        // If this is a multiplied weapon, multiply the ammo usage
        ammoUsed *= weaponEntry.Amount;

        if (weapon.HasFeature(WeaponFeature.Streak, out var _))
        {
            return (hitChance * ammoUsed, ammoUsed);
        }
        else
        {
            return (ammoUsed, ammoUsed);
        }
    }

    /// <summary>
    /// Resolves the ammo usage of a combat action.
    /// </summary>
    /// <param name="hitCalculationDamageReport">The damage report for hit calculation.</param>
    /// <param name="combatAction">The combat action to process the ammo for.</param>
    protected void ResolveAmmo(DamageReport hitCalculationDamageReport, CombatAction combatAction)
    {
        if (!combatAction.ActionHappened)
        {
            hitCalculationDamageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, Unit.Id, $"Combat action was canceled for {combatAction.Weapon.Name} and no ammo will be expended"));
            return;
        }

        // All units may expend ammo when firing, so an unit type check is skipped
        // Bail out if ammo is not used by this weapon or the combat action was canceled
        if (!combatAction.Weapon.UsesAmmo)
        {
            return;
        }

        SpendAmmoForCombatAction(hitCalculationDamageReport, combatAction);
    }

    /// <summary>
    /// Spends the ammo of a combat action which happened and uses ammo.
    /// </summary>
    /// <param name="hitCalculationDamageReport">The damage report for hit calculation.</param>
    /// <param name="combatAction">The combat action to spend the ammo for.</param>
    protected virtual void SpendAmmoForCombatAction(DamageReport hitCalculationDamageReport, CombatAction combatAction)
    {
        SpendAmmo(hitCalculationDamageReport, combatAction.Weapon);
    }

    /// <summary>
    /// Spends ammo based on rapid fire and other multipliers.
    /// </summary>
    /// <param name="damageReport">The damage report to apply ammo usage to.</param>
    /// <param name="weapon">The weapon to apply ammo usage from.</param>
    protected void SpendAmmo(DamageReport damageReport, Weapon weapon)
    {
        string ammoName;
        var ammoUsed = 1;

        if (!weapon.MultiAmmo)
        {
            ammoName = weapon.Name;
        }
        else
        {
            ammoName = weapon.AmmoProxyName == null ? $"{weapon.Name} {weapon.AppliedAmmo}" : $"{weapon.Name} {weapon.AmmoProxyName}";
        }

        if (weapon.Instances > 1)
        {
            ammoUsed *= weapon.Instances;
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, Unit.Id, $"{weapon.Name} is a multiplied weapon. Ammo usage multiplier", ammoUsed));
        }

        if (weapon.HasFeature(WeaponFeature.Rapid, out var rapidFeatureEntry))
        {
            ammoUsed *= MathExpression.Parse(rapidFeatureEntry.Data);
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, Unit.Id, $"{weapon.Name} rate of fire multiplier for ammo usage", ammoUsed));
        }

        damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, Unit.Id, $"{weapon.Name} number of rounds of ammunition ({ammoName}) expended", ammoUsed));
        damageReport.SpendAmmoAttacker(Unit.Id, ammoName, ammoUsed);
    }
}