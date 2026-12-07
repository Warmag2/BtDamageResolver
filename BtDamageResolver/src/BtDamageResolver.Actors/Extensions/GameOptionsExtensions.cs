using System.Collections.Generic;
using Faemiyah.BtDamageResolver.Api.Enums;
using Faemiyah.BtDamageResolver.Api.Options;

namespace Faemiyah.BtDamageResolver.Actors.Extensions;

/// <summary>
/// Extensions for <see cref="GameOptions"/>.
/// </summary>
public static class GameOptionsExtensions
{
    private static readonly GameOptions DefaultGameOptions = new();

    /// <summary>
    /// Checks whether a rule is active, falling back to the default value if the rule is not present in the options.
    /// </summary>
    /// <param name="gameOptions">The game options.</param>
    /// <param name="rule">The rule to check.</param>
    /// <returns><b>True</b> if the rule is active, <b>false</b> otherwise.</returns>
    public static bool IsRuleActive(this GameOptions gameOptions, Rule rule)
    {
        return gameOptions.Rules.TryGetValue(rule, out var isActive) ? isActive : DefaultGameOptions.Rules.GetValueOrDefault(rule);
    }
}
