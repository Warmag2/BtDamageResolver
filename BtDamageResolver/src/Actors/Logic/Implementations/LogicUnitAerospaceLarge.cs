using System;
using System.Collections.Generic;
using System.Linq;
using Faemiyah.BtDamageResolver.Actors.Logic.Entities;
using Faemiyah.BtDamageResolver.Actors.Logic.ExpressionSolver;
using Faemiyah.BtDamageResolver.Api;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories.Providers;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Options;
using Faemiyah.BtDamageResolver.Api.Validation;
using Microsoft.Extensions.Logging;

namespace Faemiyah.BtDamageResolver.Actors.Logic.Implementations;

/// <summary>
/// Abstract logic class for large aerospace units (small craft, capital, dropship).
/// </summary>
public abstract class LogicUnitAerospaceLarge : LogicUnitAerospace
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LogicUnitAerospaceLarge"/> class.
    /// </summary>
    /// <param name="logger">The logging interface.</param>
    /// <param name="gameOptions">The game options.</param>
    /// <param name="mathExpression">The math expression parser.</param>
    /// <param name="repositoryProvider">The repository provider.</param>
    /// <param name="resolverRandom">The random number generator.</param>
    /// <param name="unit">The unit.</param>
    protected LogicUnitAerospaceLarge(ILogger<LogicUnitAerospaceLarge> logger, GameOptions gameOptions, IMathExpression mathExpression, RepositoryProvider repositoryProvider, IResolverRandom resolverRandom, UnitEntry unit) : base(logger, gameOptions, mathExpression, repositoryProvider, resolverRandom, unit)
    {
    }

    /// <inheritdoc />
    public override int GetEvasionModifier()
    {
        return 2;
    }

    /// <inheritdoc />
    protected override List<(Weapon Weapon, WeaponEntry WeaponEntry)> GetActiveWeaponsFromBay(WeaponBay weaponBay)
    {
        if (!weaponBay.Weapons.All(w => w.Modifier == weaponBay.Weapons[0].Modifier))
        {
            throw new InvalidOperationException("Malformed weapon bay. Weapons have different static modifiers. Cannot resolve combat.");
        }

        var weaponWeaponEntryPairs = base.GetActiveWeaponsFromBay(weaponBay);

        if (weaponWeaponEntryPairs.Count == 0)
        {
            return [];
        }

        var (successful, weapon) = Weapon.CreateWeaponBayWeapon(weaponWeaponEntryPairs.Select(w => w.Weapon).ToList());

        if (!successful)
        {
            throw new InvalidOperationException("Malformed weapon bay. Cannot resolve combat.");
        }
        else
        {
            return [(weapon, new() { Modifier = weaponBay.Weapons[0].Modifier })];
        }
    }

    /// <inheritdoc />
    protected override void ValidateWeaponBays(RulesValidationResult validationResult)
    {
        // Merging is based on property equality, so if all weapons in a bay merge, any active subset of them merges too
        foreach (var weaponBay in Unit.WeaponBays.Where(w => w.Weapons.Count > 1))
        {
            if (!Weapon.CreateWeaponBayWeapon(weaponBay.Weapons.Select(FormWeapon).ToList()).Successful)
            {
                validationResult.Fail($"Unit of type {Unit.Type} has weapons which cannot be merged in its bay. Offending bay: {weaponBay.Name}.");
            }
        }
    }

    /// <inheritdoc />
    protected override void SpendAmmoForCombatAction(DamageReport hitCalculationDamageReport, CombatAction combatAction)
    {
        // In large aerospace craft, all weapons in the bay fire together, but only the active weapons which are in range expend ammo.
        foreach (var weaponEntry in combatAction.WeaponsAerospace.Where(w => w.State == WeaponState.Active))
        {
            var weapon = FormWeapon(weaponEntry);

            if (weapon.RangeAerospace >= combatAction.RangeBracket)
            {
                SpendAmmo(hitCalculationDamageReport, weapon);
            }
        }
    }
}