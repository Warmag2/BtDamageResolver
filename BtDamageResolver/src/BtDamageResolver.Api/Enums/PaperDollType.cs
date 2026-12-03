using System;

namespace Faemiyah.BtDamageResolver.Api.Enums;

/// <summary>
/// Represents different paper doll types in the game.
/// <remarks>There are less of these than real Battletech unit types. Unit types are mapped into paper doll types.</remarks>
/// </summary>
[Serializable]
public enum PaperDollType
{
    /// <summary>
    /// Aerospace fighter paper doll type.
    /// </summary>
    AerospaceFighter,

    /// <summary>
    /// Aerospace capital paper doll type.
    /// </summary>
    AerospaceCapital,

    /// <summary>
    /// Aerodyne aerospace dropship paper doll type.
    /// </summary>
    AerospaceDropshipAerodyne,

    /// <summary>
    /// Spheroid aerospace dropship paper doll type.
    /// </summary>
    AerospaceDropshipSpheroid,

    /// <summary>
    /// Battle armor paper doll type.
    /// </summary>
    BattleArmor,

    /// <summary>
    /// Building paper doll type.
    /// </summary>
    Building,

    /// <summary>
    /// Mech paper doll type.
    /// </summary>
    Mech,

    /// <summary>
    /// Tripod mech paper doll type.
    /// </summary>
    MechTripod,

    /// <summary>
    /// Quad mech paper doll type.
    /// </summary>
    MechQuad,

    /// <summary>
    /// Individual trooper paper doll type.
    /// </summary>
    Trooper,

    /// <summary>
    /// Vehicle paper doll type.
    /// </summary>
    Vehicle,

    /// <summary>
    /// VTOL vehicle paper doll type.
    /// </summary>
    VehicleVtol
}