using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Abstractions;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Communicators;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Requests;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Requests.Prototypes;
using Faemiyah.BtDamageResolver.Api.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Orleans;
using StackExchange.Redis;

namespace Faemiyah.BtDamageResolver.Services;

/// <summary>
/// A Redis-based server-to-client communicator.
/// </summary>
public class ServerCommunicator : RedisServerCommunicator
{
    private readonly IGrainFactory _grainFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServerCommunicator"/> class.
    /// </summary>
    /// <param name="logger">The logging interface.</param>
    /// <param name="jsonSerializerOptions">JSON serializer options.</param>
    /// <param name="connectionMultiplexer">The shared Redis connection multiplexer.</param>
    /// <param name="dataHelper">The data compression helper.</param>
    /// <param name="grainFactory">The grain factory.</param>
    public ServerCommunicator(ILogger<ServerCommunicator> logger, IOptions<JsonSerializerOptions> jsonSerializerOptions, IConnectionMultiplexer connectionMultiplexer, DataHelper dataHelper, IGrainFactory grainFactory) : base(logger, jsonSerializerOptions, connectionMultiplexer, dataHelper)
    {
        _grainFactory = grainFactory;
    }

    /// <inheritdoc />
    public override async Task HandleConnectRequest(byte[] connectRequest, Guid correlationId)
    {
        var unpackedConnectRequest = DataHelper.Unpack<ConnectRequest>(connectRequest);
        var (connectResult, connectValidationResult) = ValidateCredentials(unpackedConnectRequest.Credentials);

        if (!connectResult)
        {
            SendErrorMessage(unpackedConnectRequest.PlayerName, $"Errors: {string.Join(", ", connectValidationResult.Where(v => v.ErrorMessage != null).Select(v => v.ErrorMessage))}");

            return;
        }

        if (unpackedConnectRequest.Credentials.AuthenticationToken.HasValue)
        {
            if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedConnectRequest.Credentials.Name).Connect(unpackedConnectRequest.Credentials.ClientId, unpackedConnectRequest.Credentials.AuthenticationToken.Value))
            {
                LogError(unpackedConnectRequest);
            }
            else
            {
                SendErrorMessage(unpackedConnectRequest.Credentials.Name, string.Empty);
            }
        }
        else
        {
            if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedConnectRequest.Credentials.Name).Connect(unpackedConnectRequest.Credentials.ClientId, unpackedConnectRequest.Credentials.Password))
            {
                LogError(unpackedConnectRequest);
            }
            else
            {
                SendErrorMessage(unpackedConnectRequest.Credentials.Name, string.Empty);
            }
        }
    }

    /// <inheritdoc />
    public override async Task HandleDisconnectRequest(byte[] disconnectRequest, Guid correlationId)
    {
        var unpackedDisconnectRequest = DataHelper.Unpack<DisconnectRequest>(disconnectRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedDisconnectRequest.PlayerName).Disconnect(unpackedDisconnectRequest.AuthenticationToken))
        {
            LogError(unpackedDisconnectRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleGetDamageReportsRequest(byte[] getDamageReportsRequest, Guid correlationId)
    {
        var unpackedGetDamageReportsRequest = DataHelper.Unpack<GetDamageReportsRequest>(getDamageReportsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedGetDamageReportsRequest.PlayerName).RequestDamageReports(unpackedGetDamageReportsRequest.AuthenticationToken))
        {
            LogError(unpackedGetDamageReportsRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleGetGameOptionsRequest(byte[] getGameOptionsRequest, Guid correlationId)
    {
        var unpackedGetGameOptionsRequest = DataHelper.Unpack<GetGameOptionsRequest>(getGameOptionsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedGetGameOptionsRequest.PlayerName).RequestGameOptions(unpackedGetGameOptionsRequest.AuthenticationToken))
        {
            LogError(unpackedGetGameOptionsRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleGetGameStateRequest(byte[] getGameStateRequest, Guid correlationId)
    {
        var unpackedGetGameStateRequest = DataHelper.Unpack<GetGameStateRequest>(getGameStateRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedGetGameStateRequest.PlayerName).RequestGameState(unpackedGetGameStateRequest.AuthenticationToken))
        {
            LogError(unpackedGetGameStateRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleGetPlayerOptionsRequest(byte[] getPlayerOptionsRequest, Guid correlationId)
    {
        var unpackedGetPlayerOptionsRequest = DataHelper.Unpack<GetPlayerOptionsRequest>(getPlayerOptionsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedGetPlayerOptionsRequest.PlayerName).RequestPlayerOptions(unpackedGetPlayerOptionsRequest.AuthenticationToken))
        {
            LogError(unpackedGetPlayerOptionsRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleForceReadyRequest(byte[] forceReadyRequest, Guid correlationId)
    {
        var unpackedForceReadyRequest = DataHelper.Unpack<ForceReadyRequest>(forceReadyRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedForceReadyRequest.PlayerName).ForceReady(unpackedForceReadyRequest.AuthenticationToken))
        {
            LogError(unpackedForceReadyRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleJoinGameRequest(byte[] joinGameRequest, Guid correlationId)
    {
        var unpackedJoinGameRequest = DataHelper.Unpack<JoinGameRequest>(joinGameRequest);
        var (joinGameRequestResult, joinGameRequestValidationResult) = ValidateCredentials(unpackedJoinGameRequest.Credentials);

        if (!joinGameRequestResult)
        {
            SendErrorMessage(unpackedJoinGameRequest.PlayerName, $"Errors: {string.Join(", ", joinGameRequestValidationResult.Where(v => v.ErrorMessage != null).Select(v => v.ErrorMessage))}");

            return;
        }

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedJoinGameRequest.PlayerName).JoinGame(unpackedJoinGameRequest.AuthenticationToken, unpackedJoinGameRequest.Credentials.Name, unpackedJoinGameRequest.Credentials.Password))
        {
            LogError(unpackedJoinGameRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleKickPlayerRequest(byte[] kickPlayerRequest, Guid correlationId)
    {
        var unpackedKickPlayerRequest = DataHelper.Unpack<KickPlayerRequest>(kickPlayerRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedKickPlayerRequest.PlayerName).KickPlayer(unpackedKickPlayerRequest.AuthenticationToken, unpackedKickPlayerRequest.PlayerToKickName))
        {
            LogError(unpackedKickPlayerRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleLeaveGameRequest(byte[] leaveGameRequest, Guid correlationId)
    {
        var unpackedLeaveGameRequest = DataHelper.Unpack<LeaveGameRequest>(leaveGameRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedLeaveGameRequest.PlayerName).LeaveGame(unpackedLeaveGameRequest.AuthenticationToken))
        {
            LogError(unpackedLeaveGameRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleMoveUnitRequest(byte[] moveUnitRequest, Guid correlationId)
    {
        var unpackedMoveUnitRequest = DataHelper.Unpack<MoveUnitRequest>(moveUnitRequest);

        var gameName = await _grainFactory.GetGrain<IPlayerActor>(unpackedMoveUnitRequest.PlayerName).GetGameId(unpackedMoveUnitRequest.AuthenticationToken);

        // Early bail if the player is not in a game or the authentication failed
        if (string.IsNullOrWhiteSpace(gameName))
        {
            LogError(unpackedMoveUnitRequest);

            return;
        }

        if (!await _grainFactory.GetGrain<IGameActor>(gameName).MoveUnit(unpackedMoveUnitRequest.PlayerName, unpackedMoveUnitRequest.UnitId, unpackedMoveUnitRequest.ReceivingPlayer))
        {
            LogError(unpackedMoveUnitRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleSendDamageRequest(byte[] sendDamageInstanceRequest, Guid correlationId)
    {
        var unpackedSendDamageInstanceRequest = DataHelper.Unpack<SendDamageInstanceRequest>(sendDamageInstanceRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedSendDamageInstanceRequest.PlayerName).SendDamageInstance(unpackedSendDamageInstanceRequest.AuthenticationToken, unpackedSendDamageInstanceRequest.DamageInstance))
        {
            LogError(unpackedSendDamageInstanceRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleSendGameOptionsRequest(byte[] sendGameOptionsRequest, Guid correlationId)
    {
        var unpackedSendGameOptionsRequest = DataHelper.Unpack<SendGameOptionsRequest>(sendGameOptionsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedSendGameOptionsRequest.PlayerName).SendGameOptions(unpackedSendGameOptionsRequest.AuthenticationToken, unpackedSendGameOptionsRequest.GameOptions))
        {
            LogError(unpackedSendGameOptionsRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleSendPlayerOptionsRequest(byte[] sendPlayerOptionsRequest, Guid correlationId)
    {
        var unpackedSendPlayerOptionsRequest = DataHelper.Unpack<SendPlayerOptionsRequest>(sendPlayerOptionsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedSendPlayerOptionsRequest.PlayerName).SendPlayerOptions(unpackedSendPlayerOptionsRequest.AuthenticationToken, unpackedSendPlayerOptionsRequest.PlayerOptions))
        {
            LogError(unpackedSendPlayerOptionsRequest);
        }
    }

    /// <inheritdoc />
    public override async Task HandleSendPlayerStateRequest(byte[] sendPlayerStateRequest, Guid correlationId)
    {
        var unpackedSendPlayerStateRequest = DataHelper.Unpack<SendPlayerStateRequest>(sendPlayerStateRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedSendPlayerStateRequest.PlayerName).SendPlayerState(unpackedSendPlayerStateRequest.AuthenticationToken, unpackedSendPlayerStateRequest.PlayerState))
        {
            // Do not use regular LogWarning here - SendPlayerState has internal error handling and sends its own sensible error messages to the player
            Logger.LogError("Failed to handle a message of type {Type} for player {PlayerId}", unpackedSendPlayerStateRequest.GetType().Name, unpackedSendPlayerStateRequest.PlayerName);
        }
        else
        {
            // In this case, clear error message on success, so that the player knows he is in spec.
            // This is the only error message the player should ever see if the game is working properly, so I won't bother to worry about this discrepancy too much.
            SendErrorMessage(unpackedSendPlayerStateRequest.PlayerName, string.Empty);
        }
    }

    private static (bool Success, List<ValidationResult> ValidationResults) ValidateCredentials(Credentials credentials)
    {
        if (credentials == null)
        {
            return (false, [new ValidationResult("Credentials missing.")]);
        }

        // Validate the credentials directly, as the validator does not recurse into nested objects
        var validationResults = new List<ValidationResult>();
        var result = Validator.TryValidateObject(credentials, new ValidationContext(credentials), validationResults, true);

        return (result, validationResults);
    }

    private void LogError(RequestBase request)
    {
        var requestType = request.GetType().Name;
        Logger.LogError("Failed to handle a message of type {Type} for player {PlayerId}", requestType, request.PlayerName);
        SendErrorMessage(request.PlayerName, $"Failed to handle a {requestType} for player {request.PlayerName}.");
    }
}