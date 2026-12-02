using System;
using System.Collections.Generic;
using System.Linq;
using Faemiyah.BtDamageResolver.Actors.Logic.Entities;
using Faemiyah.BtDamageResolver.Actors.Logic.ExpressionSolver;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Api;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories.Providers;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Options;
using Microsoft.Extensions.Logging;

namespace Faemiyah.BtDamageResolver.Actors.Logic.Implementations;

/// <summary>
/// Abstract base logic class for all aerospace units.
/// </summary>
public abstract class LogicUnitAerospace : LogicUnit
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LogicUnitAerospace"/> class.
    /// </summary>
    /// <param name="logger">The logging interface.</param>
    /// <param name="gameOptions">The game options.</param>
    /// <param name="mathExpression">The math expression parser.</param>
    /// <param name="repositoryProvider">The repository provider.</param>
    /// <param name="resolverRandom">The random number generator.</param>
    /// <param name="unit">The unit.</param>
    protected LogicUnitAerospace(ILogger<LogicUnitAerospace> logger, GameOptions gameOptions, IMathExpression mathExpression, RepositoryProvider repositoryProvider, IResolverRandom resolverRandom, UnitEntry unit) : base(logger, gameOptions, mathExpression, repositoryProvider, resolverRandom, unit)
    {
    }

    /// <inheritdoc />
    public override int GetFeatureModifier(Weapon weapon)
    {
        return GetFeatureModifierAirborne(weapon);
    }

    /// <inheritdoc />
    public override int GetMovementDirectionModifier(Direction direction)
    {
        switch (direction)
        {
            case Direction.Rear:
                return 0;
            case Direction.Front:
                return 1;
            case Direction.Left:
            case Direction.Right:
            case Direction.Bottom:
            case Direction.Top:
                return 2;
            default:
                throw new InvalidOperationException($"Unexpected direction for movement direction modifier: {direction}");
        }
    }

    /// <inheritdoc />
    public override int GetMovementModifier()
    {
        return 0;
    }

    /// <inheritdoc />
    protected override int GetMinimumRangeModifier(FiringSolution firingSolution, Weapon weapon)
    {
        return 0;
    }

    /// <inheritdoc />
    protected override int GetOwnMovementModifier()
    {
        return Unit.MovementClass is MovementClass.OutOfControl or MovementClass.Fast ? 2 : 0;
    }

    /// <inheritdoc />
    protected override RangeBracket GetRangeBracket(FiringSolution firingSolution, Weapon weapon)
    {
        return GetRangeBracketAerospace(weapon, firingSolution.Distance);
    }

    /// <inheritdoc />
    protected override void ResolveCriticalHit(DamageReport damageReport, Guid damageOwnerId, Location location, int criticalThreatRoll, int inducingDamage, int transformedDamage, CriticalDamageTableType criticalDamageTableType)
    {
        var criticalDamageTable = GetCriticalDamageTable(criticalDamageTableType, location);

        if (criticalThreatRoll > 7)
        {
            var aerospaceCriticalHitRoll = ResolverRandom.D26();
            damageReport.DamagePaperDoll.RecordDamage(damageOwnerId, DamageEntry.CreateList(inducingDamage, location, CriticalThreatType.DamageThreshold, criticalDamageTable.Mapping[aerospaceCriticalHitRoll]));
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, damageOwnerId, "Aerospace critical hit roll", aerospaceCriticalHitRoll));
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Critical, damageOwnerId, string.Join(", ", criticalDamageTable.Mapping[aerospaceCriticalHitRoll].Select(c => c.ToString())), transformedDamage, location));
        }
        else
        {
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, "Threat roll does not result in a critical hit"));
        }
    }

    /// <inheritdoc />
    protected override List<DamagePacket> ResolveDamagePackets(DamageReport damageReport, Guid damageOwnerId, ILogicUnit target, CombatAction combatAction, int damage)
    {
        // Missile weapons which do 0 damage have been shot down. Return an empty list.
        if (combatAction.Weapon.Type == WeaponType.Missile && damage <= 0)
        {
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, "Missile weapon has been shot down and does no damage"));
            return [];
        }

        if (combatAction.Weapon.HasFeature(WeaponFeature.Cluster, out _))
        {
            return Clusterize(5, damage, combatAction.Weapon.SpecialDamage);
        }

        if (combatAction.Weapon.HasFeature(WeaponFeature.Rapid, out var rapidFeatureEntry))
        {
            return Clusterize((int)Math.Ceiling((decimal)damage / MathExpression.Parse(rapidFeatureEntry.Data)), damage, combatAction.Weapon.SpecialDamage);
        }

        return Clusterize(damage, damage, combatAction.Weapon.SpecialDamage);
    }

    /// <summary>
    /// Resolve heat for a single hit instance.
    /// </summary>
    /// <remarks>
    /// Calculation for capital ships. Follows the StratOps heat-by-bay rule: only weapons in range of the target produce heat.
    /// </remarks>
    /// <param name="weapon">The combat action to resolve heat for.</param>
    /// <param name="rangeBracket">The range bracket to resolve heat for.</param>
    /// <returns>The heat produced.</returns>
    protected override int ResolveHeatForSingleHit(Weapon weapon, RangeBracket rangeBracket)
    {
        return weapon.Heat[rangeBracket];
    }

    /// <inheritdoc />
    protected override int ResolveTotalOutgoingDamage(DamageReport damageReport, ILogicUnit target, CombatAction combatAction)
    {
        var damageValue = 0;

        switch (combatAction.Weapon.Type)
        {
            case WeaponType.Missile:
                if (target.Unit.HasFeature(UnitFeature.Ams) && !IsSingleMissile(combatAction.Weapon, combatAction.RangeBracket))
                {
                    if (combatAction.Weapon.HasFeature(WeaponFeature.AmsImmune, out _))
                    {
                        damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, Unit.Id, "Missile is immune to AMS defenses"));
                    }
                    else
                    {
                        // Flat AMS reduction of 3 damage for missile weapons.
                        var amsPenalty = 3;
                        damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, Unit.Id, "Defender AMS reduces incoming damage by", amsPenalty));
                        damageValue -= amsPenalty;

                        damageReport.SpendAmmoDefender("AMS", 1);
                    }
                }

                // ECM as a weak AMS, like for land units
                if (target.Unit.HasFeature(UnitFeature.Ecm))
                {
                    var ecmPenalty = 1;
                    damageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, Unit.Id, "Defender ECM roll for cluster damage reduction", ecmPenalty));
                    damageValue -= ecmPenalty;
                }

                break;
        }

        // Glancing blow for cluster aerospace weapons (improvised rule, since aerospace units do not normally use clustering)
        if (combatAction.Weapon.HasFeature(WeaponFeature.Cluster, out _) && target.IsGlancingBlow(combatAction.MarginOfSuccess))
        {
            var glancingBlowPenalty = 3;
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, Unit.Id, $"Unit feature {UnitFeature.NarrowLowProfile} modifies received cluster damage by", glancingBlowPenalty));
            damageValue -= glancingBlowPenalty;
        }

        // If there is any incoming damage at all, it can be reduced, but not under 1
        var incomingDamage = combatAction.Weapon.DamageAerospace[combatAction.RangeBracket];
        damageValue = Math.Max(incomingDamage > 0 ? 1 : 0, damageValue + incomingDamage);
        damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, Unit.Id, "Total damage value", damageValue));

        return damageValue;
    }
}