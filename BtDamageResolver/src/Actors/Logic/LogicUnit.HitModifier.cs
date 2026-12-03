using System;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Api.Constants;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;

namespace Faemiyah.BtDamageResolver.Actors.Logic;

/// <summary>
/// Top-level abstract logic class for hit modifier resolution.
/// </summary>
public abstract partial class LogicUnit
{
    private static readonly int[] MovementModifierArray = [0, 0, 0, 1, 1, 2, 2, 3, 3, 3, 4, 4, 4, 4, 4, 4, 4, 4, 5, 5, 5, 5, 5, 5, 5, 6];

    /// <inheritdoc/>
    public (int TargetNumber, RangeBracket RangeBracket) ResolveHitModifier(AttackLog attackLog, ILogicUnit target, Arc primaryTargetArc, FiringSolution firingSolution, bool isPrimaryTarget, WeaponEntry weaponEntry)
    {
        return ResolveHitModifier(attackLog, target, primaryTargetArc, firingSolution, isPrimaryTarget, FormWeapon(weaponEntry), weaponEntry);
    }

    /// <inheritdoc />
    public (int TargetNumber, RangeBracket RangeBracket) ResolveHitModifier(AttackLog attackLog, ILogicUnit target, Arc primaryTargetArc, FiringSolution firingSolution, bool isPrimaryTarget, Weapon weapon, WeaponEntry weaponEntry)
    {
        var rangeBracket = GetRangeBracket(firingSolution, weapon);

        var modifiers = new (string Label, int Value)[]
        {
            ("Base hit modifier", GetBaseSkillModifier(weapon)),
            ("Hit modifier from multiple targets", GetMultiTargetModifier(primaryTargetArc, firingSolution, isPrimaryTarget, weapon)),
            ("Hit modifier from heat effects", Unit.GetHeatAttackPenalty()),
            ("Hit modifier from EMP effects", GetPenaltyModifier()),
            ("Hit modifier from firing solution", GetFiringSolutionModifier(firingSolution)),
            ("Hit modifier from range", GetRangeModifier(rangeBracket) + GetMinimumRangeModifier(firingSolution, weapon)),
            ("Hit modifier from target armor", GetArmorModifier(rangeBracket, target)),
            ("Hit modifier from weapon properties", GetWeaponModifier(weapon)),
            ("Hit modifier from weapon entry properties", weaponEntry.Modifier),
            ("Hit modifier from unit targeting computer", GetTargetingComputerModifier(weapon)),
            ("Hit modifier from unit type", target.GetUnitTypeModifier()),
            ("Hit modifier from cover", target.GetCoverModifier(firingSolution.Cover)),
            ("Hit modifier from target stance", target.GetStanceModifier(weapon, firingSolution.Distance)),
            ("Hit modifier from movement direction", target.GetMovementDirectionModifier(firingSolution.Direction)),
            ("Hit modifier from target movement class", GetMovementClassModifierInternal(target, weapon)),
            ("Hit modifier from target movement amount", GetMovementModifierBase(target, weapon)),
            ("Hit modifier from target evasion", GetEvasionModifier(target)),
            ("Hit modifier from own movement", GetOwnMovementModifier()),
            ("Hit modifier from own evasion", GetOwnEvasionModifier(weapon)),
            ("Hit modifier from weapon features", GetWeaponFeatureModifier(target.Unit, weapon)),
            ("Hit modifier from weather effects", GetWeatherModifier(weapon)),
            ("Hit modifier from unit quirks", GetQuirkModifier(target, weapon)),
        };

        var modifierTotal = 0;
        foreach (var (label, value) in modifiers)
        {
            attackLog.Append(new AttackLogEntry(AttackLogEntryType.Calculation, Unit.Id, label, value));
            modifierTotal += value;
        }

        attackLog.Append(new AttackLogEntry(AttackLogEntryType.Calculation, Unit.Id, "Target number", modifierTotal));

        return (modifierTotal, rangeBracket);
    }

    /// <inheritdoc />
    public virtual int GetCoverModifier(Cover cover)
    {
        return 0;
    }

    /// <inheritdoc />
    public virtual int GetEvasionModifier()
    {
        return 0;
    }

    /// <inheritdoc />
    public virtual int GetMovementClassModifier()
    {
        return GetMovementClassModifierBase();
    }

    /// <inheritdoc />
    public virtual int GetMovementDirectionModifier(Direction direction)
    {
        return 0;
    }

    /// <inheritdoc />
    public virtual int GetMovementModifier()
    {
        return MovementModifierArray[Math.Clamp(Unit.Movement, 0, 25)];
    }

    /// <inheritdoc />
    public virtual int GetStanceModifier(Weapon weapon, int distance)
    {
        return 0;
    }

    /// <inheritdoc />
    public virtual int GetUnitTypeModifier()
    {
        return 0;
    }

    /// <summary>
    /// Determine the range bracket for an aerospace weapon.
    /// </summary>
    /// <param name="weapon">The weapon in use.</param>
    /// <param name="distance">Distance to target.</param>
    /// <remarks>Yes, this looks like hardcoded shit, but it's because the ranges for aerospace are hardcoded in the rules.</remarks>
    /// <returns>The Range bracket that the target is in.</returns>
    protected static RangeBracket GetRangeBracketAerospace(Weapon weapon, int distance)
    {
        int outOfRange;

        var rangeMultiplier = weapon.CapitalScale ? 2 : 1;

        switch (weapon.RangeAerospace)
        {
            case RangeBracket.Short:
                outOfRange = 6 * rangeMultiplier + 1;
                break;
            case RangeBracket.Medium:
                outOfRange = 12 * rangeMultiplier + 1;
                break;
            case RangeBracket.Long:
                outOfRange = 20 * rangeMultiplier + 1;
                break;
            case RangeBracket.Extreme:
                outOfRange = 25 * rangeMultiplier + 1;
                break;
            default:
                throw new ArgumentOutOfRangeException($"Aerospace range should not be of type {weapon.RangeAerospace}.");
        }

        if (distance >= outOfRange)
        {
            return RangeBracket.OutOfRange;
        }

        if (distance <= 6 * rangeMultiplier)
        {
            return RangeBracket.Short;
        }

        if (distance <= 12 * rangeMultiplier)
        {
            return RangeBracket.Medium;
        }

        if (distance <= 20 * rangeMultiplier)
        {
            return RangeBracket.Long;
        }

        return RangeBracket.Extreme;
    }

    /// <summary>
    /// Get penalty caused by minimum range.
    /// </summary>
    /// <param name="firingSolution">The firing solution for the weapon.</param>
    /// <param name="weapon">The weapon used.</param>
    /// <returns>The modifier for firing below weapon minimum range.</returns>
    protected virtual int GetMinimumRangeModifier(FiringSolution firingSolution, Weapon weapon)
    {
        if (weapon.RangeMinimum > 0 && firingSolution.Distance <= weapon.RangeMinimum)
        {
            return weapon.RangeMinimum - firingSolution.Distance + 1;
        }

        return 0;
    }

    /// <summary>
    /// Movement class modifier for a jump-capable unit.
    /// </summary>
    /// <returns>Modifier based on an units movement class.</returns>
    protected int GetMovementClassModifierJumpCapable()
    {
        if (Unit.MovementClass == MovementClass.Jump)
        {
            return Unit.HasFeature(UnitFeature.NimbleJumper) ? 2 : 1;
        }

        return GetMovementClassModifierBase();
    }

    /// <summary>
    /// Gets the movement modifier from the own non-jumping movement of a ground unit.
    /// </summary>
    /// <returns>The movement modifier from the own non-jumping movement of a ground unit.</returns>
    protected int GetOwnMovementModifierGround()
    {
        switch (Unit.MovementClass)
        {
            case MovementClass.Normal:
                return 1;
            case MovementClass.Fast:
            case MovementClass.Masc:
                return Unit.HasFeature(UnitFeature.StabilizedWeapons) ? 1 : 2;
            default:
                return 0;
        }
    }

    /// <summary>
    /// Gets the hit modifier to movement from the units own movement.
    /// </summary>
    /// <returns>The movement modifier from the units own movement.</returns>
    protected virtual int GetOwnMovementModifier()
    {
        return 0;
    }

    /// <summary>
    /// Gets the range bracket for a weapon in the context of this unit and a specific weapon bay.
    /// </summary>
    /// <param name="firingSolution">The firing solution for the weapon.</param>
    /// <param name="weapon">The weapon to get the range bracket for.</param>
    /// <returns>The range bracket for a weapon in the context of this unit.</returns>
    protected virtual RangeBracket GetRangeBracket(FiringSolution firingSolution, Weapon weapon)
    {
        return GetRangeBracketGround(firingSolution.Distance, weapon);
    }

    /// <summary>
    /// Gets the modifier to hit from firing point-blank.
    /// </summary>
    /// <returns>The modifier to hit from firing point-blank.</returns>
    protected virtual int GetRangeModifierPointBlank()
    {
        // Point blank weapon attacks are only allowed for Infantry and Battle Armor.
        // Therefore, default to invalid attack.
        return LogicConstants.InvalidTargetNumber;
    }

    private static int GetArmorModifier(RangeBracket rangeBracket, ILogicUnit target)
    {
        if (target.Unit.HasFeature(UnitFeature.ArmorStealth))
        {
            switch (rangeBracket)
            {
                case RangeBracket.Medium:
                    return 1;
                case RangeBracket.Long:
                case RangeBracket.Extreme:
                    return 2;
                default:
                    return 0;
            }
        }

        return 0;
    }

    private int GetBaseSkillModifier(Weapon weapon)
    {
        switch (weapon.AttackType)
        {
            case AttackType.Normal:
            case AttackType.TargetAcquisition:
            case AttackType.Artillery:
                return Unit.Gunnery;
            case AttackType.Melee:
            case AttackType.Kick:
            case AttackType.Punch:
                return Unit.Piloting;
            default:
                throw new ArgumentOutOfRangeException(nameof(weapon), weapon.AttackType, $"Attack type {weapon.AttackType} of weapon {weapon.Name} has no base skill.");
        }
    }

    private static int GetEvasionModifier(ILogicUnit target)
    {
        switch (target.Unit.Type)
        {
            case UnitType.AerospaceCapital:
            case UnitType.AerospaceDropshipAerodyne:
            case UnitType.AerospaceDropshipSpheroid:
            case UnitType.AerospaceFighter:
                if (target.Unit.Evading)
                {
                    return target.GetEvasionModifier();
                }

                return 0;
            default:
                return 0;
        }
    }

    private int GetMovementClassModifierBase()
    {
        if (Unit.MovementClass == MovementClass.Immobile)
        {
            return -4;
        }

        return 0;
    }

    private static int GetMovementClassModifierInternal(ILogicUnit target, Weapon weapon)
    {
        var modifier = target.GetMovementClassModifier();

        // Homing missile weapons ignore defender movement class modifier if the target is tagged
        // This is because modifiers from movement class such as jumping are part of the Target Movement Modifier.
        if (modifier > 0 &&
            weapon.HasFeature(WeaponFeature.Homing, out _) &&
            target.Unit.Tagged)
        {
            return 0;
        }

        return modifier;
    }

    private static int GetMovementModifierBase(ILogicUnit target, Weapon weapon)
    {
        // Homing missile weapons ignore defender movement modifier if the target is tagged
        if (weapon.HasFeature(WeaponFeature.Homing, out _) && target.Unit.Tagged)
        {
            return 0;
        }

        return target.GetMovementModifier();
    }

    /// <summary>
    /// Determine the range bracket for a ground weapon.
    /// </summary>
    /// <param name="weapon">The weapon to use.</param>
    /// <param name="distance">The distance to target.</param>
    private static RangeBracket GetRangeBracketGround(int distance, Weapon weapon)
    {
        // Allow short range to be selected if point blank and short ranges are the same
        if (distance <= weapon.Range[RangeBracket.PointBlank] && weapon.Range[RangeBracket.PointBlank] < weapon.Range[RangeBracket.Short])
        {
            return RangeBracket.PointBlank;
        }

        if (distance <= weapon.Range[RangeBracket.Short])
        {
            return RangeBracket.Short;
        }

        if (distance <= weapon.Range[RangeBracket.Medium])
        {
            return RangeBracket.Medium;
        }

        if (distance <= weapon.Range[RangeBracket.Long])
        {
            return RangeBracket.Long;
        }

        if (distance <= weapon.Range[RangeBracket.Extreme])
        {
            return RangeBracket.Extreme;
        }

        return RangeBracket.OutOfRange;
    }

    private static int GetWeaponModifier(Weapon weapon)
    {
        return weapon.HitModifier;
    }

    private int GetFiringSolutionModifier(FiringSolution firingSolution)
    {
        var baseModifier = firingSolution.AttackModifier;

        if (Unit.HasFeature(UnitFeature.ActiveProbe) && baseModifier > 0)
        {
            baseModifier--;
        }

        if (Unit.HasFeature(UnitFeature.ImprovedSensors) && baseModifier > 0)
        {
            baseModifier--;
        }

        return baseModifier;
    }

    private int GetMultiTargetModifier(Arc primaryTargetArc, FiringSolution firingSolution, bool isPrimaryTarget, Weapon weapon)
    {
        // Primary target is always 0 penalty
        if (isPrimaryTarget)
        {
            return 0;
        }

        // Multi-target feature negates multi-target penalty
        if (Unit.HasFeature(UnitFeature.MultiTarget))
        {
            return 0;
        }

        // Multi-target penalty does not apply to melee attacks
        if (weapon.Type == WeaponType.Melee)
        {
            return 0;
        }

        switch (Unit.Type)
        {
            case UnitType.AerospaceCapital:
            case UnitType.AerospaceDropshipAerodyne:
            case UnitType.AerospaceDropshipSpheroid:
            case UnitType.Building:
            case UnitType.Infantry:
                return 0;
            case UnitType.BattleArmor:
                // At this point we know that this is a secondary target - BA multi-target penalty is always 1.
                return 1;
            case UnitType.AerospaceFighter:
            case UnitType.Mech:
            case UnitType.MechTripod:
                // Front arc for secondary targets is 1 penalty, all other arcs are 2 penalty.
                switch (firingSolution.RelativeArc)
                {
                    case Arc.Front:
                    case Arc.Nose:
                        return 1;
                    default:
                        return 2;
                }
            case UnitType.MechQuad:
            case UnitType.VehicleHover:
            case UnitType.VehicleVtol:
            case UnitType.VehicleTracked:
            case UnitType.VehicleWheeled:
                // Front arc for same target as primary is 1 penalty, all other arcs are 2 penalty.
                if (firingSolution.RelativeArc == primaryTargetArc)
                {
                    return 1;
                }
                else
                {
                    return 2;
                }
            default:
                throw new NotImplementedException($"Handling for unit type {Unit.Type} not implemented.");
        }
    }

    private int GetOwnEvasionModifier(Weapon weapon)
    {
        if (Unit.Evading)
        {
            switch (Unit.Type)
            {
                case UnitType.AerospaceCapital:
                case UnitType.AerospaceDropshipAerodyne:
                case UnitType.AerospaceDropshipSpheroid:
                    if (weapon.HasFeature(WeaponFeature.IgnoreOwnEvasion, out _))
                    {
                        return 0;
                    }

                    return 2;
                case UnitType.AerospaceFighter:
                    return LogicConstants.InvalidTargetNumber;
                default:
                    return 0;
            }
        }

        return 0;
    }

    private int GetPenaltyModifier()
    {
        return Math.Max(0, Math.Min(Unit.Consumables.Penalty, 2));
    }

    private int GetQuirkModifier(ILogicUnit target, Weapon weapon)
    {
        var modifier = 0;

        if (Unit.HasFeature(UnitFeature.TargetingAntiAir))
        {
            switch (target.Unit.Type)
            {
                case UnitType.AerospaceCapital:
                case UnitType.AerospaceDropshipAerodyne:
                case UnitType.AerospaceDropshipSpheroid:
                case UnitType.AerospaceFighter:
                case UnitType.VehicleVtol:
                    modifier -= 2;
                    break;
            }
        }

        if (Unit.HasFeature(UnitFeature.BattleFists) && weapon.AttackType == AttackType.Punch)
        {
            modifier -= 1;
        }

        return modifier;
    }

    private int GetRangeModifier(RangeBracket rangeBracket)
    {
        switch (rangeBracket)
        {
            case RangeBracket.PointBlank:
                return GetRangeModifierPointBlank();
            case RangeBracket.Short:
                if (Unit.HasFeature(UnitFeature.TargetingShortRange))
                {
                    return -1;
                }

                return 0;
            case RangeBracket.Medium:
                if (Unit.HasFeature(UnitFeature.TargetingMediumRange))
                {
                    return 1;
                }

                return 2;
            case RangeBracket.Long:
                if (Unit.HasFeature(UnitFeature.TargetingLongRange))
                {
                    return 3;
                }

                return 4;
            case RangeBracket.Extreme:
                if (Unit.HasFeature(UnitFeature.TargetingExtremeRange))
                {
                    return 5;
                }

                return 6;
            case RangeBracket.OutOfRange:
                return LogicConstants.InvalidTargetNumber; // Out-of-range weapon attacks are not allowed
            default:
                throw new ArgumentOutOfRangeException(nameof(rangeBracket), rangeBracket, "Penalty for this range bracket could not be determined.");
        }
    }

    private int GetTargetingComputerModifier(Weapon weapon)
    {
        if (Unit.HasFeature(UnitFeature.TargetingComputer) && weapon.HasFeature(WeaponFeature.TargetingComputerValid, out _))
        {
            return -1;
        }

        return 0;
    }

    private int GetWeaponFeatureModifier(UnitEntry target, Weapon weapon)
    {
        var modifier = 0;

        switch (target.Type)
        {
            case UnitType.AerospaceCapital:
            case UnitType.AerospaceDropshipAerodyne:
            case UnitType.AerospaceDropshipSpheroid:
            case UnitType.AerospaceFighter:
            case UnitType.VehicleVtol:
                if (weapon.HasFeature(WeaponFeature.Flak, out var flakFeatureEntry))
                {
                    modifier += MathExpression.Parse(flakFeatureEntry.Data);
                }

                break;
        }

        if (weapon.HasFeature(WeaponFeature.Homing, out _) && target.Narced)
        {
            modifier -= 1;
        }

        return modifier;
    }

    private int GetWeatherModifier(Weapon weapon)
    {
        var penalty = GameOptions.PenaltyAll;

        switch (weapon.Type)
        {
            case WeaponType.Ballistic:
                penalty += GameOptions.PenaltyBallistic;
                break;
            case WeaponType.Energy:
                penalty += GameOptions.PenaltyEnergy;
                break;
            case WeaponType.Melee:
                break;
            case WeaponType.Missile:
                penalty += GameOptions.PenaltyMissile;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(weapon), "Invalid weapon type.");
        }

        return penalty;
    }
}