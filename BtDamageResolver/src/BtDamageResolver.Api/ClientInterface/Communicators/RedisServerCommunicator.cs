using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Requests.Prototypes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Faemiyah.BtDamageResolver.Api.ClientInterface.Communicators;

/// <summary>
/// Redis implementation of BtDamageResolver server-to-client communicator.
/// </summary>
public abstract class RedisServerCommunicator : RedisCommunicator, IServerCommunicator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RedisServerCommunicator"/> class.
    /// </summary>
    /// <param name="logger">The logging interface.</param>
    /// <param name="jsonSerializerOptions">JSON serializer options.</param>
    /// <param name="connectionMultiplexer">The shared Redis connection multiplexer.</param>
    /// <param name="dataHelper">The data compression helper.</param>
    protected RedisServerCommunicator(ILogger logger, IOptions<JsonSerializerOptions> jsonSerializerOptions, IConnectionMultiplexer connectionMultiplexer, DataHelper dataHelper) : base(logger, jsonSerializerOptions, connectionMultiplexer, dataHelper, ServerStreamAddress)
    {
    }

    /// <inheritdoc />
    public void Send<TType>(string clientName, string envelopeType, TType data)
        where TType : class
    {
        var envelope = new Envelope(envelopeType, DataHelper.Pack(data));

        SendSingle(GetPlayerStreamAddress(clientName), envelope);
    }

    /// <inheritdoc />
    public void SendToAll<TType>(string envelopeType, TType data)
        where TType : class
    {
        SendEnvelope(ClientStreamAddress, new Envelope(envelopeType, DataHelper.Pack(data)));
    }

    /// <inheritdoc />
    public void SendToMany<TType>(List<string> clientNames, string envelopeType, TType data)
        where TType : class
    {
        var envelope = new Envelope(envelopeType, DataHelper.Pack(data));
        SendEnvelopeToMany(clientNames.Select(GetPlayerStreamAddress), envelope);
    }

    /// <inheritdoc />
    public abstract Task<bool> HandleConnectRequest(byte[] connectRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleDisconnectRequest(byte[] disconnectRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleGetDamageReportsRequest(byte[] getDamageReportsRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleGetGameOptionsRequest(byte[] getGameOptionsRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleGetGameStateRequest(byte[] getGameStateRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleGetPlayerOptionsRequest(byte[] getPlayerOptionsRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleForceReadyRequest(byte[] forceReadyRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleJoinGameRequest(byte[] joinGameRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleKickPlayerRequest(byte[] kickPlayerRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleLeaveGameRequest(byte[] leaveGameRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleMoveUnitRequest(byte[] moveUnitRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleSendDamageRequest(byte[] sendDamageInstanceRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleSendGameOptionsRequest(byte[] sendGameOptionsRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleSendPlayerOptionsRequest(byte[] sendPlayerOptionsRequest, Guid correlationId);

    /// <inheritdoc />
    public abstract Task<bool> HandleSendPlayerStateRequest(byte[] sendPlayerStateRequest, Guid correlationId);

    /// <inheritdoc />
    /// <remarks>
    /// Requests are not awaited, so that a long-running request (e.g. a fire event) does not block requests from other
    /// players and games. Grains still process their calls one at a time, and order-sensitive updates are guarded by timestamps.
    /// </remarks>
    protected override Task RunProcessorMethod(Envelope envelope)
    {
        _ = DispatchRequestAndLog(envelope);

        return Task.CompletedTask;
    }

    private async Task DispatchRequestAndLog(Envelope envelope)
    {
        try
        {
            await DispatchRequest(envelope).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Unhandled exception while processing request of type {RequestType}.", envelope.Type);
        }
    }

    private async Task DispatchRequest(Envelope envelope)
    {
        switch (envelope.Type)
        {
            case RequestNames.Connect:
                await HandleConnectRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.Disconnect:
                await HandleDisconnectRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.GetDamageReports:
                await HandleGetDamageReportsRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.GetGameOptions:
                await HandleGetGameOptionsRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.GetGameState:
                await HandleGetGameStateRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.GetPlayerOptions:
                await HandleGetPlayerOptionsRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.ForceReady:
                await HandleForceReadyRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.JoinGame:
                await HandleJoinGameRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.KickPlayer:
                await HandleKickPlayerRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.LeaveGame:
                await HandleLeaveGameRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.MoveUnit:
                await HandleMoveUnitRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.SendDamageInstanceRequest:
                await HandleSendDamageRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.SendGameOptions:
                await HandleSendGameOptionsRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.SendPlayerOptions:
                await HandleSendPlayerOptionsRequest(envelope.Data, envelope.CorrelationId);
                break;
            case RequestNames.SendPlayerState:
                await HandleSendPlayerStateRequest(envelope.Data, envelope.CorrelationId);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(envelope), $"No handler defined for request type {envelope.Type}");
        }
    }
}