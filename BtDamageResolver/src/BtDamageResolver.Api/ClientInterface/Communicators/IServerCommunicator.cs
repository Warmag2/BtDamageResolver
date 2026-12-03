using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Requests;

namespace Faemiyah.BtDamageResolver.Api.ClientInterface.Communicators;

/// <summary>
/// Interface for server-to-client communication.
/// </summary>
public interface IServerCommunicator
{
    /// <summary>
    /// Sends data to the selected client.
    /// </summary>
    /// <param name="clientName">The target client where to send data.</param>
    /// <param name="envelopeType">The envelope type.</param>
    /// <param name="data">The data to send.</param>
    /// <typeparam name="TType">The type of the data to send.</typeparam>
    /// <remarks>
    /// Envelope type is a processing hint for the recipient.
    /// </remarks>
    void Send<TType>(string clientName, string envelopeType, TType data)
        where TType : class;

    /// <summary>
    /// Sends data to all clients.
    /// </summary>
    /// <param name="envelopeType">The envelope type.</param>
    /// <param name="data">The data to send.</param>
    /// <typeparam name="TType">The type of the data to send.</typeparam>
    /// <remarks>
    /// Envelope type is a processing hint for the recipient.
    /// </remarks>
    void SendToAll<TType>(string envelopeType, TType data)
        where TType : class;

    /// <summary>
    /// Sends data to many clients.
    /// </summary>
    /// <param name="clientNames">The target clients where to send data.</param>
    /// <param name="envelopeType">The envelope type.</param>
    /// <param name="data">The data to send.</param>
    /// <typeparam name="TType">The type of the data to send.</typeparam>
    /// <remarks>
    /// Envelope type is a processing hint for the recipient.
    /// </remarks>
    void SendToMany<TType>(List<string> clientNames, string envelopeType, TType data)
        where TType : class;

    /// <summary>
    /// Handle an incoming <see cref="ConnectRequest"/>.
    /// </summary>
    /// <param name="connectRequest">The connect request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleConnectRequest(byte[] connectRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="DisconnectRequest"/>.
    /// </summary>
    /// <param name="disconnectRequest">The connect request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleDisconnectRequest(byte[] disconnectRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="GetDamageReportsRequest"/>.
    /// </summary>
    /// <param name="getDamageReportsRequest">The get damage reports request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleGetDamageReportsRequest(byte[] getDamageReportsRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="GetGameOptionsRequest"/>.
    /// </summary>
    /// <param name="getGameOptionsRequest">The get game options request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleGetGameOptionsRequest(byte[] getGameOptionsRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="GetGameStateRequest"/>.
    /// </summary>
    /// <param name="getGameStateRequest">The get game state request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleGetGameStateRequest(byte[] getGameStateRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="GetPlayerOptionsRequest"/>.
    /// </summary>
    /// <param name="getPlayerOptionsRequest">The get player options request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleGetPlayerOptionsRequest(byte[] getPlayerOptionsRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="ForceReadyRequest"/>.
    /// </summary>
    /// <param name="forceReadyRequest">The force ready request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleForceReadyRequest(byte[] forceReadyRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="JoinGameRequest"/>.
    /// </summary>
    /// <param name="joinGameRequest">The join game request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleJoinGameRequest(byte[] joinGameRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="KickPlayerRequest"/>.
    /// </summary>
    /// <param name="kickPlayerRequest">The kick player request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleKickPlayerRequest(byte[] kickPlayerRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="LeaveGameRequest"/>.
    /// </summary>
    /// <param name="leaveGameRequest">The leave game request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleLeaveGameRequest(byte[] leaveGameRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="MoveUnitRequest"/>.
    /// </summary>
    /// <param name="moveUnitRequest">The move unit request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleMoveUnitRequest(byte[] moveUnitRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="SendDamageInstanceRequest"/>.
    /// </summary>
    /// <param name="sendDamageInstanceRequest">The send damage request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleSendDamageRequest(byte[] sendDamageInstanceRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="SendGameOptionsRequest"/>.
    /// </summary>
    /// <param name="sendGameOptionsRequest">The send game options request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleSendGameOptionsRequest(byte[] sendGameOptionsRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="SendPlayerOptionsRequest"/>.
    /// </summary>
    /// <param name="sendPlayerOptionsRequest">The send player options request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleSendPlayerOptionsRequest(byte[] sendPlayerOptionsRequest, Guid correlationId);

    /// <summary>
    /// Handle an incoming <see cref="SendPlayerStateRequest"/>.
    /// </summary>
    /// <param name="sendPlayerStateRequest">The send player state request.</param>
    /// <param name="correlationId">The correlation ID.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task HandleSendPlayerStateRequest(byte[] sendPlayerStateRequest, Guid correlationId);
}