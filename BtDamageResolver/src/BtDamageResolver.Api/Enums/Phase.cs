namespace Faemiyah.BtDamageResolver.Api.Enums;

/// <summary>
/// A turn phase.
/// </summary>
public enum Phase
{
    /// <summary>
    /// Initiative phase.
    /// </summary>
    Initiative,

    /// <summary>
    /// Movement phase.
    /// </summary>
    Movement,

    /// <summary>
    /// TAG phase.
    /// </summary>
    TargetAcquisition,

    /// <summary>
    /// Artillery weapons landing phase.
    /// </summary>
    Artillery,

    /// <summary>
    /// Normal weapons fire.
    /// </summary>
    Weapon,

    /// <summary>
    /// Melee weapons phase.
    /// </summary>
    Melee,

    /// <summary>
    /// Heat phase.
    /// </summary>
    Heat,

    /// <summary>
    /// End-of-turn phase.
    /// </summary>
    End
}