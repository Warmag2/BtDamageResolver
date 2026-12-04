using System;
using System.Threading;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Actors.Cryptography;
using Faemiyah.BtDamageResolver.Actors.Logic;
using Faemiyah.BtDamageResolver.Actors.Logic.ExpressionSolver;
using Faemiyah.BtDamageResolver.Actors.Logic.Interfaces;
using Faemiyah.BtDamageResolver.Api;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Communicators;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories.Providers;
using Faemiyah.BtDamageResolver.Api.Constants;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Extensions;
using Faemiyah.BtDamageResolver.Server.Database;
using Faemiyah.BtDamageResolver.Services;
using Faemiyah.Common;
using Faemiyah.Common.Hosting;
using Faemiyah.Common.Hosting.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orleans;
using Orleans.Configuration;
using Orleans.Hosting;
using Orleans.Runtime;
using Orleans.Serialization;

namespace Faemiyah.BtDamageResolver.Server;

/// <summary>
/// Main program class.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Main entry point.
    /// </summary>
    /// <returns>A task which finishes when the program finishes.</returns>
    public static async Task Main()
    {
        using var siloHost = CreateSilo();

        await InitializeDatabase(siloHost);

        // Ctrl+C and SIGTERM both stop the host gracefully through the default console lifetime.
        await siloHost.RunAsync();
    }

    private static async Task InitializeDatabase(IHost siloHost)
    {
        var configuration = siloHost.Services.GetRequiredService<IConfiguration>();
        var logger = siloHost.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));
        var postgresConnectionString = configuration.GetConnectionString(Settings.PostgresConnectionStringName);
        if (string.IsNullOrEmpty(postgresConnectionString))
        {
            throw new InvalidOperationException($"No '{Settings.PostgresConnectionStringName}' connection string configured.");
        }

        await DatabaseInitializer.EnsureInitializedAsync(postgresConnectionString, logger, CancellationToken.None);
    }

    private static IHost CreateSilo()
    {
        var siloHostBuilder = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging => logging
                .AddFaemiyahLogging()
                .AddFilter("DeploymentLoadPublisher", LogLevel.Warning))
            .UseOrleans((context, siloBuilder) =>
            {
                var configuration = context.Configuration;
                var postgresConnectionString = configuration.GetConnectionString(Settings.PostgresConnectionStringName);
                if (string.IsNullOrEmpty(postgresConnectionString))
                {
                    throw new InvalidOperationException($"No '{Settings.PostgresConnectionStringName}' connection string configured.");
                }

                siloBuilder
                    .Services.AddSerializer(serializerBuilder => serializerBuilder.AddJsonSerializer(
                        isSupported: type => type.Namespace != null && type.Namespace.StartsWith("Faemiyah.BtDamageResolver"),
                        jsonSerializerOptions: JsonConfiguration.CreateJsonSerializerOptions()));

                // Use System.Text.Json for grain storage instead of the default Newtonsoft-based serializer.
                siloBuilder.UseSystemTextJsonGrainStorageSerializer();
                siloBuilder.Services.Configure<SystemTextJsonGrainStorageSerializerOptions>(options =>
                    JsonConfiguration.ApplyDefaultJsonSerializerOptions(options.JsonSerializerOptions));
                siloBuilder
                    .Configure<ClusterOptions>(options =>
                    {
                        options.ClusterId = "faemiyah";
                        options.ServiceId = "Resolver";
                    })
                    .Configure<GrainCollectionOptions>(options => options.CollectionAge = TimeSpan.FromDays(1))
                    .Configure<ClusterMembershipOptions>(options =>
                    {
                        options.DefunctSiloExpiration = TimeSpan.FromHours(1);
                        options.NumMissedProbesLimit = 2;
                        options.NumMissedTableIAmAliveLimit = 1;
                        options.NumVotesForDeathDeclaration = 1;
                    })
                    .UseAdoNetClustering(options =>
                    {
                        options.Invariant = Settings.PostgresInvariantName;
                        options.ConnectionString = postgresConnectionString;
                    })
                    .AddGrainStorage(Actors.Constants.Settings.ActorStateStoreName, postgresConnectionString)
                    .Configure<EndpointOptions>(options => options.AdvertisedIPAddress = HostNetwork.GetHostIp())
                    .ConfigureServices(services =>
                    {
                        services.ConfigureJsonSerializerOptions();
                        services.Configure<ConsoleLifetimeOptions>(opt => opt.SuppressStatusMessages = true);
                        services.AddRedisEntityRepositories();
                        services.AddSingleton<ServerCommunicator>();
                        services.AddSingleton<IServerCommunicator>(serviceProvider => serviceProvider.GetRequiredService<ServerCommunicator>());
                        services.AddSingleton<ILifecycleParticipant<ISiloLifecycle>, ServerCommunicatorStartup>();
                        services.AddSingleton<IHasher, FaemiyahPasswordHasher>();
                        services.AddSingleton<ILogicUnitFactory, LogicUnitFactory>();
                        services.AddSingleton<IMathExpression, MathExpression>();
                        services.AddSingleton<IResolverRandom, ResolverRandom>();
                        services.AddSingleton<CachedEntityRepository<Ammo, string>, CachedEntityRepository<Ammo, string>>();
                        services.AddSingleton<CachedEntityRepository<ArcDiagram, string>, CachedEntityRepository<ArcDiagram, string>>();
                        services.AddSingleton<CachedEntityRepository<ClusterTable, string>, CachedEntityRepository<ClusterTable, string>>();
                        services.AddSingleton<CachedEntityRepository<CriticalDamageTable, string>, CachedEntityRepository<CriticalDamageTable, string>>();
                        services.AddSingleton<CachedEntityRepository<GameEntry, string>, CachedEntityRepository<GameEntry, string>>();
                        services.AddSingleton<CachedEntityRepository<PaperDoll, string>, CachedEntityRepository<PaperDoll, string>>();
                        services.AddSingleton<CachedEntityRepository<Unit, string>, CachedEntityRepository<Unit, string>>();
                        services.AddSingleton<CachedEntityRepository<Weapon, string>, CachedEntityRepository<Weapon, string>>();
                        services.AddSingleton(serviceProvider =>
                        {
                            return new RepositoryProvider(
                                serviceProvider.GetService<CachedEntityRepository<Ammo, string>>(),
                                serviceProvider.GetService<CachedEntityRepository<ArcDiagram, string>>(),
                                serviceProvider.GetService<CachedEntityRepository<ClusterTable, string>>(),
                                serviceProvider.GetService<CachedEntityRepository<CriticalDamageTable, string>>(),
                                serviceProvider.GetService<CachedEntityRepository<PaperDoll, string>>(),
                                serviceProvider.GetService<CachedEntityRepository<Unit, string>>(),
                                serviceProvider.GetService<CachedEntityRepository<Weapon, string>>()
                            );
                        });
                        services.AddSingleton<DataHelper>();
                    });
            });

        return siloHostBuilder.Build();
    }

    private static ISiloBuilder AddGrainStorage(this ISiloBuilder siloHostBuilder, string name, string connectionString)
    {
        siloHostBuilder.AddAdoNetGrainStorage(name, options =>
        {
            options.Invariant = Settings.PostgresInvariantName;
            options.ConnectionString = connectionString;
        });

        return siloHostBuilder;
    }
}