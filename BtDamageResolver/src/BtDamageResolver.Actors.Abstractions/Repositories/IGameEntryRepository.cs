using Faemiyah.BtDamageResolver.Actors.Abstractions.Repositories.Prototypes;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Orleans;

namespace Faemiyah.BtDamageResolver.Actors.Abstractions.Repositories;

/// <summary>
/// Interface for a Game Entry Repository Actor.
/// </summary>
public interface IGameEntryRepository : IGrainWithIntegerKey, IExternalRepositoryActorBase<GameEntry, string>
{
}