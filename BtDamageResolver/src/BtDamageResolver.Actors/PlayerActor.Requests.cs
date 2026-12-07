using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// Partial class for handling any requests from the client.
/// </summary>
public partial class PlayerActor
{
    /// <summary>
    /// Request a full list of damage reports from the game this player is in.
    /// </summary>
    /// <remarks>No outside call path so authentication is not needed.</remarks>
    private async Task RequestDamageReports()
    {
        if (IsConnectedToGame())
        {
            _logger.LogInformation("Player {PlayerId} requested damage reports from game {GameId}.", this.GetPrimaryKeyString(), _playerActorState.State.GameId);
            await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).RequestDamageReports(this.GetPrimaryKeyString());
        }
    }

    /// <summary>
    /// Request the options of the game this player is in.
    /// </summary>
    /// <remarks>No outside call path so authentication is not needed.</remarks>
    private async Task RequestGameOptions()
    {
        if (IsConnectedToGame())
        {
            _logger.LogInformation("Player {PlayerId} requested game options from game {GameId}.", this.GetPrimaryKeyString(), _playerActorState.State.GameId);
            await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).RequestGameOptions(this.GetPrimaryKeyString());
        }
        else
        {
            _logger.LogInformation("Player {PlayerId} requested game options, but is not in a game.", this.GetPrimaryKeyString());
        }
    }

    /// <summary>
    /// Request a full game state from the game this player is in, or send only this player's own state when not in a game.
    /// </summary>
    /// <remarks>No outside call path so authentication is not needed.</remarks>
    private async Task RequestGameState()
    {
        if (IsConnectedToGame())
        {
            _logger.LogInformation("Player {PlayerId} requested game state from game {GameId}.", this.GetPrimaryKeyString(), _playerActorState.State.GameId);
            await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).RequestGameState(this.GetPrimaryKeyString());
        }
        else
        {
            _logger.LogInformation("Player {PlayerId} requested game state, but is not in a game. Sending only player own state.", this.GetPrimaryKeyString());
            SendOnlyThisPlayerGameStateToClient();
        }
    }

    /// <summary>
    /// Request target numbers for the units this player controls.
    /// </summary>
    /// <remarks>No outside call path so authentication is not needed.</remarks>
    private async Task RequestTargetNumbers()
    {
        if (IsConnectedToGame())
        {
            _logger.LogInformation("Player {PlayerId} requesting target numbers from game {GameId}.", this.GetPrimaryKeyString(), _playerActorState.State.GameId);
            await GrainFactory.GetGrain<IGameActor>(_playerActorState.State.GameId).RequestTargetNumbers(this.GetPrimaryKeyString());
        }
        else
        {
            _logger.LogInformation("Player {PlayerId} requested target numbers but is not in a game.", this.GetPrimaryKeyString());
        }
    }
}