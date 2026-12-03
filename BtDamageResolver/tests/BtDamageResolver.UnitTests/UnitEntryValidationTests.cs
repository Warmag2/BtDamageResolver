using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Validation;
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

    /// <summary>
    /// A weapon entry without a weapon name must be reported as a validation failure instead of throwing.
    /// </summary>
    /// <param name="weaponName">The missing weapon name.</param>
    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void Validate_WeaponEntryWithoutName_FailsWithoutThrowing(string weaponName)
    {
        // Arrange
        var unit = CreateValidMech();
        unit.WeaponBays[0].Weapons.Add(new WeaponEntry { WeaponName = weaponName });

        // Act
        var result = unit.Validate();

        // Assert
        result.Should().BeEquivalentTo(new RulesValidationResult { IsValid = false, Reasons = ["Weapon entry has no weapon name."] });
    }

    /// <summary>
    /// A unit without jump jets must not be allowed to use the jump movement class, even with zero movement.
    /// </summary>
    [Test]
    public void Validate_JumpWithoutJumpJets_Fails()
    {
        // Arrange
        var unit = CreateValidMech();
        unit.JumpJets = 0;
        unit.MovementClass = MovementClass.Jump;
        unit.Movement = 0;

        // Act
        var result = unit.Validate();

        // Assert
        result.Should().BeEquivalentTo(new RulesValidationResult { IsValid = false, Reasons = ["Unit has Jump movement mode but no jump jets."] });
    }

    private static UnitEntry CreateValidMech()
    {
        var weaponBay = new WeaponBay();
        weaponBay.Weapons.Add(new WeaponEntry { WeaponName = "Medium Laser" });

        var unit = new UnitEntry { Name = "TestMech", Type = UnitType.Mech, Tonnage = 50, Speed = 4, JumpJets = 4, MovementClass = MovementClass.Normal, Movement = 3 };
        unit.WeaponBays.Add(weaponBay);

        return unit;
    }
}
