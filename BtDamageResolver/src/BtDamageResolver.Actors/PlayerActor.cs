using System;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Faemiyah.BtDamageResolver.Actors.Constants;
using Faemiyah.BtDamageResolver.Actors.Cryptography;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Actors.States;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Communicators;
using Microsoft.Extensions.Logging;
using Orleans;
using Orleans.Runtime;

namespace Faemiyah.BtDamageResolver.Actors;

/// <summary>
/// Partial class for player actor containing the base implementation.
/// </summary>
public partial class PlayerActor : Grain, IPlayerActor
{
    private readonly ILogger<PlayerActor> _logger;
    private readonly IServerCommunicator _serverCommunicator;
    private readonly IHasher _hasher;
    private readonly ILogicUnitFactory _logicUnitFactory;
    private readonly IPersistentState<PlayerActorState> _playerActorState;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerActor"/> class.
    /// </summary>
    /// <param name="playerActorState">The state object for this actor.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="serverCommunicator">The server-to-client communicator.</param>
    /// <param name="hasher">The password hasher.</param>
    /// <param name="logicUnitFactory">The logic unit factory, used for unit validation.</param>
    public PlayerActor(
        [PersistentState(nameof(PlayerActorState), Settings.ActorStateStoreName)] IPersistentState<PlayerActorState> playerActorState,
        ILogger<PlayerActor> logger,
        IServerCommunicator serverCommunicator,
        IHasher hasher,
        ILogicUnitFactory logicUnitFactory)
    {
        _playerActorState = playerActorState;
        _logger = logger;
        _serverCommunicator = serverCommunicator;
        _hasher = hasher;
        _logicUnitFactory = logicUnitFactory;
    }

    /// <inheritdoc />
    public Task<string> GetGameId(Guid authenticationToken)
    {
        if (!CheckAuthentication(authenticationToken))
        {
            return Task.FromResult<string>(null);
        }

        return Task.FromResult(_playerActorState.State.GameId);
    }
}