using System.Collections.Generic;
using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.Tests;

/// <summary>
/// Tests for weapon entity copying and transformations.
/// </summary>
/// <remarks>
/// Weapons and ammo come from shared repository caches, so transformations must never mutate their source.
/// </remarks>
[TestFixture]
internal class WeaponTests
{
    /// <summary>
    /// Multiplying a weapon must not change the heat of the source weapon.
    /// </summary>
    [Test]
    public void Multiply_DoesNotMutateSourceHeat()
    {
        // Arrange
        var weapon = CreateWeapon(heat: 3);

        // Act
        weapon.Multiply(2);

        // Assert
        weapon.Heat.Should().AllSatisfy(h => h.Value.Should().Be(3));
    }

    /// <summary>
    /// Merging a weapon bay must not change the heat of the first weapon in the bay.
    /// </summary>
    [Test]
    public void CreateWeaponBayWeapon_DoesNotMutateFirstWeaponHeat()
    {
        // Arrange
        var first = CreateWeapon(heat: 3);
        var second = CreateWeapon(heat: 5);

        // Act
        Weapon.CreateWeaponBayWeapon([first, second]);

        // Assert
        first.Heat.Should().AllSatisfy(h => h.Value.Should().Be(3));
    }

    /// <summary>
    /// Multiplying a weapon with ammo applied must not change the heat of the source ammo.
    /// </summary>
    [Test]
    public void ApplyAmmoThenMultiply_DoesNotMutateAmmoHeat()
    {
        // Arrange
        var weapon = CreateWeapon(heat: 3);
        var ammo = new Ammo { Name = "TestAmmo", Heat = CreateRangeDictionary(4) };
        var weaponWithAmmo = weapon.ApplyAmmo(ammo);

        // Act
        weaponWithAmmo.Multiply(2);

        // Assert
        ammo.Heat.Should().AllSatisfy(h => h.Value.Should().Be(4));
    }

    /// <summary>
    /// Copying a weapon must keep its capital scale and weapon class.
    /// </summary>
    [Test]
    public void Copy_PreservesCapitalScaleAndClass()
    {
        // Arrange
        var weapon = CreateWeapon(heat: 3);
        weapon.CapitalScale = true;
        weapon.Class = WeaponClass.CapitalMissile;

        // Act
        var copy = weapon.Copy();

        // Assert
        copy.CapitalScale.Should().BeTrue();
        copy.Class.Should().Be(WeaponClass.CapitalMissile);
    }

    private static Weapon CreateWeapon(int heat)
    {
        var weapon = new Weapon
        {
            Name = "TestWeapon",
            AttackType = AttackType.Normal,
            Class = WeaponClass.Laser,
            Damage = CreateRangeDictionary(5),
            Heat = CreateRangeDictionary(heat),
            Range = CreateRangeDictionary(1),
            RangeAerospace = RangeBracket.Medium,
            Type = WeaponType.Energy,
        };

        weapon.FillMissingFields();

        return weapon;
    }

    private static Dictionary<RangeBracket, int> CreateRangeDictionary(int value)
    {
        return new Dictionary<RangeBracket, int>
        {
            { RangeBracket.PointBlank, value },
            { RangeBracket.Short, value },
            { RangeBracket.Medium, value },
            { RangeBracket.Long, value },
            { RangeBracket.Extreme, value },
            { RangeBracket.OutOfRange, value },
        };
    }
}
