using System.Collections.Generic;
using Faemiyah.BtDamageResolver.Api.Extensions;
using static Faemiyah.BtDamageResolver.Api.Extensions.CollectionExtensions;

namespace Faemiyah.BtDamageResolver.Api.Entities;

/// <summary>
/// Entity for tracking spent attack resources like heat and ammo.
/// </summary>
public class Consumables
{
    /// <summary>
    /// The ammo spent.
    /// </summary>
    public Dictionary<string, int> AmmoUsage { get; set; } = [];

    /// <summary>
    /// Heat generated.
    /// </summary>
    public int Heat { get; set; }

    /// <summary>
    /// Amount of targeting difficulty -inducing effects for this unit (for now, only EMP).
    /// </summary>
    public int Penalty { get; set; }

    /// <summary>
    /// Provides a deep copy of this consumables object.
    /// </summary>
    /// <returns>A new <see cref="Consumables"/> object that is a deep copy of this instance.</returns>
    public Consumables Copy()
    {
        return new Consumables
        {
            Heat = Heat,
            Penalty = Penalty,
            AmmoUsage = AmmoUsage.Copy()
        };
    }

    /// <summary>
    /// Merges an another <see cref="Consumables"/> instance into this one, combining their ammo usage, heat, and penalty.
    /// </summary>
    /// <param name="input">The <see cref="Consumables"/> instance to merge into this one.</param>
    public void Merge(Consumables input)
    {
        Heat += input.Heat;
        Penalty += input.Penalty;
        
        foreach (var (ammoType, ammoAmount) in input.AmmoUsage)
        {
            SpendAmmo(ammoType, ammoAmount);
        }
    }

    /// <summary>
    /// Spend ammo of given type and amount.
    /// </summary>
    /// <param name="ammoType">The type of ammo to spend.</param>
    /// <param name="ammoAmount">The amount of ammo to spend.</param>
    public void SpendAmmo(string ammoType, int ammoAmount)
    {
        AmmoUsage.Insert(ammoType, ammoAmount);
    }
}
