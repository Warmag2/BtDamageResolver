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
    private readonly ILogger<ServerCommunicator> _logger;
    private readonly DataHelper _dataHelper;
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
        _logger = logger;
        _dataHelper = dataHelper;
        _grainFactory = grainFactory;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleConnectRequest(byte[] connectRequest, Guid correlationId)
    {
        var unpackedConnectRequest = _dataHelper.Unpack<ConnectRequest>(connectRequest);
        var (connectResult, connectValidationResult) = ValidateCredentials(unpackedConnectRequest.Credentials);

        if (!connectResult)
        {
            SendErrorMessage(unpackedConnectRequest.PlayerName, $"Errors: {string.Join(", ", connectValidationResult.Where(v => v.ErrorMessage != null).Select(v => v.ErrorMessage))}");

            return false;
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

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleDisconnectRequest(byte[] disconnectRequest, Guid correlationId)
    {
        var unpackedDisconnectRequest = _dataHelper.Unpack<DisconnectRequest>(disconnectRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedDisconnectRequest.PlayerName).Disconnect(unpackedDisconnectRequest.AuthenticationToken))
        {
            LogError(unpackedDisconnectRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleGetDamageReportsRequest(byte[] getDamageReportsRequest, Guid correlationId)
    {
        var unpackedGetDamageReportsRequest = _dataHelper.Unpack<GetDamageReportsRequest>(getDamageReportsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedGetDamageReportsRequest.PlayerName).RequestDamageReports(unpackedGetDamageReportsRequest.AuthenticationToken))
        {
            LogError(unpackedGetDamageReportsRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleGetGameOptionsRequest(byte[] getGameOptionsRequest, Guid correlationId)
    {
        var unpackedGetGameOptionsRequest = _dataHelper.Unpack<GetGameOptionsRequest>(getGameOptionsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedGetGameOptionsRequest.PlayerName).RequestGameOptions(unpackedGetGameOptionsRequest.AuthenticationToken))
        {
            LogError(unpackedGetGameOptionsRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleGetGameStateRequest(byte[] getGameStateRequest, Guid correlationId)
    {
        var unpackedGetGameStateRequest = _dataHelper.Unpack<GetGameStateRequest>(getGameStateRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedGetGameStateRequest.PlayerName).RequestGameState(unpackedGetGameStateRequest.AuthenticationToken))
        {
            LogError(unpackedGetGameStateRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleGetPlayerOptionsRequest(byte[] getPlayerOptionsRequest, Guid correlationId)
    {
        var unpackedGetPlayerOptionsRequest = _dataHelper.Unpack<GetPlayerOptionsRequest>(getPlayerOptionsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedGetPlayerOptionsRequest.PlayerName).RequestPlayerOptions(unpackedGetPlayerOptionsRequest.AuthenticationToken))
        {
            LogError(unpackedGetPlayerOptionsRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleForceReadyRequest(byte[] forceReadyRequest, Guid correlationId)
    {
        var unpackedForceReadyRequest = _dataHelper.Unpack<ForceReadyRequest>(forceReadyRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedForceReadyRequest.PlayerName).ForceReady(unpackedForceReadyRequest.AuthenticationToken))
        {
            LogError(unpackedForceReadyRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleJoinGameRequest(byte[] joinGameRequest, Guid correlationId)
    {
        var unpackedJoinGameRequest = _dataHelper.Unpack<JoinGameRequest>(joinGameRequest);
        var (joinGameRequestResult, joinGameRequestValidationResult) = ValidateCredentials(unpackedJoinGameRequest.Credentials);

        if (!joinGameRequestResult)
        {
            SendErrorMessage(unpackedJoinGameRequest.PlayerName, $"Errors: {string.Join(", ", joinGameRequestValidationResult.Where(v => v.ErrorMessage != null).Select(v => v.ErrorMessage))}");

            return false;
        }

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedJoinGameRequest.PlayerName).JoinGame(unpackedJoinGameRequest.AuthenticationToken, unpackedJoinGameRequest.Credentials.Name, unpackedJoinGameRequest.Credentials.Password))
        {
            LogError(unpackedJoinGameRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleKickPlayerRequest(byte[] kickPlayerRequest, Guid correlationId)
    {
        var unpackedKickPlayerRequest = _dataHelper.Unpack<KickPlayerRequest>(kickPlayerRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedKickPlayerRequest.PlayerName).KickPlayer(unpackedKickPlayerRequest.AuthenticationToken, unpackedKickPlayerRequest.PlayerToKickName))
        {
            LogError(unpackedKickPlayerRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleLeaveGameRequest(byte[] leaveGameRequest, Guid correlationId)
    {
        var unpackedLeaveGameRequest = _dataHelper.Unpack<LeaveGameRequest>(leaveGameRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedLeaveGameRequest.PlayerName).LeaveGame(unpackedLeaveGameRequest.AuthenticationToken))
        {
            LogError(unpackedLeaveGameRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleMoveUnitRequest(byte[] moveUnitRequest, Guid correlationId)
    {
        var unpackedMoveUnitRequest = _dataHelper.Unpack<MoveUnitRequest>(moveUnitRequest);

        var gameName = await _grainFactory.GetGrain<IPlayerActor>(unpackedMoveUnitRequest.PlayerName).GetGameId(unpackedMoveUnitRequest.AuthenticationToken);

        // Early bail if the player is not in a game or the authentication failed
        if (string.IsNullOrWhiteSpace(gameName))
        {
            return false;
        }

        if (!await _grainFactory.GetGrain<IGameActor>(gameName).MoveUnit(unpackedMoveUnitRequest.PlayerName, unpackedMoveUnitRequest.UnitId, unpackedMoveUnitRequest.ReceivingPlayer))
        {
            LogError(unpackedMoveUnitRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleSendDamageRequest(byte[] sendDamageInstanceRequest, Guid correlationId)
    {
        var unpackedSendDamageInstanceRequest = _dataHelper.Unpack<SendDamageInstanceRequest>(sendDamageInstanceRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedSendDamageInstanceRequest.PlayerName).SendDamageInstance(unpackedSendDamageInstanceRequest.AuthenticationToken, unpackedSendDamageInstanceRequest.DamageInstance))
        {
            LogError(unpackedSendDamageInstanceRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleSendGameOptionsRequest(byte[] sendGameOptionsRequest, Guid correlationId)
    {
        var unpackedSendGameOptionsRequest = _dataHelper.Unpack<SendGameOptionsRequest>(sendGameOptionsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedSendGameOptionsRequest.PlayerName).SendGameOptions(unpackedSendGameOptionsRequest.AuthenticationToken, unpackedSendGameOptionsRequest.GameOptions))
        {
            LogError(unpackedSendGameOptionsRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleSendPlayerOptionsRequest(byte[] sendPlayerOptionsRequest, Guid correlationId)
    {
        var unpackedSendPlayerOptionsRequest = _dataHelper.Unpack<SendPlayerOptionsRequest>(sendPlayerOptionsRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedSendPlayerOptionsRequest.PlayerName).SendPlayerOptions(unpackedSendPlayerOptionsRequest.AuthenticationToken, unpackedSendPlayerOptionsRequest.PlayerOptions))
        {
            LogError(unpackedSendPlayerOptionsRequest);
        }

        return true;
    }

    /// <inheritdoc />
    public override async Task<bool> HandleSendPlayerStateRequest(byte[] sendPlayerStateRequest, Guid correlationId)
    {
        var unpackedSendPlayerStateRequest = _dataHelper.Unpack<SendPlayerStateRequest>(sendPlayerStateRequest);

        if (!await _grainFactory.GetGrain<IPlayerActor>(unpackedSendPlayerStateRequest.PlayerName).SendPlayerState(unpackedSendPlayerStateRequest.AuthenticationToken, unpackedSendPlayerStateRequest.PlayerState))
        {
            // Do not use regular LogWarning here - SendPlayerState has internal error handling and sends its own sensible error messages to the player
            _logger.LogError("Failed to handle a message of type {Type} for player {PlayerId}", unpackedSendPlayerStateRequest.GetType(), unpackedSendPlayerStateRequest.PlayerName);
        }
        else
        {
            // In this case, clear error message on success, so that the player knows he is in spec.
            // This is the only error message the player should ever see if the game is working properly, so I won't bother to worry about this discrepancy too much.
            SendErrorMessage(unpackedSendPlayerStateRequest.PlayerName, string.Empty);
        }

        return true;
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
        _logger.LogError("Failed to handle a message of type {Type} for player {PlayerId}", request.GetType(), request.PlayerName);
        SendErrorMessage(request.PlayerName, $"Failed to handle a {request.GetType()} for player {request.PlayerName}.");
    }
}