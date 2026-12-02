using System;

namespace Faemiyah.BtDamageResolver.Api.Enums;

/// <summary>
/// Possible hit locations.
/// </summary>
[Serializable]
public enum Location
{
    /// <summary>
    /// Reroll this location.
    /// </summary>
    Reroll,

    /// <summary>
    /// Head location.
    /// </summary>
    Head,

    /// <summary>
    /// Left torso location.
    /// </summary>
    LeftTorso,

    /// <summary>
    /// Right torso location.
    /// </summary>
    RightTorso,

    /// <summary>
    /// Center torso location.
    /// </summary>
    CenterTorso,

    /// <summary>
    /// Rear left torso location.
    /// </summary>
    RearLeftTorso,

    /// <summary>
    /// Rear right torso location.
    /// </summary>
    RearRightTorso,

    /// <summary>
    /// Rear center torso location.
    /// </summary>
    RearCenterTorso,

    /// <summary>
    /// Left arm location.
    /// </summary>
    LeftArm,

    /// <summary>
    /// Right arm location.
    /// </summary>
    RightArm,

    /// <summary>
    /// Left leg location.
    /// </summary>
    LeftLeg,

    /// <summary>
    /// Right leg location.
    /// </summary>
    RightLeg,

    /// <summary>
    /// Center leg location (tripod mechs).
    /// </summary>
    CenterLeg,

    /// <summary>
    /// Left front leg location (quad mechs).
    /// </summary>
    FrontLeftLeg,

    /// <summary>
    /// Right front leg location (quad mechs).
    /// </summary>
    FrontRightLeg,

    /// <summary>
    /// Left rear leg location (quad mechs).
    /// </summary>
    RearLeftLeg,

    /// <summary>
    /// Right rear leg location (quad mechs).
    /// </summary>
    RearRightLeg,

    /// <summary>
    /// Generic left.
    /// </summary>
    Left,

    /// <summary>
    /// Generic right.
    /// </summary>
    Right,

    /// <summary>
    /// Generic front / nose.
    /// </summary>
    Front,

    /// <summary>
    /// Generic rear / aft
    /// </summary>
    Rear,

    /// <summary>
    /// Fore-left location (aerospace capital ships).
    /// </summary>
    FrontLeft,

    /// <summary>
    /// Fore-right location (aerospace capital ships).
    /// </summary>
    FrontRight,

    /// <summary>
    /// Aft-left location (aerospace capital ships).
    /// </summary>
    RearLeft,

    /// <summary>
    /// Aft-right location (aerospace capital ships).
    /// </summary>
    RearRight,

    /// <summary>
    /// Turret (vehicles).
    /// </summary>
    Turret,

    /// <summary>
    /// Propulsion (VTOL vehicles).
    /// </summary>
    Propulsion,

    /// <summary>
    /// BattleArmor trooper.
    /// </summary>
    BattleArmor,

    /// <summary>
    /// Individual trooper.
    /// </summary>
    Trooper,

    /// <summary>
    /// Single-block internal structure (aerospace).
    /// </summary>
    Structure
}