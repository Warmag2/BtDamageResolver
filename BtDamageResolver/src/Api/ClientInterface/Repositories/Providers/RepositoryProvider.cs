using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;

namespace Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories.Providers;

/// <summary>
/// A repository provider is responsible for providing access to a specific repository.
/// </summary>
/// <remarks>
/// Mostly for dependency injection purposes, this interface is used to provide access to a specific repository.
/// </remarks>
public class RepositoryProvider
{
    /// <summary>
    /// The ammo repository.
    /// </summary>
    public IEntityRepository<Ammo, string> AmmoRepository { get; init; }
    
    /// <summary>
    /// The arc diagram repository.
    /// </summary>
    public IEntityRepository<ArcDiagram, string> ArcDiagramRepository { get; init; }
    
    /// <summary>
    /// The cluster table repository.
    /// </summary>
    public IEntityRepository<ClusterTable, string> ClusterTableRepository { get; init; }
    
    /// <summary>
    /// The critical damage table repository.
    /// </summary>
    public IEntityRepository<CriticalDamageTable, string> CriticalDamageTableRepository { get; init; }
    
    /// <summary>
    /// The paper doll repository.
    /// </summary>
    public IEntityRepository<PaperDoll, string> PaperDollRepository { get; init; }
    
    /// <summary>
    /// The unit repository.
    /// </summary>
    public IEntityRepository<Unit, string> UnitRepository { get; init; }
    
    /// <summary>
    /// The weapon repository.
    /// </summary>
    public IEntityRepository<Weapon, string> WeaponRepository { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RepositoryProvider"/> class.
    /// </summary>
    /// <param name="ammoRepository">The ammo repository.</param>
    /// <param name="arcDiagramRepository">The arc diagram repository.</param>
    /// <param name="clusterTableRepository">The cluster table repository.</param>
    /// <param name="criticalDamageTableRepository">The critical damage table repository.</param>
    /// <param name="paperDollRepository">The paper doll repository.</param>
    /// <param name="unitRepository">The unit repository.</param>
    /// <param name="weaponRepository">The weapon repository.</param>
    public RepositoryProvider(
        IEntityRepository<Ammo, string> ammoRepository,
        IEntityRepository<ArcDiagram, string> arcDiagramRepository,
        IEntityRepository<ClusterTable, string> clusterTableRepository,
        IEntityRepository<CriticalDamageTable, string> criticalDamageTableRepository,
        IEntityRepository<PaperDoll, string> paperDollRepository,
        IEntityRepository<Unit, string> unitRepository,
        IEntityRepository<Weapon, string> weaponRepository)
    {
        AmmoRepository = ammoRepository;
        ArcDiagramRepository = arcDiagramRepository;
        ClusterTableRepository = clusterTableRepository;
        CriticalDamageTableRepository = criticalDamageTableRepository;
        PaperDollRepository = paperDollRepository;
        UnitRepository = unitRepository;
        WeaponRepository = weaponRepository;
    }
}
