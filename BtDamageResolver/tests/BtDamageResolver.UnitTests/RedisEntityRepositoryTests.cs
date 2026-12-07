using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using StackExchange.Redis;

namespace Faemiyah.BtDamageResolver.UnitTests;

/// <summary>
/// Tests for the Redis entity repository.
/// </summary>
[TestFixture]
internal class RedisEntityRepositoryTests
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new();

    /// <summary>
    /// Adding an entity whose key already exists in Redis must fail with AlreadyExists instead of overwriting it.
    /// </summary>
    /// <returns>A task which finishes when the test has run.</returns>
    [Test]
    public async Task AddAsync_KeyAlreadyExists_ThrowsAlreadyExists()
    {
        // Arrange
        var database = new Mock<IDatabase>(MockBehavior.Strict);
        database
            .Setup(d => d.StringSetAsync("ResolverAmmo_TestAmmo", It.IsAny<RedisValue>(), It.IsAny<Expiration>(), ValueCondition.NotExists, It.IsAny<CommandFlags>()))
            .ReturnsAsync(false);
        var repository = CreateRepository(database);

        // Act
        var act = () => repository.AddAsync(new Ammo { Name = "TestAmmo" });

        // Assert
        (await act.Should().ThrowAsync<DataAccessException>()).Which.ErrorCode.Should().Be(DataAccessErrorCode.AlreadyExists);
    }

    /// <summary>
    /// Getting an entity which does not exist in Redis must fail with NotFound.
    /// </summary>
    [Test]
    public void Get_KeyMissing_ThrowsNotFound()
    {
        // Arrange
        var database = new Mock<IDatabase>(MockBehavior.Strict);
        database
            .Setup(d => d.StringGet("ResolverAmmo_TestAmmo", It.IsAny<CommandFlags>()))
            .Returns(RedisValue.Null);
        var repository = CreateRepository(database);

        // Act
        var act = () => repository.Get("TestAmmo");

        // Assert
        act.Should().Throw<DataAccessException>().Which.ErrorCode.Should().Be(DataAccessErrorCode.NotFound);
    }

    /// <summary>
    /// Getting all entities must read them in one batch and skip entities deleted after their keys were listed.
    /// </summary>
    [Test]
    public void GetAll_EntityDeletedAfterKeysWereListed_ReturnsOnlyRemainingEntities()
    {
        // Arrange
        var first = new Ammo { Name = "TestAmmoA", HitModifier = 1, ClusterSize = 2 };
        var third = new Ammo { Name = "TestAmmoC", HitModifier = -1, RangeMinimum = 3 };
        RedisKey[] keys = ["ResolverAmmo_TestAmmoA", "ResolverAmmo_TestAmmoB", "ResolverAmmo_TestAmmoC"];
        var database = new Mock<IDatabase>(MockBehavior.Strict);
        database
            .Setup(d => d.StringGet(It.Is<RedisKey[]>(k => k.SequenceEqual(keys)), It.IsAny<CommandFlags>()))
            .Returns([JsonSerializer.Serialize(first, JsonSerializerOptions), RedisValue.Null, JsonSerializer.Serialize(third, JsonSerializerOptions)]);
        var server = new Mock<IServer>(MockBehavior.Strict);
        server
            .Setup(s => s.Keys(It.IsAny<int>(), "ResolverAmmo_*", It.IsAny<int>(), It.IsAny<long>(), It.IsAny<int>(), It.IsAny<CommandFlags>()))
            .Returns(keys);
        var repository = CreateRepository(database, server);

        // Act
        var entities = repository.GetAll();

        // Assert
        entities.Should().BeEquivalentTo([first, third]);
    }

    private static RedisEntityRepository<Ammo> CreateRepository(Mock<IDatabase> database, Mock<IServer> server = null)
    {
        var endPoint = new DnsEndPoint("localhost", 6379);
        var connectionMultiplexer = new Mock<IConnectionMultiplexer>(MockBehavior.Strict);
        connectionMultiplexer.Setup(c => c.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        connectionMultiplexer.Setup(c => c.GetEndPoints(It.IsAny<bool>())).Returns([endPoint]);

        if (server != null)
        {
            connectionMultiplexer.Setup(c => c.GetServer(endPoint, It.IsAny<object>())).Returns(server.Object);
        }

        return new RedisEntityRepository<Ammo>(NullLogger<RedisEntityRepository<Ammo>>.Instance, Options.Create(JsonSerializerOptions), connectionMultiplexer.Object);
    }
}
