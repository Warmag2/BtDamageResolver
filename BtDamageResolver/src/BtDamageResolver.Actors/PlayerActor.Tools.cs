using System;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Faemiyah.BtDamageResolver.Actors.States.Types;
using Faemiyah.BtDamageResolver.Api.Entities;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// Player Actor methods for player tools.
/// </summary>
public partial class PlayerActor
{
    /// <inheritdoc />
    public async Task<bool> ForceReady(Guid authenticationToken)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return false;
        }

        if (!IsConnectedToGame())
        {
            _logger.LogWarning("Player {PlayerId} tried to force ready state while not in a game.", this.GetPrimaryKeyString());
            return false;
        }

        _logger.LogInformation("Player {PlayerId} asking Game {GameId} to force ready state for all players.", this.GetPrimaryKeyString(), _playerActorState.State.GameId);
        return await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).ForceReady(this.GetPrimaryKeyString());
    }

    /// <inheritdoc />
    public async Task<bool> KickPlayer(Guid authenticationToken, string playerId)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return false;
        }

        if (!IsConnectedToGame())
        {
            _logger.LogWarning("Player {PlayerId} tried to kick a player while not in a game.", this.GetPrimaryKeyString());
            return false;
        }

        _logger.LogInformation("Player {PlayerId} asking Game {GameId} to kick Player {KickedPlayerId}.", this.GetPrimaryKeyString(), _playerActorState.State.GameId, playerId);
        return await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).KickPlayer(this.GetPrimaryKeyString(), playerId);
    }

    /// <inheritdoc />
    public async Task<bool> ReceivePlayerState(PlayerState playerState)
    {
        if (playerState.TimeStamp <= _playerActorState.State.UpdateTimeStamp)
        {
            _logger.LogInformation(
                "Player {PlayerId} discarding player state from game. Timestamp {StampEvent} is not newer than existing timestamp {StampState}.",
                this.GetPrimaryKeyString(),
                playerState.TimeStamp,
                _playerActorState.State.UpdateTimeStamp);
            return false;
        }

        _logger.LogInformation("Player {PlayerId} receiving player state from game with data from {Timestamp}.", this.GetPrimaryKeyString(), playerState.TimeStamp);
        _playerActorState.State.UpdateTimeStamp = playerState.TimeStamp;
        _playerActorState.State.UnitEntries = new UnitList(playerState.UnitEntries);
        await _playerActorState.WriteStateAsync();

        return true;
    }
}