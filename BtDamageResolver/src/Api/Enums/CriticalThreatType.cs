using System;

namespace Faemiyah.BtDamageResolver.Api.Enums;

/// <summary>
/// The type of the threat which induced a critical damage.
/// </summary>
[Serializable]
public enum CriticalThreatType
{
    /// <summary>
    /// Critical threat induced by damage threshold being exceeded.
    /// </summary>
    DamageThreshold,

    /// <summary>
    /// Normal critical hit.
    /// </summary>
    Normal
}