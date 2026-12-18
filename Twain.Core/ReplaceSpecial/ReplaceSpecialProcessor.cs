namespace Twain.Core.ReplaceSpecial;

/// <summary>
/// Provides user-interface-independent execution of advanced
/// find and replace rules.
/// </summary>
/// <remarks>
/// Rules are executed sequentially in their configured order.
/// Each rule is responsible for evaluating its conditions,
/// applying its replacements and executing its child rules.
/// </remarks>
public sealed class ReplaceSpecialProcessor
{
    private readonly List<IRule> _rules = new();

    /// <summary>
    /// Gets the number of configured top-level rules.
    /// </summary>
    public int NoOfRules => _rules.Count;

    /// <summary>
    /// Gets a value indicating whether any top-level rules
    /// are configured.
    /// </summary>
    public bool HasRules => _rules.Count > 0;

    /// <summary>
    /// Loads the supplied advanced replacement rules,
    /// replacing any previously configured rules.
    /// </summary>
    /// <param name="rules">
    /// The rules to load in their configured execution order.
    /// </param>
    public void LoadRules(IEnumerable<IRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        List<IRule> clonedRules = rules
            .Select(CloneRule)
            .ToList();

        _rules.Clear();
        _rules.AddRange(clonedRules);
    }

    /// <summary>
    /// Gets an independent copy of the configured rules,
    /// including their child-rule hierarchies.
    /// </summary>
    /// <returns>
    /// The configured rules in their execution order.
    /// </returns>
    public List<IRule> GetRules()
    {
        return _rules
            .Select(CloneRule)
            .ToList();
    }

    /// <summary>
    /// Removes all configured advanced replacement rules.
    /// </summary>
    public void Clear()
    {
        _rules.Clear();
    }

    /// <summary>
    /// Applies all configured top-level rules sequentially
    /// to the supplied article text.
    /// </summary>
    /// <param name="text">
    /// The article text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed article text, or the original text
    /// when no applicable rules are configured.
    /// </returns>
    public string ApplyRules(
        string text,
        string title)
    {
        foreach (IRule rule in _rules)
        {
            text = rule.Apply(text, title);
        }

        return text;
    }

    /// <summary>
    /// Creates an independent copy of a rule and its
    /// complete child-rule hierarchy.
    /// </summary>
    /// <param name="rule">
    /// The rule to clone.
    /// </param>
    /// <returns>
    /// An independent copy of the supplied rule and
    /// its descendants.
    /// </returns>
    private static IRule CloneRule(IRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        IRule clone = (IRule)rule.Clone();

        clone.Children = rule.Children?
            .Select(CloneRule)
            .ToList();

        return clone;
    }
}