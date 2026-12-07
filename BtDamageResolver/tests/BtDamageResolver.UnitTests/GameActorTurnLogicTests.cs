using System;
using System.Collections.Generic;
using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Actors;
using Faemiyah.BtDamageResolver.Api.Entities;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.UnitTests;

/// <summary>
/// Tests for the turn logic of the game actor.
/// </summary>
[TestFixture]
internal class GameActorTurnLogicTests
{
    /// <summary>
    /// A unit must spend the ammo it used both as an attacker and as a defender, and nothing from reports it is not part of.
    /// </summary>
    [Test]
    public void ProcessUnitAmmo_UnitAttacksAndDefends_SpendsAttackerAndDefenderAmmo()
    {
        // Arrange
        var unit = new UnitEntry { Consumables = new Consumables { AmmoUsage = new() { { "LRM", 1 } } } };
        var otherUnitId = Guid.NewGuid();
        var damageReports = new List<DamageReport>
        {
            new()
            {
                TargetUnitId = otherUnitId,
                FiringUnitIds = [unit.Id],
                ConsumablesAttackers = new() { { unit.Id, new Consumables { AmmoUsage = new() { { "LRM", 2 }, { "SRM", 1 } } } } },
                ConsumablesDefender = new Consumables { AmmoUsage = new() { { "AMS", 5 } } }
            },
            new()
            {
                TargetUnitId = unit.Id,
                FiringUnitIds = [otherUnitId],
                ConsumablesAttackers = new() { { otherUnitId, new Consumables { AmmoUsage = new() { { "LRM", 7 } } } } },
                ConsumablesDefender = new Consumables { AmmoUsage = new() { { "AMS", 2 } } }
            },
            new()
            {
                TargetUnitId = otherUnitId,
                FiringUnitIds = [otherUnitId],
                ConsumablesAttackers = new() { { otherUnitId, new Consumables { AmmoUsage = new() { { "SRM", 3 } } } } },
                ConsumablesDefender = new Consumables { AmmoUsage = new() { { "AMS", 4 } } }
            }
        };

        // Act
        GameActor.ProcessUnitAmmo(damageReports, unit);

        // Assert
        unit.Consumables.Should().BeEquivalentTo(new Consumables { AmmoUsage = new() { { "LRM", 3 }, { "SRM", 1 }, { "AMS", 2 } } });
    }
}
