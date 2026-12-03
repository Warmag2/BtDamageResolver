using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Api.Options;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// Game actor methods for options handling.
/// </summary>
public partial class GameActor
{
    /// <inheritdoc />
    public async Task<bool> SendGameOptions(string askingPlayerId, GameOptions gameOptions)
    {
        if (askingPlayerId != _gameActorState.State.AdminId)
        {
            _logger.LogWarning("Game {GameId} options not set. Player {PlayerId} does not have authority.", this.GetPrimaryKeyString(), askingPlayerId);

            return false;
        }

        if (gameOptions.TimeStamp <= _gameActorState.State.Options.TimeStamp)
        {
            _logger.LogInformation(
                "Discarding game options for Game {GameId}. Timestamp {StampEvent} is not newer than existing timestamp {StampState}.",
                this.GetPrimaryKeyString(),
                gameOptions.TimeStamp,
                _gameActorState.State.Options.TimeStamp);

            return true;
        }

        _gameActorState.State.Options = gameOptions;
        await _gameActorState.WriteStateAsync();
        _logger.LogInformation("Game {GameId} options successfully set by player {PlayerId}", this.GetPrimaryKeyString(), _gameActorState.State.AdminId);

        await DistributeGameOptionsToPlayers();

        // Penalties affect target numbers, so recalculate them for all units
        await DistributeTargetNumberUpdatesToPlayers(ProcessTargetNumberUpdatesForUnits());

        return true;
    }
}