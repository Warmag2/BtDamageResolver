using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Enums;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.UnitTests;

/// <summary>
/// Tests for unit entry validation.
/// </summary>
[TestFixture]
internal class UnitEntryValidationTests
{
    /// <summary>
    /// Large aerospace bays are merged into a single weapon, so all weapons in a bay must share the same modifier.
    /// </summary>
    /// <param name="secondModifier">The modifier of the second weapon in the bay.</param>
    /// <param name="expectedFailure">Whether the differing modifier failure is expected.</param>
    [TestCase(0, false)]
    [TestCase(1, true)]
    public void Validate_LargeAerospaceBayModifiers_FailsWhenModifiersDiffer(int secondModifier, bool expectedFailure)
    {
        // Arrange
        var weaponBay = new WeaponBay();
        weaponBay.Weapons.Add(new WeaponEntry { WeaponName = "Weapon", Modifier = 0 });
        weaponBay.Weapons.Add(new WeaponEntry { WeaponName = "Weapon", Modifier = secondModifier });

        var unit = new UnitEntry { Type = UnitType.AerospaceDropshipSpheroid };
        unit.WeaponBays.Add(weaponBay);

        // Act
        var result = unit.Validate();

        // Assert
        result.Reasons.Exists(r => r.Contains("differing modifiers")).Should().Be(expectedFailure);
    }
}
