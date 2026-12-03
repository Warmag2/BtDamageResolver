using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Faemiyah.BtDamageResolver.Actors.States.Types;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Events;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Options;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// Partial class for player actor containing data transfer methods.
/// </summary>
public partial class PlayerActor
{
    /// <inheritdoc />
    public async Task<bool> SendDamageInstance(Guid authenticationToken, DamageInstance damageInstance)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return false;
        }

        if (IsConnectedToGame())
        {
            return await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).SendDamageInstance(this.GetPrimaryKeyString(), damageInstance);
        }

        _logger.LogWarning("Player {PlayerId} asked for a damage request, but is not connected to a game.", this.GetPrimaryKeyString());

        return false;
    }

    /// <inheritdoc />
    public async Task<bool> SendGameOptions(Guid authenticationToken, GameOptions gameOptions)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return false;
        }

        _logger.LogInformation("Player {PlayerId} is trying to set game options.", this.GetPrimaryKeyString());

        return
            IsConnectedToGame() &&
            await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).SendGameOptions(this.GetPrimaryKeyString(), gameOptions);
    }

    /// <inheritdoc />
    public async Task<bool> SendPlayerState(Guid authenticationToken, PlayerState playerState)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return false;
        }

        // Validate unit entries and do not proceed if they contain data that would compromise the rules engine.
        // This player state is not updated with invalid state.
        var errorMessageStringBuilder = new System.Text.StringBuilder();
        var unitsWithErrors = new HashSet<Guid>();

        foreach (var unit in playerState.UnitEntries)
        {
            // Game options do not affect validation
            var validationResult = _logicUnitFactory.CreateFrom(new GameOptions(), unit).Validate();

            if (!validationResult.IsValid)
            {
                errorMessageStringBuilder.AppendLine($"Unit {unit.Name} ({unit.Id}) has the following errors: {validationResult}");
                unitsWithErrors.Add(unit.Id);
                _logger.LogWarning("Player {PlayerId} is sending invalid data for unit {UnitId}. Reason: {ValidationResult}", this.GetPrimaryKeyString(), unit.Id, validationResult);
            }
        }

        if (unitsWithErrors.Count > 0)
        {
            await SendErrorMessageToClient(new ClientErrorEvent(errorMessageStringBuilder.ToString(), unitsWithErrors));
            return false;
        }

        try
        {
            if (playerState.TimeStamp > _playerActorState.State.UpdateTimeStamp)
            {
                var updatedUnits = _playerActorState.State.UnitEntries.AreNewOrNewer(playerState.UnitEntries);

                _logger.LogInformation("Updating player {PlayerId} state with new data from {Timestamp}", this.GetPrimaryKeyString(), playerState.TimeStamp);
                var unitEntries = new UnitList(playerState.UnitEntries);
                _playerActorState.State.IsReady = playerState.IsReady;
                _playerActorState.State.IsSpectator = playerState.IsSpectator;
                _playerActorState.State.UpdateTimeStamp = playerState.TimeStamp;
                _playerActorState.State.UnitEntries = unitEntries;

                // Save this state first and wait for save to finish to avoid any race conditions
                // arising from changes incurred by uploading the state to the game actor.
                await _playerActorState.WriteStateAsync();

                // If we are connected to the game, also push player state to the game actor to be distributed to other players.
                if (IsConnectedToGame() &&
                    !await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).SendPlayerState(this.GetPrimaryKeyString(), playerState, updatedUnits))
                {
                    _logger.LogWarning("Game {GameId} rejected state update from player {PlayerId}.", _playerActorState.State.GameId, this.GetPrimaryKeyString());
                    return false;
                }

                return true;
            }

            _logger.LogInformation(
                "Discarding update event for player {PlayerId}. Timestamp {StampEvent}, is older than existing timestamp {StampState}.",
                this.GetPrimaryKeyString(),
                playerState.TimeStamp,
                _playerActorState.State.UpdateTimeStamp);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing player state update for player {PlayerId}.", this.GetPrimaryKeyString());
            // TODO: Send a generic error message instead of exception details once development stabilizes.
            await SendErrorMessageToClient($"{ex.Message}\n{ex.StackTrace}");
        }

        return false;
    }

    /// <inheritdoc />
    public async Task<bool> SendPlayerOptions(Guid authenticationToken, PlayerOptions playerOptions)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return false;
        }

        if (playerOptions.TimeStamp <= _playerActorState.State.Options.TimeStamp)
        {
            _logger.LogInformation(
                "Discarding player options for player {PlayerId}. Timestamp {StampEvent} is not newer than existing timestamp {StampState}.",
                this.GetPrimaryKeyString(),
                playerOptions.TimeStamp,
                _playerActorState.State.Options.TimeStamp);

            return true;
        }

        _playerActorState.State.Options = playerOptions;
        await _playerActorState.WriteStateAsync();

        _logger.LogInformation("Player {PlayerId} updated player options.", this.GetPrimaryKeyString());

        return true;
    }
}