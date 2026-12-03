using System;
using System.Linq;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Faemiyah.BtDamageResolver.Actors.States.Types;
using Faemiyah.BtDamageResolver.Api.Constants;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// Partial class for player actor containing client connection methods.
/// </summary>
public partial class PlayerActor
{
    /// <inheritdoc/>
    public async Task<bool> Connect(Guid clientId, string password)
    {
        if (password == null)
        {
            _logger.LogError("Player {PlayerId} connection request is malformed.", this.GetPrimaryKeyString());
            return false;
        }

        // Generate new password hash and salt if this user has not been accessed before
        if (_playerActorState.State.PasswordHash == null)
        {
            (_playerActorState.State.PasswordHash, _playerActorState.State.PasswordSalt) = _hasher.Hash(password);
            await _playerActorState.WriteStateAsync();
            _logger.LogInformation("New password and salt created for Player {PlayerId}.", this.GetPrimaryKeyString());
        }

        if (_hasher.Verify(password, _playerActorState.State.PasswordSalt, _playerActorState.State.PasswordHash))
        {
            // Issue a fresh token for this browser session only, leaving other sessions untouched.
            var authenticationToken = new AuthenticationToken(Guid.NewGuid(), DateTime.UtcNow);
            PruneExpiredAuthenticationTokens();
            _playerActorState.State.AuthenticationTokens[clientId] = authenticationToken;
            await _playerActorState.WriteStateAsync();

            await PerformConnectionActions(authenticationToken.Token, clientId);

            return true;
        }

        _logger.LogWarning("Player {PlayerId} has received a failed connection request from a client. Incorrect password.", this.GetPrimaryKeyString());

        await SendErrorMessageToClient($"Player {this.GetPrimaryKeyString()} has received a failed connection request from a client. Incorrect password.");

        // Signal the failure explicitly so the client discards any stored credentials.
        await SendDataToClient(EventNames.ConnectionResponse, GetConnectionResponse(false, Guid.Empty, clientId));

        return false;
    }

    /// <inheritdoc/>
    public async Task<bool> Connect(Guid clientId, Guid authenticationToken)
    {
        if (await CheckAuthentication(authenticationToken))
        {
            await PerformConnectionActions(authenticationToken, clientId);

            return true;
        }

        _logger.LogWarning("Player {PlayerId} has received a failed connection request from a client. Incorrect or expired authentication token.", this.GetPrimaryKeyString());

        await SendErrorMessageToClient($"Player {this.GetPrimaryKeyString()} has received a failed connection request from a client. Incorrect or expired authentication token. Please login with a password.");

        // Signal the failure explicitly so the client discards the stale stored token.
        await SendDataToClient(EventNames.ConnectionResponse, GetConnectionResponse(false, Guid.Empty, clientId));

        return false;
    }

    /// <inheritdoc />
    public async Task<bool> Disconnect(Guid authenticationToken)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            _logger.LogWarning("Player {PlayerId} has received a failed disconnection request from a client. Incorrect password.", this.GetPrimaryKeyString());
            return false;
        }

        if (IsConnectedToGame() && !await LeaveGame(authenticationToken))
        {
            _logger.LogWarning("Player {PlayerId} has failed to disconnect while signing out.", this.GetPrimaryKeyString());
            await SendErrorMessageToClient($"Inconsistent state. Player {this.GetPrimaryKeyString()} Unable to sign out of the active game. {_playerActorState.State.GameId}");
        }

        // Signing out revokes this browser session's token so a later reconnect requires a password.
        var clientId = _playerActorState.State.AuthenticationTokens.First(pair => pair.Value.Token == authenticationToken).Key;
        RemoveAuthenticationToken(authenticationToken);

        // Persist before responding so the client never sees a "disconnected" response that the
        // server later forgets due to a failed write or deactivation.
        await _playerActorState.WriteStateAsync();
        await SendDataToClient(EventNames.ConnectionResponse, GetConnectionResponse(false, Guid.Empty, clientId));

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> JoinGame(Guid authenticationToken, string gameId, string password)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return false;
        }

        if (IsConnectedToGame())
        {
            if (gameId != _playerActorState.State.GameId)
            {
                _logger.LogWarning("Player {PlayerId} trying to connect to game {NewGameId} while being connected to game {OldGameId}. Disconnecting first.", this.GetPrimaryKeyString(), gameId, _playerActorState.State.GameId);
                if (!await LeaveGame(authenticationToken))
                {
                    _logger.LogError("Player {PlayerId} failed to disconnect from {OldGameId}. Cannot join another game.", this.GetPrimaryKeyString(), _playerActorState.State.GameId);
                    await SendErrorMessageToClient($"Inconsistent state. Player {this.GetPrimaryKeyString()} claims to be a member of game {_playerActorState.State.GameId} but cannot disconnect.");
                    return false;
                }
            }
            else
            {
                _logger.LogInformation("Player {PlayerId} trying to connect to a game {GameId} while already connected to it. Falling back to resending join request.", this.GetPrimaryKeyString(), gameId);
            }
        }

        return await JoinGameInternal(gameId, password);
    }

    /// <inheritdoc />
    public async Task<bool> LeaveGame(string gameId)
    {
        if (gameId != _playerActorState.State.GameId)
        {
            _logger.LogInformation("Player {PlayerId} was asked to leave game {GameId}, but is no longer in it.", this.GetPrimaryKeyString(), gameId);
            return true;
        }

        return await LeaveGameInternal();
    }

    /// <inheritdoc />
    public async Task<bool> LeaveGame(Guid authenticationToken)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return false;
        }

        return await LeaveGameInternal();
    }

    private async Task<bool> LeaveGameInternal()
    {
        if (!IsConnectedToGame())
        {
            _logger.LogInformation("Player {PlayerId} tried to disconnect from game but is not in a game.", this.GetPrimaryKeyString());
            await MarkDisconnectedStateAndSendToClient();

            return true;
        }

        if (await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).LeaveGame(this.GetPrimaryKeyString()))
        {
            _logger.LogInformation("Player {PlayerId} successfully disconnected from the game {GameId}.", this.GetPrimaryKeyString(), _playerActorState.State.GameId);
            await MarkDisconnectedStateAndSendToClient();

            return true;
        }

        _logger.LogInformation("Player {PlayerId} failed to disconnect from the {GameId}.", this.GetPrimaryKeyString(), _playerActorState.State.GameId);

        return false;
    }

    private async Task<bool> JoinGameInternal(string gameId, string password)
    {
        var gameActor = GrainFactory.GetGrain<IGameActor>(gameId);

        if (await gameActor.JoinGame(this.GetPrimaryKeyString(), password))
        {
            _logger.LogInformation("Player {PlayerId} successfully connected to the game {GameId}.", this.GetPrimaryKeyString(), gameId);
            _playerActorState.State.GameId = gameId;
            await _playerActorState.WriteStateAsync();

            // When we connect to a game, the game is not guaranteed to have our state. Send it and mark all units as updated.
            await gameActor.SendPlayerState(this.GetPrimaryKeyString(), GetPlayerState(), _playerActorState.State.UnitEntries.UnitIds);

            // Fetch game data on join
            await gameActor.RequestGameOptions(this.GetPrimaryKeyString());
            await gameActor.RequestDamageReports(this.GetPrimaryKeyString());

            // Connection state has been updated, so respond with it. The token is not re-sent here;
            // it was already delivered by the connection response of the original login.
            await SendDataToClient(EventNames.ConnectionResponse, GetConnectionResponse(true, Guid.Empty));

            return true;
        }

        _logger.LogInformation("Player {PlayerId} failed to connect to the game {GameId}.", this.GetPrimaryKeyString(), gameId);

        return false;
    }

    private async Task MarkDisconnectedStateAndSendToClient()
    {
        _playerActorState.State.GameId = null;
        _playerActorState.State.UpdateTimeStamp = DateTime.UtcNow;

        // Persist the cleared GameId before notifying the client. Otherwise the actor could
        // deactivate (or the silo could die) after the client has been told it disconnected,
        // leaving stale GameId in persistent storage and resurrecting it on next activation.
        await _playerActorState.WriteStateAsync();

        await SendOnlyThisPlayerGameStateToClient();
        await SendDataToClient(EventNames.ConnectionResponse, GetConnectionResponse(true, Guid.Empty));
    }

    private async Task PerformConnectionActions(Guid authenticationToken, Guid clientId)
    {
        _logger.LogInformation("Player {PlayerId} received a successful connection request from a client.", this.GetPrimaryKeyString());

        // Send personal state objects
        await SendDataToClient(EventNames.PlayerOptions, _playerActorState.State.Options);

        // Ask for game-related state objects
        await RequestGameOptions(authenticationToken);
        await RequestGameState(authenticationToken);
        await RequestDamageReports(authenticationToken);
        await RequestTargetNumbers();

        // Respond with a connection response carrying the token, addressed only to the requesting browser session.
        await SendDataToClient(EventNames.ConnectionResponse, GetConnectionResponse(true, authenticationToken, clientId));
    }
}