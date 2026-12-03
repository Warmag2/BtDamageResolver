using System;
using System.Text.Json;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Communicators;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;
using Faemiyah.BtDamageResolver.Api.Constants;
using Faemiyah.BtDamageResolver.Api.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Faemiyah.BtDamageResolver.Client.BlazorServer.Communication;

/// <summary>
/// A Redis implementation of client-to-server communicator.
/// </summary>
public class ClientCommunicator : RedisClientCommunicator
{
    private readonly Guid _clientId;
    private readonly ClientMessageDispatcher _dispatcher;

    /// <summary>
    /// Initializes a new instance of the <see cref="ClientCommunicator"/> class.
    /// </summary>
    /// <param name="logger">The logging interface.</param>
    /// <param name="jsonSerializerOptions">The JSON serializer settings.</param>
    /// <param name="connectionMultiplexer">The shared Redis connection multiplexer.</param>
    /// <param name="dataHelper">The data compression helper.</param>
    /// <param name="dispatcher">The in-process dispatcher delivering events to the circuit.</param>
    /// <param name="playerId">The player ID.</param>
    /// <param name="clientId">The id of this browser session.</param>
    public ClientCommunicator(ILogger logger, IOptions<JsonSerializerOptions> jsonSerializerOptions, IConnectionMultiplexer connectionMultiplexer, DataHelper dataHelper, ClientMessageDispatcher dispatcher, string playerId, Guid clientId) : base(logger, jsonSerializerOptions, connectionMultiplexer, dataHelper, playerId)
    {
        _clientId = clientId;
        _dispatcher = dispatcher;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleConnectionResponse(byte[] connectionResponse, Guid correlationId)
    {
        // All browser sessions of a player share the player channel, so drop responses addressed to other sessions
        var clientId = DataHelper.Unpack<ConnectionResponse>(connectionResponse).ClientId;

        if (clientId.HasValue && clientId.Value != _clientId)
        {
            return true;
        }

        await _dispatcher.DispatchAsync(EventNames.ConnectionResponse, connectionResponse);

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleDamageReports(byte[] damageReports, Guid correlationId)
    {
        await _dispatcher.DispatchAsync(EventNames.DamageReports, damageReports);

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleErrorMessage(byte[] errorMessage, Guid correlationId)
    {
        await _dispatcher.DispatchAsync(EventNames.ErrorMessage, errorMessage);

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleGameEntries(byte[] gameEntries, Guid correlationId)
    {
        await _dispatcher.DispatchAsync(EventNames.GameEntries, gameEntries);

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleGameOptions(byte[] gameOptions, Guid correlationId)
    {
        await _dispatcher.DispatchAsync(EventNames.GameOptions, gameOptions);

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleGameState(byte[] gameState, Guid correlationId)
    {
        await _dispatcher.DispatchAsync(EventNames.GameState, gameState);

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandlePlayerOptions(byte[] playerOptions, Guid correlationId)
    {
        await _dispatcher.DispatchAsync(EventNames.PlayerOptions, playerOptions);

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleTargetNumberUpdates(byte[] targetNumbers, Guid correlationId)
    {
        await _dispatcher.DispatchAsync(EventNames.TargetNumbers, targetNumbers);

        return true;
    }
}