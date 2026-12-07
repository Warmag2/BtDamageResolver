using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Enums;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.UnitTests;

/// <summary>
/// Tests for weapon bay references.
/// </summary>
[TestFixture]
internal class WeaponBayReferenceTests
{
    /// <summary>
    /// Converting a weapon bay into a reference must preserve every member the reference has.
    /// </summary>
    [Test]
    public void Constructor_FromWeaponBay_PreservesAllMembers()
    {
        // Arrange
        var weaponBay = new WeaponBay { Arc = Arc.Nose, Name = "Bay" };
        weaponBay.Weapons.Add(new WeaponEntry { Ammo = "Ammo", Amount = 2, Modifier = 1, WeaponName = "Weapon" });

        // Act
        var reference = new WeaponBayReference(weaponBay);

        // Assert
        reference.Should().BeEquivalentTo(weaponBay, options => options.ExcludingMissingMembers());
    }

    /// <summary>
    /// Copying a weapon bay reference must preserve every member without sharing the weapon list.
    /// </summary>
    [Test]
    public void Copy_PreservesAllMembers()
    {
        // Arrange
        var reference = new WeaponBayReference { Arc = Arc.Aft, Name = "Bay" };
        reference.Weapons.Add(new WeaponEntryReference { Ammo = "Ammo", Amount = 2, Modifier = 1, WeaponName = "Weapon" });

        // Act
        var copy = reference.Copy();

        // Assert
        copy.Should().BeEquivalentTo(reference);
        copy.Weapons.Should().NotBeSameAs(reference.Weapons);
    }
}
