using System;
using System.Collections.Generic;
using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Api.Entities;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Extensions;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.UnitTests;

/// <summary>
/// Tests for damage reports and their consumables.
/// </summary>
[TestFixture]
internal class DamageReportTests
{
    /// <summary>
    /// Removing a report from a turn which no longer exists must report failure instead of throwing.
    /// </summary>
    [Test]
    public void DamageReportContainerRemove_LastReportOfTurnAlreadyRemoved_ReturnsFalse()
    {
        // Arrange
        var damageReport = new DamageReport { Turn = 3 };
        var container = new DamageReportContainer();
        container.Add(damageReport);
        container.Remove(damageReport);

        // Act
        var removed = container.Remove(damageReport);

        // Assert
        removed.Should().BeFalse();
        container.IsEmpty().Should().BeTrue();
    }

    /// <summary>
    /// A blank copy must preserve the members which identify the target and the event.
    /// </summary>
    [Test]
    public void BlankCopy_PreservesIdentifyingMembers()
    {
        // Arrange
        var damageReport = CreateDamageReport();

        // Act
        var copy = damageReport.BlankCopy();

        // Assert
        copy.Should().BeEquivalentTo(
            damageReport,
            options => options
                .Including(d => d.InitialTroopers)
                .Including(d => d.Phase)
                .Including(d => d.TargetUnitId)
                .Including(d => d.TargetUnitName)
                .Including(d => d.Turn));
    }

    /// <summary>
    /// Merging damage reports from multiple attackers must combine every member of every report.
    /// </summary>
    [Test]
    public void Merge_ReportsFromMultipleAttackers_CombinesAllMembers()
    {
        // Arrange
        var targetUnitId = Guid.NewGuid();
        var paperDoll = new PaperDoll { Type = PaperDollType.BattleArmor };
        var attackerA = Guid.NewGuid();
        var attackerB = Guid.NewGuid();
        var damageReports = new List<DamageReport>
        {
            CreateWeaponReport(targetUnitId, paperDoll, attackerA, "A", heat: 3, ammo: "LRM", damage: 5),
            CreateWeaponReport(targetUnitId, paperDoll, attackerA, "A", heat: 2, ammo: "SRM", damage: 4),
            CreateWeaponReport(targetUnitId, paperDoll, attackerB, "B", heat: 1, ammo: "LRM", damage: 2)
        };

        var expected = new DamageReport
        {
            AttackLog = new AttackLog
            {
                Log =
                [
                    new AttackLogEntry(AttackLogEntryType.Hit, attackerA, "LRM"),
                    new AttackLogEntry(AttackLogEntryType.Hit, attackerA, "SRM"),
                    new AttackLogEntry(AttackLogEntryType.Hit, attackerB, "LRM")
                ]
            },
            ConsumablesAttackers = new()
            {
                { attackerA, new Consumables { Heat = 5, AmmoUsage = new() { { "LRM", 1 }, { "SRM", 1 } } } },
                { attackerB, new Consumables { Heat = 1, AmmoUsage = new() { { "LRM", 1 } } } }
            },
            ConsumablesDefender = new Consumables { AmmoUsage = new() { { "AMS", 3 } } },
            DamagePaperDoll = new DamagePaperDoll(paperDoll)
            {
                DamageCollection = new()
                {
                    { attackerA, [new DamageEntry(5, Location.BattleArmor), new DamageEntry(4, Location.BattleArmor)] },
                    { attackerB, [new DamageEntry(2, Location.BattleArmor)] }
                }
            },
            FiringUnitIds = [attackerA, attackerB],
            FiringUnitNames = new() { { attackerA, "A" }, { attackerB, "B" } },
            InitialTroopers = 4,
            Phase = Phase.Weapon,
            TargetUnitId = targetUnitId,
            TargetUnitName = "Target",
            Turn = 3
        };

        // Act
        var merged = damageReports.Merge();

        // Assert
        merged.Should().BeEquivalentTo(expected, options => options.Excluding(d => d.Id).Excluding(d => d.TimeStamp));
    }

    /// <summary>
    /// Merging consumables must sum every member.
    /// </summary>
    [Test]
    public void ConsumablesMerge_SumsAllMembers()
    {
        // Arrange
        var consumables = new Consumables { Heat = 1, Penalty = 1, AmmoUsage = new() { { "Ammo", 1 } } };
        var input = new Consumables { Heat = 2, Penalty = 2, AmmoUsage = new() { { "Ammo", 2 }, { "Other", 1 } } };

        // Act
        consumables.Merge(input);

        // Assert
        consumables.Should().BeEquivalentTo(new Consumables { Heat = 3, Penalty = 3, AmmoUsage = new() { { "Ammo", 3 }, { "Other", 1 } } });
    }

    /// <summary>
    /// Merging damage paper dolls of different types must fail instead of mixing damage across layouts.
    /// </summary>
    [Test]
    public void DamagePaperDollMerge_DifferentTypes_Throws()
    {
        // Arrange
        var damagePaperDoll = new DamagePaperDoll(new PaperDoll { Type = PaperDollType.BattleArmor });
        var input = new DamagePaperDoll(new PaperDoll { Type = PaperDollType.Mech });

        // Act
        var act = () => damagePaperDoll.Merge(input);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    private static DamageReport CreateDamageReport()
    {
        return new DamageReport
        {
            DamagePaperDoll = new DamagePaperDoll(new PaperDoll { Type = PaperDollType.BattleArmor }),
            FiringUnitIds = [],
            FiringUnitNames = [],
            InitialTroopers = 4,
            Phase = Phase.Weapon,
            TargetUnitId = Guid.NewGuid(),
            TargetUnitName = "Target",
            Turn = 3
        };
    }

    private static DamageReport CreateWeaponReport(Guid targetUnitId, PaperDoll paperDoll, Guid attackerId, string attackerName, int heat, string ammo, int damage)
    {
        var damageReport = new DamageReport
        {
            DamagePaperDoll = new DamagePaperDoll(paperDoll),
            FiringUnitIds = [attackerId],
            FiringUnitNames = new() { { attackerId, attackerName } },
            InitialTroopers = 4,
            Phase = Phase.Weapon,
            TargetUnitId = targetUnitId,
            TargetUnitName = "Target",
            Turn = 3
        };

        damageReport.Log(new AttackLogEntry(AttackLogEntryType.Hit, attackerId, ammo));
        damageReport.SpendAttackerHeat(attackerId, heat);
        damageReport.SpendAmmoAttacker(attackerId, ammo, 1);
        damageReport.SpendAmmoDefender("AMS", 1);
        damageReport.DamagePaperDoll.RecordDamage(attackerId, new DamageEntry(damage, Location.BattleArmor));

        return damageReport;
    }
}
