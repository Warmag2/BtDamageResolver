using Faemiyah.BtDamageResolver.Api.Constants;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;

namespace Faemiyah.BtDamageResolver.Actors.Logic.Extensions;

/// <summary>
/// Extensions for variable insertion.
/// </summary>
public static class VariableExtensions
{
    /// <summary>
    /// Insert variables to the data of all special damage and special feature entries of a weapon.
    /// </summary>
    /// <param name="weapon">The weapon to insert to. Not modified, since it may be a shared repository instance.</param>
    /// <param name="firingSolution">The firing solution to insert from.</param>
    /// <param name="unit">The unit to insert from.</param>
    /// <returns>A copy of the weapon with the variables replaced.</returns>
    public static Weapon InsertVariables(this Weapon weapon, FiringSolution firingSolution, UnitEntry unit)
    {
        var copy = weapon.Copy();
        copy.SpecialDamage.ForEach(s => s.Data = s.Data.InsertVariables(firingSolution, unit));
        copy.SpecialFeatures.ForEach(s => s.Data = s.Data.InsertVariables(firingSolution, unit));

        return copy;
    }

    private static string InsertVariables(this string input, FiringSolution firingSolution, UnitEntry unit)
    {
        return input?
            .Replace(Names.ExpressionVariableNameDistance, firingSolution.Distance.ToString())
            .Replace(Names.ExpressionVariableNameTonnage, unit.Tonnage.ToString());
    }
}