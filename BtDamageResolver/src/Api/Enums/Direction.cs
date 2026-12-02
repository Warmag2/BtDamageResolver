using System;

namespace Faemiyah.BtDamageResolver.Api.Enums;

/// <summary>
/// Represents the direction of incoming damage, which determines what properties the paperdoll should have.
/// </summary>
/// <remarks>
/// Same for all units, regardless of their paper dolls.
/// </remarks>
[Serializable]
public enum Direction
{
    /// <summary>
    /// Fire incoming from the front.
    /// </summary>
    Front,

    /// <summary>
    /// Fire incoming from the left side.
    /// </summary>
    Left,

    /// <summary>
    /// Fire incoming from the right side.
    /// </summary>
    Right,

    /// <summary>
    /// Fire incoming from the rear.
    /// </summary>
    Rear,

    /// <summary>
    /// Fire incoming from the top.
    /// </summary>
    Top,

    /// <summary>
    /// Fire incoming from the bottom.
    /// </summary>
    Bottom
}