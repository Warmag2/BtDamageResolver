using System.Linq;
using Faemiyah.BtDamageResolver.Api.Validation;

namespace Faemiyah.BtDamageResolver.Actors.Logic;

/// <summary>
/// Validation methods which require repository data.
/// </summary>
public partial class LogicUnit
{
    /// <inheritdoc />
    public RulesValidationResult Validate()
    {
        var validationResult = Unit.Validate();

        foreach (var weaponEntry in Unit.WeaponBays.SelectMany(w => w.Weapons).Where(w => !string.IsNullOrWhiteSpace(w.WeaponName) && !RepositoryProvider.WeaponRepository.TryGet(w.WeaponName, out _)))
        {
            validationResult.Fail($"Unknown weapon: {weaponEntry.WeaponName}.");
        }

        // Weapon bay validation forms the weapons, so it requires all weapons to be known
        if (validationResult.IsValid)
        {
            ValidateWeaponBays(validationResult);
        }

        return validationResult;
    }

    /// <summary>
    /// Validates the weapon bays of this unit against repository data.
    /// </summary>
    /// <param name="validationResult">The validation result to fail with, if necessary.</param>
    protected virtual void ValidateWeaponBays(RulesValidationResult validationResult)
    {
    }
}
