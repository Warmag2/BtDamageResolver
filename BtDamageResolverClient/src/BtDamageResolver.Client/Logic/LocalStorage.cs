using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Api.Entities;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Faemiyah.BtDamageResolver.Client.Logic;

/// <summary>
/// Local storage controller.
/// </summary>
/// <remarks>
/// Browser storage is best-effort: it may be blocked by the browser, or the circuit may be disconnected.
/// Failures are logged and treated as nothing being stored, so they never take down the circuit.
/// </remarks>
public class LocalStorage
{
    private const string LocalStorageStoreName = "BtDamageResolverClient";
    private const string LocalStorageVariableUserCredentials = "BtDamageResolverUserCredentials";
    private const string LocalStorageVariableClientId = "BtDamageResolverClientId";
    private readonly ILogger<LocalStorage> _logger;
    private readonly ProtectedLocalStorage _protectedLocalStorage;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalStorage"/> class.
    /// </summary>
    /// <param name="logger">The logging interface.</param>
    /// <param name="protectedLocalStorage">Protected local storage service.</param>
    public LocalStorage(ILogger<LocalStorage> logger, ProtectedLocalStorage protectedLocalStorage)
    {
        _logger = logger;
        _protectedLocalStorage = protectedLocalStorage;
    }

    /// <summary>
    /// Gets user credentials from local storage.
    /// </summary>
    /// <returns>The stored credentials, or <c>null</c> if none are stored or they cannot be read.</returns>
    public async Task<Credentials> GetUserCredentials()
    {
        var credentialsResult = await TryStorageOperation(() => _protectedLocalStorage.GetAsync<Credentials>(LocalStorageStoreName, LocalStorageVariableUserCredentials));

        if (credentialsResult == null)
        {
            // The stored value may be unreadable, e.g. protected with a data protection key that is no longer available.
            // Discard it so it does not fail again on every page load.
            await RemoveUserCredentials();

            return null;
        }

        if (credentialsResult.Value.Success && !string.IsNullOrWhiteSpace(credentialsResult.Value.Value.Name))
        {
            return credentialsResult.Value.Value;
        }

        return null;
    }

    /// <summary>
    /// Sets user credentials.
    /// </summary>
    /// <remarks>
    /// Only the user name and the authentication token are persisted. The password is never stored,
    /// so a compromised browser store cannot leak it. Reconnecting relies on the authentication token.
    /// </remarks>
    /// <param name="credentials">The credentials to set to.</param>
    /// <returns>A task which finishes when the credentials are set.</returns>
    public async Task SetUserCredentials(Credentials credentials)
    {
        var persistedCredentials = new Credentials
        {
            Name = credentials.Name,
            AuthenticationToken = credentials.AuthenticationToken
        };

        await TryStorageOperation(() => _protectedLocalStorage.SetAsync(LocalStorageStoreName, LocalStorageVariableUserCredentials, persistedCredentials));
    }

    /// <summary>
    /// Removes user credentials.
    /// </summary>
    /// <returns>A task which finishes when the credentials are removed.</returns>
    public async Task RemoveUserCredentials()
    {
        await TryStorageOperation(() => _protectedLocalStorage.DeleteAsync(LocalStorageVariableUserCredentials));
    }

    /// <summary>
    /// Gets the persistent client id for this browser, generating and storing one if it does not yet exist.
    /// </summary>
    /// <remarks>
    /// The client id identifies this browser to the server so that each browser can hold its own session.
    /// It is deliberately kept separate from the user credentials so that it survives logging out.
    /// If the storage cannot be used, the generated id lasts only for this session.
    /// </remarks>
    /// <returns>The persistent client id for this browser.</returns>
    public async Task<Guid> GetClientId()
    {
        var clientIdResult = await TryStorageOperation(() => _protectedLocalStorage.GetAsync<Guid>(LocalStorageStoreName, LocalStorageVariableClientId));

        if (clientIdResult is { Success: true } && clientIdResult.Value.Value != Guid.Empty)
        {
            return clientIdResult.Value.Value;
        }

        var clientId = Guid.NewGuid();
        await TryStorageOperation(() => _protectedLocalStorage.SetAsync(LocalStorageStoreName, LocalStorageVariableClientId, clientId));

        return clientId;
    }

    private async Task<T?> TryStorageOperation<T>(Func<ValueTask<T>> operation)
        where T : struct
    {
        try
        {
            return await operation();
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            _logger.LogWarning(ex, "Browser storage operation failed.");

            return null;
        }
    }

    private async Task TryStorageOperation(Func<ValueTask> operation)
    {
        try
        {
            await operation();
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            _logger.LogWarning(ex, "Browser storage operation failed.");
        }
    }

    // CryptographicException: the value was protected with a data protection key that is no longer available.
    // JSException: the browser blocks storage. JSDisconnectedException: the circuit is disconnected.
    // OperationCanceledException: the JS call timed out.
    private static bool IsStorageFailure(Exception ex) =>
        ex is CryptographicException or JSException or JSDisconnectedException or OperationCanceledException;
}