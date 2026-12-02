using System;

namespace Faemiyah.BtDamageResolver.Api.Enums;

/// <summary>
/// Stance represents the positioning of an unit from its own point of view. Applies mainly to mechs and infantry.
/// </summary>
[Serializable]
public enum Stance
{
    /// <summary>
    /// Normal stance for all units
    /// </summary>
    Normal,

    /// <summary>
    /// Crouching stance for mechs
    /// </summary>
    Crouch,

    /// <summary>
    /// Dug-in stance for infantry. +2 to hit against
    /// </summary>
    DugIn,

    /// <summary>
    /// Prone stance for infantry and mechs. +1 to hit against. Various effects for mechs
    /// </summary>
    Prone,

    /// <summary>
    /// Light cover stance for infantry. Gives no damage protection but +1 to hit against
    /// </summary>
    Light,

    /// <summary>
    /// Hardened cover stance for infantry. As above, but blocks 50% of damage
    /// </summary>
    Hardened,

    /// <summary>
    /// Heavy cover stance for infantry. As above, but blocks 75% of damage
    /// </summary>
    Heavy
}