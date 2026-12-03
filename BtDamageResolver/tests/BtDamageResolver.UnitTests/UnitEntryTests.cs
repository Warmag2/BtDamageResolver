using System;
using System.Collections.Generic;
using AwesomeAssertions;
using AwesomeAssertions.Equivalency;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Enums;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.UnitTests;

/// <summary>
/// Tests for unit entry copying.
/// </summary>
[TestFixture]
internal class UnitEntryTests
{
    /// <summary>
    /// Copying a unit entry must preserve all data, generate a new identity and share no mutable members with the source.
    /// </summary>
    [Test]
    public void Copy_FullyPopulatedUnitEntry_ProducesEquivalentCopyWithNewIdentity()
    {
        // Arrange
        var timeStamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var primaryTarget = Guid.NewGuid();
        var secondaryTarget = Guid.NewGuid();
        var unitEntry = new UnitEntry
        {
            Consumables = new Consumables { AmmoUsage = new Dictionary<string, int> { { "TestAmmoA", 2 }, { "TestAmmoB", 3 } }, Heat = 4, Penalty = 5 },
            Evading = true,
            Features = [UnitFeature.Ams, UnitFeature.MultiTarget],
            Gunnery = 3,
            JumpJets = 6,
            Movement = 7,
            MovementClass = MovementClass.Jump,
            MultiTarget = true,
            Name = "TestUnit 9",
            Narced = true,
            Piloting = 4,
            Sinks = 12,
            Speed = 5,
            Stance = Stance.Prone,
            StaticDataHidden = true,
            Tagged = true,
            TimeStamp = timeStamp,
            Tonnage = 75,
            Troopers = 2,
            Type = UnitType.MechQuad,
            WeaponBays =
            [
                CreateWeaponBay(Arc.Front, "TestBayFront", primaryTarget, Direction.Left, timeStamp),
                CreateWeaponBay(Arc.Rear, "TestBayRear", secondaryTarget, Direction.Rear, timeStamp),
            ],
        };

        // Act
        var copy = unitEntry.Copy();

        // Assert
        copy.Should().BeEquivalentTo(unitEntry, options => options
            .Excluding(u => u.Name)
            .Excluding((IMemberInfo m) => m.Name == nameof(UnitEntry.Id) || m.Name == nameof(UnitEntry.TimeStamp)));
        copy.Id.Should().NotBe(unitEntry.Id);
        copy.Name.Should().Be("TestUnit 10");
        copy.TimeStamp.Should().BeAfter(timeStamp);
        copy.Consumables.Should().NotBeSameAs(unitEntry.Consumables);
        copy.Consumables.AmmoUsage.Should().NotBeSameAs(unitEntry.Consumables.AmmoUsage);
        copy.Features.Should().NotBeSameAs(unitEntry.Features);
        copy.WeaponBays.Should().NotBeSameAs(unitEntry.WeaponBays);
        copy.WeaponBays.Should().AllSatisfy(bay => unitEntry.WeaponBays.Should().NotContain(source => ReferenceEquals(source, bay)));
    }

    private static WeaponBay CreateWeaponBay(Arc arc, string name, Guid target, Direction direction, DateTime timeStamp)
    {
        return new WeaponBay
        {
            Arc = arc,
            FiringSolution = new FiringSolution
            {
                AttackModifier = 1,
                Cover = Cover.Lower,
                Direction = direction,
                Distance = 6,
                RelativeArc = Arc.Front,
                Target = target,
                TimeStamp = timeStamp,
            },
            Name = name,
            TimeStamp = timeStamp,
            Weapons =
            [
                new WeaponEntry { Ammo = "TestAmmoA", Amount = 2, Modifier = 1, State = WeaponState.Inactive, TimeStamp = timeStamp, WeaponName = "TestWeaponA" },
                new WeaponEntry { Ammo = "TestAmmoB", Amount = 1, Modifier = -1, State = WeaponState.Destroyed, TimeStamp = timeStamp, WeaponName = "TestWeaponB" },
            ],
        };
    }
}
