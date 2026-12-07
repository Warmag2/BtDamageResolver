using System;

namespace Faemiyah.BtDamageResolver.Api.Enums;

/// <summary>
/// The critical damage type.
/// </summary>
/// <remarks>
/// Indicates either a generic critical or an explicit item which has been damaged or destroyed.
/// </remarks>
[Serializable]
public enum CriticalDamageType
{
    /// <summary>
    /// No critical damage.
    /// </summary>
    None,

    /// <summary>
    /// Ammunition hit.
    /// </summary>
    Ammunition,

    /// <summary>
    /// Avionics hit.
    /// </summary>
    Avionics,

    /// <summary>
    /// Extremity (limb or head) blown off.
    /// </summary>
    BlownOff,

    /// <summary>
    /// External bomb hit.
    /// </summary>
    Bomb,

    /// <summary>
    /// Cargo hit.
    /// </summary>
    Cargo,

    /// <summary>
    /// CIC hit.
    /// </summary>
    CombatInformationCenter,

    /// <summary>
    /// Commander injured.
    /// </summary>
    Commander,

    /// <summary>
    /// Control roll required.
    /// </summary>
    Control,

    /// <summary>
    /// Copilot hit.
    /// </summary>
    Copilot,

    /// <summary>
    /// Crew hit.
    /// </summary>
    Crew,

    /// <summary>
    /// Crew killed.
    /// </summary>
    CrewKilled,

    /// <summary>
    /// Crew stunned.
    /// </summary>
    CrewStunned,

    /// <summary>
    /// Unspecified critical (to be rolled by the player).
    /// </summary>
    Critical,

    /// <summary>
    /// Dropship/jumpship docking collar hit.
    /// </summary>
    DockingCollar,

    /// <summary>
    /// Dropship/jumpship bay door hit.
    /// </summary>
    Door,

    /// <summary>
    /// Driver hit (vehicle)
    /// </summary>
    Driver,

    /// <summary>
    /// Engine hit.
    /// </summary>
    Engine,

    /// <summary>
    /// Equipment hit.
    /// </summary>
    Equipment,

    /// <summary>
    /// Fire Control System hit.
    /// </summary>
    Fcs,

    /// <summary>
    /// Flight stabilizer hit.
    /// </summary>
    FlightStabilizer,

    /// <summary>
    /// Fuel hit.
    /// </summary>
    Fuel,

    /// <summary>
    /// Landing gear hit.
    /// </summary>
    Gear,

    /// <summary>
    /// Grav deck hit.
    /// </summary>
    GravDeck,

    /// <summary>
    /// Heat sink hit.
    /// </summary>
    HeatSink,

    /// <summary>
    /// Heavy motive damage (vehicles).
    /// </summary>
    HeavyMotive,

    /// <summary>
    /// Immobilized (vehicles).
    /// </summary>
    Immobilized,

    /// <summary>
    /// Life support hit.
    /// </summary>
    LifeSupport,

    /// <summary>
    /// Light motive damage (vehicles).
    /// </summary>
    LightMotive,

    /// <summary>
    /// Moderate motive damage (vehicles).
    /// </summary>
    ModerateMotive,

    /// <summary>
    /// Pilot hit.
    /// </summary>
    Pilot,

    /// <summary>
    /// Propulsion hit (VTOL vehicles).
    /// </summary>
    Propulsion,

    /// <summary>
    /// Propulsion destroyed (VTOL vehicles).
    /// </summary>
    PropulsionDestroyed,

    /// <summary>
    /// Sensors hit.
    /// </summary>
    Sensors,

    /// <summary>
    /// Stabilizer hit.
    /// </summary>
    Stabilizer,

    /// <summary>
    /// Thruster hit.
    /// </summary>
    Thruster,

    /// <summary>
    /// Turret jammed.
    /// </summary>
    TurretJam,

    /// <summary>
    /// Turret locked in place.
    /// </summary>
    TurretLock,

    /// <summary>
    /// Warp drive hit.
    /// </summary>
    WarpDrive,

    /// <summary>
    /// Warp drive support systems hit.
    /// </summary>
    WarpDriveSupport,

    /// <summary>
    /// Weapon destroyed.
    /// </summary>
    WeaponDestroyed,

    /// <summary>
    /// Broadside weapon destroyed.
    /// </summary>
    /// <remarks>
    /// Broadside has no hit location of its own so specific other locations specify that a broadside weapon was destroyed.
    /// </remarks>
    WeaponDestroyedBroadside,

    /// <summary>
    /// Weapon malfunction.
    /// </summary>
    WeaponMalfunction,
}