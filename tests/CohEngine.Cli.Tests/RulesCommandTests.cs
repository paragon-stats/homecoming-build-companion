using CohEngine.Core.Registry;

namespace CohEngine.Cli.Tests;

public sealed class RulesCommandTests
{
    [Fact]
    public void Every_rule_carries_a_summary()
    {
        RuleInfo[] rules = [.. RuleRegistry.Legality(), .. RuleRegistry.HardLimits(), .. RuleRegistry.EnhancementAspects, .. RuleRegistry.Metrics()];

        Assert.All(rules, rule => Assert.False(string.IsNullOrWhiteSpace(rule.Summary), rule.Id));
        Assert.Equal(rules.Length, rules.Select(rule => rule.Id).Distinct(StringComparer.Ordinal).Count());
    }
}
