using System;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Faemiyah.BtDamageResolver.Actors.Constants;
using Faemiyah.BtDamageResolver.Actors.Cryptography;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Actors.States;
using Faemiyah.BtDamageResolver.Services.Abstractions;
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
    private readonly ICommunicationServiceClient _communicationServiceClient;
    private readonly IHasher _hasher;
    private readonly ILogicUnitFactory _logicUnitFactory;
    private readonly IPersistentState<PlayerActorState> _playerActorState;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerActor"/> class.
    /// </summary>
    /// <param name="playerActorState">The state object for this actor.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="communicationServiceClient">The communication service client.</param>
    /// <param name="hasher">The password hasher.</param>
    /// <param name="logicUnitFactory">The logic unit factory, used for unit validation.</param>
    public PlayerActor(
        [PersistentState(nameof(PlayerActorState), Settings.ActorStateStoreName)] IPersistentState<PlayerActorState> playerActorState,
        ILogger<PlayerActor> logger,
        ICommunicationServiceClient communicationServiceClient,
        IHasher hasher,
        ILogicUnitFactory logicUnitFactory)
    {
        _playerActorState = playerActorState;
        _logger = logger;
        _communicationServiceClient = communicationServiceClient;
        _hasher = hasher;
        _logicUnitFactory = logicUnitFactory;
    }

    /// <inheritdoc />
    public async Task<string> GetGameId(Guid authenticationToken)
    {
        if (!await CheckAuthentication(authenticationToken))
        {
            return null;
        }

        return _playerActorState.State.GameId;
    }
}