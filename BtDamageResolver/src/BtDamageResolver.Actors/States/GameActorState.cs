using System;
using System.Collections.Generic;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Options;

namespace Faemiyah.BtDamageResolver.Actors.States;

/// <summary>
/// The internal state of a game actor.
/// </summary>
[Serializable]
public class GameActorState
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GameActorState"/> class.
    /// </summary>
    public GameActorState()
    {
        TimeStamp = DateTime.UtcNow;
        PlayerIds = [];
        Options = new();
        PasswordHash = null;
        PasswordSalt = null;
        PlayerStates = [];
    }

    /// <summary>
    /// The ID of the game administrator.
    /// </summary>
    public string AdminId { get; set; }

    /// <summary>
    /// The players in the game.
    /// </summary>
    public HashSet<string> PlayerIds { get; set; }

    /// <summary>
    /// The game options.
    /// </summary>
    public GameOptions Options { get; set; }

    /// <summary>
    /// The game password hash.
    /// </summary>
    public byte[] PasswordHash { get; set; }

    /// <summary>
    /// The game password salt.
    /// </summary>
    public byte[] PasswordSalt { get; set; }

    /// <summary>
    /// The player states.
    /// </summary>
    public SortedDictionary<string, PlayerState> PlayerStates { get; set; }

    /// <summary>
    /// The update timestamp.
    /// </summary>
    public DateTime TimeStamp { get; set; }

    /// <summary>
    /// The turn the game is on.
    /// </summary>
    public int Turn { get; set; }

    /// <summary>
    /// The timestamp for when the turn was processed.
    /// </summary>
    public DateTime TurnTimeStamp { get; set; }

    /// <summary>
    /// Reset the game turn to 0 and clear all player tracking and the game password.
    /// </summary>
    public void Reset()
    {
        TurnTimeStamp = DateTime.UtcNow;
        Turn = 0;
        PlayerIds.Clear();
        AdminId = null;
        PasswordHash = null;
        PasswordSalt = null;
    }
}