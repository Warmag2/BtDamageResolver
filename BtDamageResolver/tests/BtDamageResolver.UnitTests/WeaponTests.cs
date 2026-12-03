using System.Collections.Generic;
using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.UnitTests;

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
    /// Copying a weapon must produce an equivalent weapon which shares no mutable members with the source.
    /// </summary>
    [Test]
    public void Copy_FullyPopulatedWeapon_ProducesEquivalentDeepCopy()
    {
        // Arrange
        var weapon = new Weapon
        {
            Name = "TestCapitalMissile",
            Ammo = new Dictionary<string, string> { { "Standard", "TestAmmoStandard" }, { "Nuclear", "TestAmmoNuclear" } },
            AmmoDefault = "Standard",
            AmmoProxyName = "TestProxy",
            AppliedAmmo = "Nuclear",
            AttackType = AttackType.Artillery,
            CapitalScale = true,
            Class = WeaponClass.CapitalMissile,
            ClusterBonus = CreateRangeDictionary(1),
            ClusterDamage = 2,
            ClusterSize = 3,
            ClusterTable = "TestClusterTable",
            Damage = CreateRangeDictionary(4),
            DamageAerospace = CreateRangeDictionary(5),
            Heat = CreateRangeDictionary(6),
            HitModifier = -1,
            Instances = 7,
            MultiAmmo = true,
            Range = CreateRangeDictionary(8),
            RangeAerospace = RangeBracket.Extreme,
            RangeMinimum = 9,
            SpecialDamage = [new SpecialDamageEntry { Type = SpecialDamageType.Emp, Data = "10" }, new SpecialDamageEntry { Type = SpecialDamageType.Heat, Data = "11" }],
            SpecialFeatures = [new WeaponFeatureEntry { Type = WeaponFeature.Homing, Data = "12" }, new WeaponFeatureEntry { Type = WeaponFeature.IndirectFire, Data = "13" }],
            Type = WeaponType.Missile,
            UsesAmmo = true,
        };

        // Act
        var copy = weapon.Copy();

        // Assert
        copy.Should().BeEquivalentTo(weapon);
        copy.Ammo.Should().NotBeSameAs(weapon.Ammo);
        copy.ClusterBonus.Should().NotBeSameAs(weapon.ClusterBonus);
        copy.Damage.Should().NotBeSameAs(weapon.Damage);
        copy.DamageAerospace.Should().NotBeSameAs(weapon.DamageAerospace);
        copy.Heat.Should().NotBeSameAs(weapon.Heat);
        copy.Range.Should().NotBeSameAs(weapon.Range);
        copy.SpecialDamage.Should().NotBeSameAs(weapon.SpecialDamage);
        copy.SpecialDamage.Should().AllSatisfy(entry => weapon.SpecialDamage.Should().NotContain(source => ReferenceEquals(source, entry)));
        copy.SpecialFeatures.Should().NotBeSameAs(weapon.SpecialFeatures);
        copy.SpecialFeatures.Should().AllSatisfy(entry => weapon.SpecialFeatures.Should().NotContain(source => ReferenceEquals(source, entry)));
    }

    /// <summary>
    /// Weapons whose special features differ only in how many times each feature repeats must not merge into a bay.
    /// </summary>
    [Test]
    public void MergeIntoBay_SameFeaturesWithDifferentMultiplicity_DoesNotMerge()
    {
        // Arrange
        var first = CreateWeapon(heat: 3);
        first.SpecialFeatures = [CreateFeature(WeaponFeature.Homing), CreateFeature(WeaponFeature.Homing), CreateFeature(WeaponFeature.IndirectFire)];
        var second = CreateWeapon(heat: 3);
        second.SpecialFeatures = [CreateFeature(WeaponFeature.Homing), CreateFeature(WeaponFeature.IndirectFire), CreateFeature(WeaponFeature.IndirectFire)];

        // Act
        var merged = first.MergeIntoBay(second);

        // Assert
        merged.Should().BeFalse();
    }

    /// <summary>
    /// Comparing a weapon feature entry to null must report inequality instead of throwing.
    /// </summary>
    [Test]
    public void WeaponFeatureEntryEquals_Null_IsFalse()
    {
        // Arrange
        var entry = CreateFeature(WeaponFeature.Homing);

        // Act
        var equal = entry.Equals((object)null);

        // Assert
        equal.Should().BeFalse();
    }

    /// <summary>
    /// Comparing a special damage entry to null must report inequality instead of throwing.
    /// </summary>
    [Test]
    public void SpecialDamageEntryEquals_Null_IsFalse()
    {
        // Arrange
        var entry = new SpecialDamageEntry { Type = SpecialDamageType.Emp, Data = "2" };

        // Act
#pragma warning disable CA1508 // False positive: comparing against null is the behavior under test.
        var equal = entry.Equals((object)null);
#pragma warning restore CA1508

        // Assert
        equal.Should().BeFalse();
    }

    private static WeaponFeatureEntry CreateFeature(WeaponFeature type)
    {
        return new WeaponFeatureEntry { Type = type, Data = "0" };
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
