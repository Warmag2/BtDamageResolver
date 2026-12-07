using System;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories;
using Faemiyah.BtDamageResolver.Api.Constants;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Faemiyah.BtDamageResolver.Api.Extensions;

/// <summary>
/// Extensions for service collections.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Redis connection multiplexer and Redis-backed entity repositories for all repository entity types.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddRedisEntityRepositories(this IServiceCollection services)
    {
        services.AddSingleton<IConnectionMultiplexer>(serviceProvider => ConnectionMultiplexer.Connect(
            serviceProvider.GetRequiredService<IConfiguration>().GetConnectionString(Settings.RedisConnectionStringName)
                ?? throw new InvalidOperationException($"No '{Settings.RedisConnectionStringName}' connection string configured.")));
        services.AddSingleton<IEntityRepository<Ammo, string>, RedisEntityRepository<Ammo>>();
        services.AddSingleton<IEntityRepository<ArcDiagram, string>, RedisEntityRepository<ArcDiagram>>();
        services.AddSingleton<IEntityRepository<ClusterTable, string>, RedisEntityRepository<ClusterTable>>();
        services.AddSingleton<IEntityRepository<CriticalDamageTable, string>, RedisEntityRepository<CriticalDamageTable>>();
        services.AddSingleton<IEntityRepository<GameEntry, string>, RedisEntityRepository<GameEntry>>();
        services.AddSingleton<IEntityRepository<PaperDoll, string>, RedisEntityRepository<PaperDoll>>();
        services.AddSingleton<IEntityRepository<Unit, string>, RedisEntityRepository<Unit>>();
        services.AddSingleton<IEntityRepository<Weapon, string>, RedisEntityRepository<Weapon>>();

        return services;
    }
}
