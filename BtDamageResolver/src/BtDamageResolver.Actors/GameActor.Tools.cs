using System;
using System.Linq;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Faemiyah.BtDamageResolver.Actors.Extensions;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// A partial class for GameActor containing game tools.
/// </summary>
public partial class GameActor
{
    /// <inheritdoc />
    public async Task<bool> KickPlayer(string askingPlayerId, string playerId)
    {
        if (askingPlayerId != _gameActorState.State.AdminId)
        {
            _logger.LogWarning("In Game {GameId}, Player {PlayerId} failed to kick player {PlayerToKickId}. No admin authority.", this.GetPrimaryKeyString(), askingPlayerId, playerId);
            return false;
        }

        if (askingPlayerId == playerId)
        {
            _logger.LogWarning("In Game {GameId}, Player {PlayerId} tried to kick himself. Disallowing.", this.GetPrimaryKeyString(), playerId);
            return false;
        }

        // Remove the player from game state immediately via a direct same-grain call.
        // This is a plain method call (not through a grain reference), so it runs
        // in the current activation with no scheduling and no deadlock risk.
        await LeaveGame(playerId);

        // Asynchronously notify the kicked player's own actor so it can clear its game state.
        // Must NOT be awaited: the player actor may currently be waiting on this grain,
        // which would cause a deadlock. When it eventually processes LeaveGame it will
        // call back into GameActor.LeaveGame(), which is idempotent and handles the
        // already-removed case gracefully. The game ID ensures that a player who has meanwhile
        // switched games is not removed from the new one. Use LogAndForget so failures surface
        // in the log instead of being silently swallowed by .Ignore().
        GrainFactory.GetGrain<IPlayerActor>(playerId).LeaveGame(this.GetPrimaryKeyString())
            .LogAndForget(_logger, "Failed to notify kicked player {PlayerId} in Game {GameId}.", playerId, this.GetPrimaryKeyString());

        _logger.LogInformation("In Game {GameId}, Player {PlayerId} successfully kicked player {PlayerToKickId}.", this.GetPrimaryKeyString(), askingPlayerId, playerId);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ForceReady(string askingPlayerId)
    {
        if (askingPlayerId == _gameActorState.State.AdminId)
        {
            foreach (var state in _gameActorState.State.PlayerStates.Values)
            {
                state.IsReady = true;
            }

            _logger.LogInformation("In Game {GameId}, Player {PlayerId} successfully forced ready state for all players.", this.GetPrimaryKeyString(), _gameActorState.State.AdminId);

            await CheckGameStateUpdateEvents();

            return true;
        }

        _logger.LogWarning("In Game {GameId}, Player {PlayerId} failed to force ready state for all players. No admin authority.", this.GetPrimaryKeyString(), askingPlayerId);

        return false;
    }

    /// <inheritdoc />
    public async Task<bool> MoveUnit(string askingPlayerId, Guid unitId, string playerId)
    {
        var ownerKvp = _gameActorState.State.PlayerStates
            .SingleOrDefault(p => p.Value.UnitEntries.Exists(u => u.Id == unitId));

        if (ownerKvp.Key == null)
        {
            _logger.LogWarning("Game {GameId} refusing to move unit {UnitId}. Unit not found.", this.GetPrimaryKeyString(), unitId);
            return false;
        }

        var unitOwner = ownerKvp.Key;

        if (playerId == unitOwner)
        {
            _logger.LogWarning("Game {GameId} refusing to move unit {UnitId} to Player {ReceivingPlayerId}. Unit owner would not change.", this.GetPrimaryKeyString(), unitId, playerId);

            return false;
        }

        if (!_gameActorState.State.PlayerStates.TryGetValue(playerId, out var receiverState))
        {
            _logger.LogWarning("Game {GameId} refusing to move unit {UnitId} to Player {ReceivingPlayerId}. Receiving player is not in the game.", this.GetPrimaryKeyString(), unitId, playerId);

            return false;
        }

        if (askingPlayerId == unitOwner || askingPlayerId == _gameActorState.State.AdminId)
        {
            var unit = GetUnit(unitId);
            var ownerState = _gameActorState.State.PlayerStates[unitOwner];

            if (ownerState.UnitEntries.Remove(unit))
            {
                receiverState.UnitEntries.Add(unit);

                // Stamp both states so that clients and player actors prefer the moved state over older edits
                var timeStamp = DateTime.UtcNow;
                ownerState.TimeStamp = timeStamp;
                receiverState.TimeStamp = timeStamp;

                await CheckGameStateUpdateEvents();

                // Must NOT be awaited: either player actor may currently be waiting on this grain, which would cause a deadlock.
                GrainFactory.GetGrain<IPlayerActor>(unitOwner).ReceivePlayerState(ownerState)
                    .LogAndForget(_logger, "Failed to notify Player {PlayerId} of unit move in Game {GameId}.", unitOwner, this.GetPrimaryKeyString());
                GrainFactory.GetGrain<IPlayerActor>(playerId).ReceivePlayerState(receiverState)
                    .LogAndForget(_logger, "Failed to notify Player {PlayerId} of unit move in Game {GameId}.", playerId, this.GetPrimaryKeyString());

                return true;
            }
        }

        _logger.LogWarning("Game {GameId} failed to move Unit {UnitId} from Player {SendingPlayerId} to Player {ReceivingPlayerId}. Unknown error.", this.GetPrimaryKeyString(), unitId, unitOwner, playerId);

        return false;
    }
}