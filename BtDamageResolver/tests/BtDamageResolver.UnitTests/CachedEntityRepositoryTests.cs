using System.Collections.Generic;
using System.Threading.Tasks;
using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.UnitTests;

/// <summary>
/// Tests for the error code contract of the cached entity repository.
/// </summary>
[TestFixture]
internal class CachedEntityRepositoryTests
{
    /// <summary>
    /// Adding an entity which is already cached must fail with AlreadyExists without writing to the backing repository.
    /// </summary>
    /// <returns>A task which finishes when the test has run.</returns>
    [Test]
    public async Task AddAsync_EntityAlreadyCached_ThrowsAlreadyExistsWithoutWritingBackend()
    {
        // Arrange
        var existing = new Ammo { Name = "TestAmmo", HitModifier = 1 };
        var backingRepository = new Mock<IEntityRepository<Ammo, string>>(MockBehavior.Strict);
        backingRepository.Setup(r => r.GetAll()).Returns([existing]);
        var repository = new CachedEntityRepository<Ammo, string>(NullLogger<CachedEntityRepository<Ammo, string>>.Instance, backingRepository.Object);

        // Act
        var act = () => repository.AddAsync(new Ammo { Name = "TestAmmo", HitModifier = 2 });

        // Assert
        (await act.Should().ThrowAsync<DataAccessException>()).Which.ErrorCode.Should().Be(DataAccessErrorCode.AlreadyExists);
        repository.GetAll().Should().BeEquivalentTo([existing]);
        backingRepository.Verify(r => r.AddAsync(It.IsAny<Ammo>()), Times.Never);
    }

    /// <summary>
    /// Getting an entity which is not cached must fail with NotFound.
    /// </summary>
    [Test]
    public void Get_EntityNotCached_ThrowsNotFound()
    {
        // Arrange
        var backingRepository = new Mock<IEntityRepository<Ammo, string>>(MockBehavior.Strict);
        backingRepository.Setup(r => r.GetAll()).Returns(new List<Ammo>());
        var repository = new CachedEntityRepository<Ammo, string>(NullLogger<CachedEntityRepository<Ammo, string>>.Instance, backingRepository.Object);

        // Act
        var act = () => repository.Get("TestAmmo");

        // Assert
        act.Should().Throw<DataAccessException>().Which.ErrorCode.Should().Be(DataAccessErrorCode.NotFound);
    }

    /// <summary>
    /// A NotFound failure from the backing repository must reach the caller unchanged and leave the cache untouched.
    /// </summary>
    /// <returns>A task which finishes when the test has run.</returns>
    [Test]
    public async Task UpdateAsync_BackendReportsNotFound_PropagatesNotFound()
    {
        // Arrange
        var backingRepository = new Mock<IEntityRepository<Ammo, string>>(MockBehavior.Strict);
        backingRepository.Setup(r => r.GetAll()).Returns(new List<Ammo>());
        backingRepository.Setup(r => r.UpdateAsync(It.IsAny<Ammo>())).ThrowsAsync(new DataAccessException(DataAccessErrorCode.NotFound));
        var repository = new CachedEntityRepository<Ammo, string>(NullLogger<CachedEntityRepository<Ammo, string>>.Instance, backingRepository.Object);

        // Act
        var act = () => repository.UpdateAsync(new Ammo { Name = "TestAmmo" });

        // Assert
        (await act.Should().ThrowAsync<DataAccessException>()).Which.ErrorCode.Should().Be(DataAccessErrorCode.NotFound);
        repository.GetAll().Should().BeEmpty();
    }
}
