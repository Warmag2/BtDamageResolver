using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// Any data requests for this game actor are processed here.
/// </summary>
public partial class GameActor
{
    /// <inheritdoc />
    public Task RequestDamageReports(string askingPlayerId)
    {
        _logger.LogInformation("Game {GameId} is delivering a list of all damage reports to player actor {PlayerId}", this.GetPrimaryKeyString(), askingPlayerId);

        DistributeAllDamageReportsToPlayer(askingPlayerId);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RequestGameOptions(string askingPlayerId)
    {
        DistributeGameOptionsToPlayer(askingPlayerId);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RequestGameState(string askingPlayerId)
    {
        _logger.LogInformation("Game {GameId} is delivering the game state to player {PlayerId}", this.GetPrimaryKeyString(), askingPlayerId);

        DistributeGameStateToPlayer(askingPlayerId);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RequestTargetNumbers(string askingPlayerId)
    {
        // If player state does not yet exist on the server, do not send anything
        if (_gameActorState.State.PlayerStates.TryGetValue(askingPlayerId, out var state))
        {
            var playerUnits = state.UnitEntries.Select(u => u.Id).ToList();

            var targetNumbersForPlayer = ProcessTargetNumberUpdatesForUnits(playerUnits);

            DistributeTargetNumberUpdatesToPlayer(askingPlayerId, targetNumbersForPlayer);
        }
        else
        {
            _logger.LogWarning("Game {GameId} refusing to deliver target numbers to player {PlayerId} - player state is empty.", this.GetPrimaryKeyString(), askingPlayerId);
        }

        return Task.CompletedTask;
    }
}