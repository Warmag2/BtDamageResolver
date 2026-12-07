using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Extensions;

namespace Faemiyah.BtDamageResolver.Api.Entities;

/// <summary>
/// The damage paper doll for recording unit damage.
/// </summary>
[Serializable]
public class DamagePaperDoll
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DamagePaperDoll"/> class.
    /// </summary>
    /// <remarks>
    /// Blank constructor for serialization purposes.
    /// </remarks>
    public DamagePaperDoll()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DamagePaperDoll"/> class.
    /// </summary>
    /// <param name="basePaperDoll">The base paper doll to generate from.</param>
    public DamagePaperDoll(PaperDoll basePaperDoll)
    {
        PaperDoll = basePaperDoll;
    }

    /// <summary>
    /// The collection of normal damage entries.
    /// </summary>
    public Dictionary<Guid, List<DamageEntry>> DamageCollection { get; set; } = [];

    /// <summary>
    /// The paperdoll.
    /// </summary>
    public PaperDoll PaperDoll { get; set; }

    /// <summary>
    /// The paperdoll type.
    /// </summary>
    [JsonIgnore]
    public PaperDollType Type => PaperDoll.Type;

    /// <summary>
    /// Get all locations for this damage paper doll.
    /// </summary>
    /// <returns>The locations for this damage paper doll.</returns>
    [JsonIgnore]
    public HashSet<Location> Locations => DamageCollection.SelectMany(d => d.Value).Select(v => v.Location).ToHashSet();

    /// <summary>
    /// Gets the total damage of a specific special damage type.
    /// </summary>
    /// <param name="type">The type of special damage to fetch.</param>
    /// <returns>The total damage of a specific special damage type.</returns>
    public int GetTotalDamageOfType(SpecialDamageType type)
    {
        return DamageCollection.SelectMany(d => d.Value).Where(l => l.SpecialType == type).Sum(d => d.DamageAmount);
    }

    /// <summary>
    /// Merge this damage paper doll with another damage paper doll.
    /// </summary>
    /// <param name="damagePaperDoll">The damage paper doll to merge with.</param>
    /// <exception cref="InvalidOperationException">Thrown when the damage paper doll is for a different paper doll type.</exception>
    public void Merge(DamagePaperDoll damagePaperDoll)
    {
        if (Type != damagePaperDoll.Type)
        {
            throw new InvalidOperationException("Cannot merge two DamagePaperDolls of different types.");
        }

        DamageCollection.Merge(damagePaperDoll.DamageCollection);
    }

    /// <summary>
    /// Record damage to this damage paper doll.
    /// </summary>
    /// <param name="creatorId">The ID of the creator recording the damage.</param>
    /// <param name="damageEntry">The damage entry to record.</param>
    public void RecordDamage(Guid creatorId, DamageEntry damageEntry)
    {
        DamageCollection.Insert(creatorId, damageEntry);
    }

    /// <summary>
    /// Record damage to this damage paper doll.
    /// </summary>
    /// <param name="creatorId">The ID of the creator recording the damage.</param>
    /// <param name="damageEntries">The damage entries to record.</param>
    public void RecordDamage(Guid creatorId, List<DamageEntry> damageEntries)
    {
        DamageCollection.Insert(creatorId, damageEntries);
    }
}