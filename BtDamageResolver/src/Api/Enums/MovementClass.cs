using System;

namespace Faemiyah.BtDamageResolver.Api.Enums;

/// <summary>
/// A movement class.
/// </summary>
[Serializable]
public enum MovementClass
{
    /// <summary>
    /// Unit cannot move.
    /// </summary>
    Immobile,

    /// <summary>
    /// Unit is stationary.
    /// </summary>
    Stationary,

    /// <summary>
    /// Normal movement speed.
    /// </summary>
    Normal,

    /// <summary>
    /// Running/flanking speed.
    /// </summary>
    Fast,

    /// <summary>
    /// MASC/supercharger speed.
    /// </summary>
    Masc,

    /// <summary>
    /// Jumping movement mode.
    /// </summary>
    Jump,

    /// <summary>
    /// Unit is out of control (aerospace).
    /// </summary>
    OutOfControl
}