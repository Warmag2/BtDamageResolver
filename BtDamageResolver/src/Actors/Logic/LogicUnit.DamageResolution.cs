using System;
using System.Collections.Generic;
using Faemiyah.BtDamageResolver.Actors.Logic.Entities;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;

namespace Faemiyah.BtDamageResolver.Actors.Logic;

/// <summary>
/// Logic unit methods that concern damage packet application, i.e. damage resolution.
/// </summary>
public partial class LogicUnit
{
    /// <inheritdoc />
    public void ApplyDamagePackets(DamageReport damageReport, Guid damageOwnerId, List<DamagePacket> damagePackets, FiringSolution firingSolution, int? marginOfSuccess)
    {
        foreach (var damagePacket in damagePackets)
        {
            var (location, criticalDamageTableType) = GetLocation(damageReport, damageOwnerId, firingSolution.Cover, damageReport.DamagePaperDoll.PaperDoll);

            if (IsBlockedByCover(firingSolution.Cover, location))
            {
                damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, $"Hit to {location} blocked by cover"));

                continue;
            }

            // Unfortunately we still have to do transformations at this point, as certain locations and armor types receive damage differently
            var transformedDamage = TransformDamageAmountBasedOnLocation(damageReport, damageOwnerId, location, damagePacket.Damage);

            damageReport.DamagePaperDoll.RecordDamage(damageOwnerId, new DamageEntry(transformedDamage, location));
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Damage, damageOwnerId, transformedDamage, location));

            foreach (var specialDamageEntry in damagePacket.SpecialDamageEntries)
            {
                if (specialDamageEntry.Type != SpecialDamageType.None)
                {
                    switch (specialDamageEntry.Type)
                    {
                        case SpecialDamageType.Critical:
                        case SpecialDamageType.Motive:
                            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, "Weapon special damage induces a critical damage threat"));

                            var criticalTableType = specialDamageEntry.Type == SpecialDamageType.Critical ? CriticalDamageTableType.Critical : CriticalDamageTableType.Motive;

                            var criticalDamageTable = GetCriticalDamageTable(criticalTableType, location);

                            // Critical rolls from damage may have a modifier.
                            var criticalThreatRoll = ResolverRandom.D26();
                            damageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, damageOwnerId, "Critical threat", criticalThreatRoll));
                            var specialDamageThreatModifier = MathExpression.Parse(specialDamageEntry.Data);
                            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, damageOwnerId, "Critical threat damage source modifier", specialDamageThreatModifier));
                            var glancingBlowModifier = marginOfSuccess.HasValue && IsGlancingBlow(marginOfSuccess.Value) ? -2 : 0;
                            if (glancingBlowModifier != 0)
                            {
                                damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, damageOwnerId, "Critical threat glancing blow modifier", glancingBlowModifier));
                            }

                            var specialDamageEntryCriticalThreatRoll = criticalThreatRoll + specialDamageThreatModifier + glancingBlowModifier;

                            if (criticalTableType == CriticalDamageTableType.Motive)
                            {
                                var motiveHitModifier = GetMotiveHitModifier();
                                damageReport.Log(new AttackLogEntry(AttackLogEntryType.Calculation, damageOwnerId, "Motive threat unit type modifier", motiveHitModifier));
                                specialDamageEntryCriticalThreatRoll += motiveHitModifier;
                            }

                            specialDamageEntryCriticalThreatRoll = Math.Clamp(specialDamageEntryCriticalThreatRoll, 2, 12);
                            damageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, damageOwnerId, "Modified critical threat", specialDamageEntryCriticalThreatRoll));

                            if (criticalDamageTable.Mapping[specialDamageEntryCriticalThreatRoll].Exists(c => c != CriticalDamageType.None))
                            {
                                // Critical damage threats coming from special damage (AP Ammo, Retractable Blade) never do multiple critical effects. Take the first.
                                var criticalDamageType = criticalDamageTable.Mapping[specialDamageEntryCriticalThreatRoll][0];
                                damageReport.DamagePaperDoll.RecordDamage(damageOwnerId, new DamageEntry(damagePacket.Damage, location, CriticalThreatType.Normal, criticalDamageType));
                                damageReport.Log(new AttackLogEntry(AttackLogEntryType.Critical, damageOwnerId, criticalDamageType.ToString(), 0, location));
                            }
                            else
                            {
                                damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, "Threat roll does not result in a critical hit"));
                            }

                            break;
                        default:
                            damageReport.DamagePaperDoll.RecordDamage(damageOwnerId, new DamageEntry(int.Parse(specialDamageEntry.Data), location, specialDamageEntry.Type));
                            damageReport.Log(new AttackLogEntry(AttackLogEntryType.SpecialDamage, damageOwnerId, specialDamageEntry.Type.ToString(), int.Parse(specialDamageEntry.Data), location));
                            break;
                    }
                }
            }

            if (criticalDamageTableType != CriticalDamageTableType.None)
            {
                var criticalThreatRoll = ResolverRandom.D26();

                if (criticalDamageTableType == CriticalDamageTableType.Motive)
                {
                    damageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, damageOwnerId, "Motive Hit threat", criticalThreatRoll));
                }
                else
                {
                    damageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, damageOwnerId, "Critical Hit threat", criticalThreatRoll));
                }

                ResolveCriticalHit(damageReport, damageOwnerId, location, criticalThreatRoll, damagePacket.Damage, transformedDamage, criticalDamageTableType);
            }
        }
    }

    /// <summary>
    /// Gets the modifier to motive hits for this unit type.
    /// </summary>
    /// <returns>The modifier to motive hit application.</returns>
    protected virtual int GetMotiveHitModifier()
    {
        return 0;
    }

    /// <summary>
    /// Resolve a critical hit.
    /// </summary>
    /// <param name="damageReport">The damage report to append to.</param>
    /// <param name="damageOwnerId">The ID of the unit dealing the damage.</param>
    /// <param name="location">The location the hit occurs in.</param>
    /// <param name="criticalThreatRoll">The critical threat roll.</param>
    /// <param name="inducingDamage">The inducing damage.</param>
    /// <param name="transformedDamage">The transformed damage (location, armor).</param>
    /// <param name="criticalDamageTableType">The critical damage table type.</param>
    /// <returns>A task which finishes when the critical hit has been resolved.</returns>
    protected virtual void ResolveCriticalHit(DamageReport damageReport, Guid damageOwnerId, Location location, int criticalThreatRoll, int inducingDamage, int transformedDamage, CriticalDamageTableType criticalDamageTableType)
    {
        damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, "Unit type does not take critical hits"));
    }

    /// <summary>
    /// Transform damage based on hit location.
    /// </summary>
    /// <param name="damageReport">The damage report to append to.</param>
    /// <param name="damageOwnerId">The ID of the instigator of the damage.</param>
    /// <param name="location">The location.</param>
    /// <param name="damage">The amount of damage before transformation.</param>
    /// <returns>The transformed damage amount.</returns>
    protected virtual int TransformDamageAmountBasedOnLocation(DamageReport damageReport, Guid damageOwnerId, Location location, int damage)
    {
        return damage;
    }

    private (Location Location, CriticalDamageTableType CriticalDamageTableType) GetLocation(DamageReport damageReport, Guid damageOwnerId, Cover cover, PaperDoll paperDoll)
    {
        var (hitLocation, location) = RollHitLocation(damageReport, damageOwnerId, cover, paperDoll, false);

        if (location == Location.Reroll)
        {
            damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, "Location will be rerolled"));
            (_, location) = RollHitLocation(damageReport, damageOwnerId, cover, paperDoll, true);
        }

        var criticalDamageTableType = paperDoll.CriticalDamageMapping[hitLocation];

        return (location, criticalDamageTableType);
    }

    private (int HitLocation, Location Location) RollHitLocation(DamageReport damageReport, Guid damageOwnerId, Cover cover, PaperDoll paperDoll, bool forceValidHit)
    {
        Location location;
        int hitLocation;
        var ready = false;

        if(cover == Cover.HullDown)
        {
            switch(Unit.Type)
            {
                // Magic value for hull down cover hits - always hit turret
                case UnitType.VehicleHover:
                case UnitType.VehicleTracked:
                case UnitType.VehicleWheeled:
                    return (10, Location.Turret);
                default:
                    break;
            }
        }

        do
        {
            // A paper doll with 11 keys is assumed to be a 2d6 table
            hitLocation = paperDoll.LocationMapping.Keys.Count switch
            {
                11 => ResolverRandom.D26(),
                _ => ResolverRandom.DX(paperDoll.LocationMapping.Keys.Count)
            };

            damageReport.Log(new AttackLogEntry(AttackLogEntryType.DiceRoll, damageOwnerId, "Location", hitLocation));

            var locationList = paperDoll.LocationMapping[hitLocation];

            // Return a random entry from the location list, if it has more than one entry
            location = locationList[ResolverRandom.Next(locationList.Count)];

            if (locationList.Count != 1)
            {
                damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, $"Selecting {location} from {locationList.Count} possible entries for this hit location"));
            }

            if (forceValidHit)
            {
                if (location == Location.Reroll)
                {
                    damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, $"Location {location} will be rerolled as a valid hit is required"));
                }
                else if (IsBlockedByCover(cover, location))
                {
                    damageReport.Log(new AttackLogEntry(AttackLogEntryType.Information, damageOwnerId, $"Location {location} will be rerolled as it would be blocked by cover and a valid hit is required"));
                }
                else
                {
                    ready = true;
                }
            }
            else
            {
                ready = true;
            }
        }
        while (!ready);

        return (hitLocation, location);
    }
}
