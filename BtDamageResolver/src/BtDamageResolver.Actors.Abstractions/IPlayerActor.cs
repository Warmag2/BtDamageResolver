using System;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Options;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors.Abstractions;

/// <summary>
/// Interface for the Player actor.
/// </summary>
public interface IPlayerActor : IGrainWithStringKey
{
    /// <summary>
    /// Connect to the selected player actor.
    /// </summary>
    /// <param name="clientId">The id of the browser session making the request, used to key the issued authentication token.</param>
    /// <param name="password">The password for the actor.</param>
    /// <remarks>
    /// If this player actor has not yet been claimed, its password is set to the selected password and the
    /// method returns a success. A successful connection issues a fresh authentication token for the given
    /// browser session without invalidating the tokens of other browser sessions.
    /// </remarks>
    /// <returns><b>True</b> if the connection request succeeded, <b>false</b> otherwise.</returns>
    Task<bool> Connect(Guid clientId, string password);

    /// <summary>
    /// Connect to the selected player actor.
    /// </summary>
    /// <param name="clientId">The id of the browser session making the request.</param>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns><b>True</b> if the connection request succeeded, <b>false</b> otherwise.</returns>
    Task<bool> Connect(Guid clientId, Guid authenticationToken);

    /// <summary>
    /// Disconnect the selected player actor from all games and external data endpoints.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns><b>True</b> if the player actor was disconnected successfully, <b>false</b> otherwise or if the player actor did not exist previously.</returns>
    Task<bool> Disconnect(Guid authenticationToken);

    /// <summary>
    /// Forces a ready state for all players in the same game as you, provided you have the authority.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns><b>True</b> if the state was successfully forced, <b>false</b> otherwise.</returns>
    Task<bool> ForceReady(Guid authenticationToken);

    /// <summary>
    /// Gets the ID of the game this player is currently in.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns>The ID of the game this player is currently in, or null, if not connected to a game.</returns>
    Task<string> GetGameId(Guid authenticationToken);

    /// <summary>
    /// Join a game. If successful, the game ID and password are stored.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <param name="gameId">The game id to connect to.</param>
    /// <param name="password">The password for the game.</param>
    /// <returns><b>True</b> if the client successfully connected to the game, <b>false</b> otherwise.</returns>
    Task<bool> JoinGame(Guid authenticationToken, string gameId, string password);

    /// <summary>
    /// Kicks a player from the game you are currently in, provided you have the authority.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <param name="playerId">The player id to kick.</param>
    /// <returns><b>True</b> if the player was successfully kicked, <b>false</b> otherwise.</returns>
    Task<bool> KickPlayer(Guid authenticationToken, string playerId);

    /// <summary>
    /// Leave the current game.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns><b>True</b> if the client successfully left the game, <b>false</b> otherwise.</returns>
    Task<bool> LeaveGame(Guid authenticationToken);

    /// <summary>
    /// Leave the given game, if this player is still in it.
    /// </summary>
    /// <remarks>
    /// Overload for game actors to use without authentication.
    /// </remarks>
    /// <param name="gameId">The game to leave. If the player is no longer in this game, nothing is done.</param>
    /// <returns><b>True</b> if the client successfully left the game or was no longer in it, <b>false</b> otherwise.</returns>
    Task<bool> LeaveGame(string gameId);

    /// <summary>
    /// Receive an authoritative player state from the game, e.g. after a unit has been moved between players.
    /// </summary>
    /// <remarks>
    /// For game actors to use without authentication.
    /// </remarks>
    /// <param name="playerState">The player state from the game.</param>
    /// <returns><b>True</b> if the player state was newer and was stored, <b>false</b> otherwise.</returns>
    Task<bool> ReceivePlayerState(PlayerState playerState);

    /// <summary>
    /// Request a full list of damage reports from the game the player is currently connected to.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns><b>True</b> if the damage reports were successfully requested, <b>false</b> otherwise.</returns>
    Task<bool> RequestDamageReports(Guid authenticationToken);

    /// <summary>
    /// Request the options for the game this player is in.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns><b>True</b> if the game options were successfully requested, <b>false</b> otherwise.</returns>
    Task<bool> RequestGameOptions(Guid authenticationToken);

    /// <summary>
    /// Request a full game state from the game the player is currently connected to.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns><b>True</b> if the damage reports were successfully requested, <b>false</b> otherwise.</returns>
    Task<bool> RequestGameState(Guid authenticationToken);

    /// <summary>
    /// Request the options for this player.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <returns><b>True</b> if the player options were successfully requested, <b>false</b> otherwise.</returns>
    Task<bool> RequestPlayerOptions(Guid authenticationToken);

    /// <summary>
    /// Process a damage instance.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <param name="damageInstance">The damage request.</param>
    /// <returns><b>True</b> if the damage instance was successfully processed, <b>false</b> otherwise.</returns>
    Task<bool> SendDamageInstance(Guid authenticationToken, DamageInstance damageInstance);

    /// <summary>
    /// Update the options for the game this player is in.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <param name="gameOptions">The game options.</param>
    /// <returns><b>True</b> if the options were successfully updated, <b>false</b> otherwise.</returns>
    Task<bool> SendGameOptions(Guid authenticationToken, GameOptions gameOptions);

    /// <summary>
    /// Update the options for this player.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <param name="playerOptions">The player options.</param>
    /// <returns><b>True</b> if the options were successfully updated, <b>false</b> otherwise.</returns>
    Task<bool> SendPlayerOptions(Guid authenticationToken, PlayerOptions playerOptions);

    /// <summary>
    /// Update the state of this Player actor with data from the client.
    /// </summary>
    /// <param name="authenticationToken">The authentication token.</param>
    /// <param name="playerState">A <see cref="PlayerState"/> object containing the new state for this player.</param>
    /// <returns><b>True</b> if the player state was accepted (including no-op updates with an older timestamp), <b>false</b> if it was rejected.</returns>
    Task<bool> SendPlayerState(Guid authenticationToken, PlayerState playerState);
}