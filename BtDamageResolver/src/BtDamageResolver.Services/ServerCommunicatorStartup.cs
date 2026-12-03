using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orleans;
using Orleans.Runtime;

namespace Faemiyah.BtDamageResolver.Services;

/// <summary>
/// Instantiates the <see cref="ServerCommunicator"/> once the silo is active, so that it starts listening for client requests.
/// </summary>
/// <remarks>
/// The communicator subscribes to the server channel in its constructor. Grains only resolve it on activation, and no grain
/// activates before a client request arrives, so something has to resolve it at startup.
/// </remarks>
public class ServerCommunicatorStartup : ILifecycleParticipant<ISiloLifecycle>
{
    private readonly ILogger<ServerCommunicatorStartup> _logger;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServerCommunicatorStartup"/> class.
    /// </summary>
    /// <param name="logger">The logging interface.</param>
    /// <param name="serviceProvider">The service provider.</param>
    public ServerCommunicatorStartup(ILogger<ServerCommunicatorStartup> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc />
    public void Participate(ISiloLifecycle lifecycle)
    {
        lifecycle.Subscribe(nameof(ServerCommunicatorStartup), ServiceLifecycleStage.Active, Start);
    }

    private Task Start(CancellationToken cancellationToken)
    {
        _serviceProvider.GetRequiredService<ServerCommunicator>();
        _logger.LogInformation("{Communicator} is listening for client requests.", nameof(ServerCommunicator));

        return Task.CompletedTask;
    }
}
