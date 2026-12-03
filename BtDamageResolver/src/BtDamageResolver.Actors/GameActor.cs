using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Faemiyah.BtDamageResolver.Actors.Constants;
using Faemiyah.BtDamageResolver.Actors.Cryptography;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Actors.States;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Services.Abstractions;
using Microsoft.Extensions.Logging;
using Orleans;
using Orleans.Runtime;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// Main implementation of the game actor.
/// </summary>
public partial class GameActor : Grain, IGameActor
{
    private readonly ILogger<GameActor> _logger;
    private readonly ICommunicationServiceClient _communicationServiceClient;
    private readonly IHasher _hasher;
    private readonly IPersistentState<GameActorState> _gameActorState;
    private readonly IPersistentState<GameActorDamageReportState> _gameActorDamageReportState;
    private readonly ILogicUnitFactory _logicUnitFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameActor"/> class.
    /// </summary>
    /// <param name="gameActorState">The state object for this actor.</param>
    /// <param name="gameActorDamageReportState">The state object for this actor containing damage reports.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="communicationServiceClient">The communication service client.</param>
    /// <param name="hasher">The password hasher.</param>
    /// <param name="logicUnitFactory">The unit logic factory.</param>
    public GameActor(
        [PersistentState(nameof(GameActorState), Settings.ActorStateStoreName)] IPersistentState<GameActorState> gameActorState,
        [PersistentState(nameof(GameActorDamageReportState), Settings.ActorStateStoreName)] IPersistentState<GameActorDamageReportState> gameActorDamageReportState,
        ILogger<GameActor> logger,
        ICommunicationServiceClient communicationServiceClient,
        IHasher hasher,
        ILogicUnitFactory logicUnitFactory)
    {
        _gameActorState = gameActorState;
        _gameActorDamageReportState = gameActorDamageReportState;
        _logger = logger;
        _communicationServiceClient = communicationServiceClient;
        _hasher = hasher;
        _logicUnitFactory = logicUnitFactory;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Stores the incoming <paramref name="playerState"/> by reference. This is safe because
    /// Orleans serialises Faemiyah types via the JSON serializer registered in
    /// <c>Silo/Program.cs</c>, so every cross-grain call (including this one) produces a fresh
    /// deep copy at the boundary. If that serializer registration is ever changed to a by-reference
    /// path for intra-silo calls, this method would need to copy defensively to avoid aliasing
    /// <see cref="PlayerActor"/> state.
    /// </remarks>
    public async Task<bool> SendPlayerState(string sendingPlayerId, PlayerState playerState, List<Guid> unitIds)
    {
        // Do not accept player states from players who are not in the game.
        if (!_gameActorState.State.PlayerIds.Contains(sendingPlayerId))
        {
            return false;
        }

        // Reject any attempt by one player to submit state on behalf of another player.
        if (playerState.PlayerId != sendingPlayerId)
        {
            _logger.LogWarning(
                "Security violation in Game {GameId}: player {SendingPlayerId} attempted to submit state for player {TargetPlayerId}. Request rejected.",
                this.GetPrimaryKeyString(),
                sendingPlayerId,
                playerState.PlayerId);
            return false;
        }

        var updated = false;

        if (_gameActorState.State.PlayerStates.TryGetValue(playerState.PlayerId, out var value))
        {
            if (playerState.TimeStamp > value.TimeStamp)
            {
                _logger.LogInformation("Updating player {PlayerId} state with new data from {Timestamp}", playerState.PlayerId, playerState.TimeStamp);
                _gameActorState.State.PlayerStates[playerState.PlayerId] = playerState;
                updated = true;
            }
            else
            {
                _logger.LogInformation(
                    "Discarding update event. Timestamp {StampEvent}, is older than existing timestamp {StampState}.",
                    playerState.TimeStamp,
                    _gameActorState.State.PlayerStates[playerState.PlayerId].TimeStamp);
            }
        }
        else
        {
            _logger.LogInformation("Receiving data from player {Player} with no previous data.", playerState.PlayerId);
            _gameActorState.State.PlayerStates.Add(playerState.PlayerId, playerState);
            updated = true;
        }

        if (updated)
        {
            await CheckGameStateUpdateEvents(unitIds);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> SendDamageInstance(string sendingPlayerId, DamageInstance damageInstance)
    {
        // Do not accept damage instances from players who are not in the game.
        if (!_gameActorState.State.PlayerIds.Contains(sendingPlayerId))
        {
            return false;
        }

        if (!IsUnitInGame(damageInstance.UnitId))
        {
            _logger.LogWarning("In Game {GameId}, player {PlayerId} asked for a damage request against unit {UnitId}, which is not in the game.", this.GetPrimaryKeyString(), sendingPlayerId, damageInstance.UnitId);
            return false;
        }

        var damageReport = ProcessDamageInstance(damageInstance);
        damageReport.Turn = _gameActorState.State.Turn;

        _gameActorDamageReportState.State.DamageReports.Add(damageReport);
        await _gameActorDamageReportState.WriteStateAsync();

        var affectedUnits = ApplyIncomingHeatAndEmp([damageReport]);

        if (affectedUnits.Count > 0)
        {
            // Stamp the affected units and their owners, so that clients adopt the changed consumables
            var timeStamp = DateTime.UtcNow;

            foreach (var playerState in _gameActorState.State.PlayerStates.Values.Where(p => p.UnitEntries.Exists(u => affectedUnits.Contains(u.Id))))
            {
                playerState.TimeStamp = timeStamp;
                playerState.UnitEntries.Where(u => affectedUnits.Contains(u.Id)).ToList().ForEach(u => u.TimeStamp = timeStamp);
            }

            await CheckGameStateUpdateEvents();
        }

        await DistributeDamageReportsToPlayers([damageReport]);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> JoinGame(string playerId, string password)
    {
        if (string.IsNullOrWhiteSpace(playerId) || password == null)
        {
            _logger.LogInformation("In Game {GameId}, player {PlayerId} game connection request is malformed.", this.GetPrimaryKeyString(), playerId);
            return false;
        }

        // Accept any password if the game does not yet have one.
        // Only hash and store a non-empty password; an empty password means the game is not password-protected.
        if (_gameActorState.State.PasswordHash == null)
        {
            if (!string.IsNullOrEmpty(password))
            {
                (_gameActorState.State.PasswordHash, _gameActorState.State.PasswordSalt) = _hasher.Hash(password);
            }
        }
        else if (!_hasher.Verify(password, _gameActorState.State.PasswordSalt, _gameActorState.State.PasswordHash))
        {
            _logger.LogInformation("In Game {GameId}, Player {PlayerId} failed to connect to the game.", this.GetPrimaryKeyString(), playerId);
            return false;
        }

        _gameActorState.State.PlayerIds.Add(playerId);
        _gameActorState.State.TimeStamp = DateTime.UtcNow;
        await _gameActorState.WriteStateAsync();

        _logger.LogInformation("In Game {GameId}, Player {PlayerId} successfully connected to the game.", this.GetPrimaryKeyString(), playerId);

        await CheckGameStateUpdateEvents(refreshGameEntry: true);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> LeaveGame(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
        {
            _logger.LogInformation("In Game {GameId}, player {PlayerId} game disconnection request is malformed.", this.GetPrimaryKeyString(), playerId);
            return false;
        }

        var playerStateRemoved = _gameActorState.State.PlayerStates.Remove(playerId);
        var playerIdRemoved = _gameActorState.State.PlayerIds.Remove(playerId);

        if (playerStateRemoved || playerIdRemoved)
        {
            _gameActorState.State.TimeStamp = DateTime.UtcNow;
            await CheckGameStateUpdateEvents(refreshGameEntry: true);

            _logger.LogInformation("In Game {GameId}, Player {PlayerId} successfully disconnected.", this.GetPrimaryKeyString(), playerId);
        }
        else
        {
            _logger.LogInformation("In Game {GameId} Player {PlayerId}, cannot be disconnected, since the player is not in the game.", this.GetPrimaryKeyString(), playerId);
        }

        return true;
    }

    private bool CheckForPlayerCountEvents()
    {
        var gameWasReset = false;

        // If we have no players, reset turn and erase damage reports
        if (_gameActorState.State.PlayerIds.Count == 0)
        {
            _gameActorState.State.Reset();
            _gameActorDamageReportState.State.Reset();
            gameWasReset = true;
            _logger.LogInformation("Game {GameId} has lost all of its players. Resetting to turn 0 and clearing damage reports.", this.GetPrimaryKeyString());
        }

        // If the admin is no longer in the game, promote one of the remaining players
        if (_gameActorState.State.PlayerStates.Count > 0 && !_gameActorState.State.PlayerStates.ContainsKey(_gameActorState.State.AdminId ?? string.Empty))
        {
            _gameActorState.State.AdminId = _gameActorState.State.PlayerStates.Keys.Order(StringComparer.Ordinal).First();
            _logger.LogInformation("Game {GameId} has no admin. Setting admin id to player {PlayerId}.", this.GetPrimaryKeyString(), _gameActorState.State.AdminId);
        }

        return gameWasReset;
    }

    private GameState GetGameState(bool markStateAsNew)
    {
        // markStateAsNew only affects the top-level GameState.TimeStamp. Per-player TimeStamps
        // are already updated to TurnTimeStamp by CheckForFireEvent when a fire event happens,
        // so this method does not mutate actor state.
        return new GameState
        {
            AdminId = _gameActorState.State.AdminId,
            GameId = this.GetPrimaryKeyString(),
            Players = _gameActorState.State.PlayerStates,
            TimeStamp = markStateAsNew ? DateTime.UtcNow : _gameActorState.State.TimeStamp,
            Turn = _gameActorState.State.Turn,
            TurnTimeStamp = _gameActorState.State.TurnTimeStamp
        };
    }
}