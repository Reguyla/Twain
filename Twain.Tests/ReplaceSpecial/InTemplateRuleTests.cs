using NUnit.Framework;
using System.Windows.Forms;
using Twain.Core.ReplaceSpecial;

namespace Twain.Tests.ReplaceSpecial;

/// <summary>
/// Tests the behavior of in-template replacement rules.
/// </summary>
[TestFixture]
public class InTemplateRuleTests
{


    /// <summary>
    /// Verifies that cloning a rule preserves its configuration.
    /// </summary>
    [Test]
    public void Clone_PreservesRuleConfiguration()
    {
        InTemplateRule original = new()
        {
            Name = "Example rule",
            enabled_ = false,
            DoReplace_ = true,
            ReplaceWith_ = "Replacement",
            TemplateNames_ =
            [
                "Example",
                "Example alias"
            ]
        };

        InTemplateRule clone =
            (InTemplateRule)original.Clone();

        Assert.Multiple(() =>
        {
            Assert.That(
                clone,
                Is.Not.SameAs(original));

            Assert.That(
                clone.Name,
                Is.EqualTo(original.Name));

            Assert.That(
                clone.enabled_,
                Is.EqualTo(original.enabled_));

            Assert.That(
                clone.DoReplace_,
                Is.EqualTo(original.DoReplace_));

            Assert.That(
                clone.ReplaceWith_,
                Is.EqualTo(original.ReplaceWith_));

            Assert.That(
                clone.TemplateNames_,
                Is.EqualTo(original.TemplateNames_));
        });
    }

    /// <summary>
    /// Verifies that cloned rules have independent template-name
    /// collections.
    /// </summary>
    [Test]
    public void Clone_CreatesIndependentTemplateNames()
    {
        InTemplateRule original = new()
        {
            TemplateNames_ =
            [
                "Example",
                "Example alias"
            ]
        };

        InTemplateRule clone =
            (InTemplateRule)original.Clone();

        Assert.That(
            clone.TemplateNames_,
            Is.Not.SameAs(original.TemplateNames_));

        clone.TemplateNames_.Remove("Example");
        clone.TemplateNames_.Add("New alias");

        Assert.Multiple(() =>
        {
            Assert.That(
                original.TemplateNames_,
                Is.EqualTo(new[]
                {
                    "Example",
                    "Example alias"
                }));

            Assert.That(
                clone.TemplateNames_,
                Is.EqualTo(new[]
                {
                    "Example alias",
                    "New alias"
                }));
        });
    }

    /// <summary>
    /// Verifies that cloning an empty template-name collection
    /// creates an independent collection.
    /// </summary>
    [Test]
    public void Clone_EmptyTemplateNames_CreatesIndependentCollection()
    {
        InTemplateRule original = new();

        InTemplateRule clone =
            (InTemplateRule)original.Clone();

        clone.TemplateNames_.Add("Example");

        Assert.Multiple(() =>
        {
            Assert.That(
                original.TemplateNames_,
                Is.Empty);

            Assert.That(
                clone.TemplateNames_,
                Is.EqualTo(new[] { "Example" }));
        });
    }

    /// <summary>
    /// Verifies that nonmatching templates and ordinary article
    /// text remain unchanged.
    /// </summary>
    [TestCase("{{Other|name=value}}")]
    [TestCase("{{ExampleExtended|name=value}}")]
    [TestCase("Ordinary article text")]
    [TestCase("")]
    public void Apply_NoMatchingTemplates_PreservesText(
        string input)
    {
        InTemplateRule rule = CreateRule();

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that all configured template aliases are processed.
    /// </summary>
    [Test]
    public void Apply_MultipleAliases_RenamesMatchingTemplates()
    {
        InTemplateRule rule = CreateRule();

        rule.TemplateNames_.Add("Alias");

        const string input =
            "{{Example|a=1}} {{Alias|a=2}} {{Other|a=3}}";

        const string expected =
            "{{Replacement|a=1}} {{Replacement|a=2}} {{Other|a=3}}";

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that a disabled rule does not modify matching templates.
    /// </summary>
    [Test]
    public void Apply_DisabledRule_PreservesText()
    {
        InTemplateRule rule = CreateRule();

        rule.enabled_ = false;

        const string input = "{{Example|name=value}}";

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that templates are not renamed when template
    /// replacement is disabled.
    /// </summary>
    [Test]
    public void Apply_ReplacementDisabled_PreservesTemplateName()
    {
        InTemplateRule rule = CreateRule();

        rule.DoReplace_ = false;

        const string input = "{{Example|name=value}}";

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that an empty replacement name does not remove
    /// the existing template name.
    /// </summary>
    [Test]
    public void Apply_EmptyReplacement_PreservesTemplateName()
    {
        InTemplateRule rule = CreateRule();

        rule.ReplaceWith_ = string.Empty;

        const string input = "{{Example|name=value}}";

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that a rule without configured template names
    /// does not modify article text.
    /// </summary>
    [Test]
    public void Apply_NoTemplateNames_PreservesText()
    {
        InTemplateRule rule = CreateRule();

        rule.TemplateNames_.Clear();

        const string input = "{{Example|name=value}}";

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that child rules operate only within matching
    /// template invocations.
    /// </summary>
    [Test]
    public void Apply_ChildRule_ProcessesOnlyMatchingTemplates()
    {
        InTemplateRule parent = CreateRule();

        parent.DoReplace_ = false;

        TemplateParamRule child = new()
        {
            ParamName = "old",
            NewParamName = "new"
        };

        const string input =
            "{{Example|old=one}} {{Other|old=two}}";

        const string expected =
            "{{Example|new=one}} {{Other|old=two}}";

        string result = ApplyRule(parent, input, child);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that child rules and template renaming can be
    /// performed during the same operation.
    /// </summary>
    [Test]
    public void Apply_ChildRuleAndTemplateRename_ProcessesBoth()
    {
        InTemplateRule parent = CreateRule();

        TemplateParamRule child = new()
        {
            ParamName = "old",
            NewParamName = "new"
        };

        const string input =
            "{{Example|old=value}}";

        const string expected =
            "{{Replacement|new=value}}";

        string result = ApplyRule(parent, input, child);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that disabling a parent rule also prevents
    /// its child rules from executing.
    /// </summary>
    [Test]
    public void Apply_DisabledParent_DoesNotExecuteChild()
    {
        InTemplateRule parent = CreateRule();

        parent.enabled_ = false;

        TemplateParamRule child = new()
        {
            ParamName = "old",
            NewParamName = "new"
        };

        const string input =
            "{{Example|old=value}}";

        string result = ApplyRule(parent, input, child);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that multiple child rules execute in their
    /// configured order.
    /// </summary>
    [Test]
    public void Apply_MultipleChildren_PreservesExecutionOrder()
    {
        InTemplateRule parent = CreateRule();

        TemplateParamRule firstChild = new()
        {
            ParamName = "old",
            NewParamName = "intermediate"
        };

        TemplateParamRule secondChild = new()
        {
            ParamName = "intermediate",
            NewParamName = "final"
        };

        const string input =
            "{{Example|old=value}}";

        const string expected =
            "{{Replacement|final=value}}";

        string result = ApplyRule(
            parent,
            input,
            firstChild,
            secondChild);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that a nonmatching parent template prevents
    /// its child rules from executing.
    /// </summary>
    [Test]
    public void Apply_NonmatchingTemplate_DoesNotExecuteChild()
    {
        InTemplateRule parent = CreateRule();

        TemplateParamRule child = new()
        {
            ParamName = "old",
            NewParamName = "new"
        };

        const string input =
            "{{Other|old=value}}";

        string result = ApplyRule(parent, input, child);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Creates an in-template rule with standard test configuration.
    /// </summary>
    /// <returns>
    /// A configured in-template replacement rule.
    /// </returns>
    private static InTemplateRule CreateRule()
    {
        return new InTemplateRule
        {
            TemplateNames_ = ["Example"],
            DoReplace_ = true,
            ReplaceWith_ = "Replacement"
        };
    }

    /// <summary>
    /// Executes an in-template rule using both the legacy
    /// and UI-independent execution paths and verifies that
    /// their results are identical.
    /// </summary>
    /// <param name="rule">
    /// The parent rule to execute.
    /// </param>
    /// <param name="text">
    /// The article text to process.
    /// </param>
    /// <param name="children">
    /// Optional child rules to execute within matching templates.
    /// </param>
    /// <returns>
    /// The processed article text.
    /// </returns>
    private static string ApplyRule(
        InTemplateRule rule,
        string text,
        params IRule[] children)
    {
        rule.Children = new List<IRule>(children);

        TreeNode node = new()
        {
            Tag = rule
        };

        foreach (IRule child in children)
        {
            node.Nodes.Add(
                new TreeNode
                {
                    Tag = child
                });
        }

        string legacyResult =
            rule.Apply(node, text, "Example");

        string independentResult =
            rule.Apply(text, "Example");

        Assert.That(
            independentResult,
            Is.EqualTo(legacyResult),
            "UI-independent execution differs from legacy execution.");

        return independentResult;
    }

    /// <summary>
    /// Verifies that matching templates are renamed while preserving
    /// their parameters and surrounding article text.
    /// </summary>
    [TestCase(
        "{{Example}}",
        "{{Replacement}}")]
    [TestCase(
        "{{Example|name=value}}",
        "{{Replacement|name=value}}")]
    [TestCase(
        "Before {{Example|name=value}} after",
        "Before {{Replacement|name=value}} after")]
    [TestCase(
        "{{Example|a=1}} {{Example|a=2}}",
        "{{Replacement|a=1}} {{Replacement|a=2}}")]
    [TestCase(
        "{{example|name=value}}",
        "{{Replacement|name=value}}")]
    [TestCase(
        "{{ Example}}",
        "{{ Replacement}}")]
    [TestCase(
        "{{Example }}",
        "{{Replacement }}")]
    [TestCase(
        "{{ Example |name=value}}",
        "{{ Replacement |name=value}}")]
    [TestCase(
        "{{Example\n|name=value}}",
        "{{Replacement\n|name=value}}")]
    [TestCase(
        "{{Example|name={{Nested|value}}}}",
        "{{Replacement|name={{Nested|value}}}}")]
    [TestCase(
        "{{Example}} {{Other}}",
        "{{Replacement}} {{Other}}")]
    public void Apply_RenamesMatchingTemplates(
        string input,
        string expected)
    {
        InTemplateRule rule = CreateRule();

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that UI-independent execution supports rules
    /// without an initialized child-rule collection.
    /// </summary>
    [Test]
    public void Apply_NullChildren_RenamesMatchingTemplate()
    {
        InTemplateRule rule = CreateRule();

        rule.Children = null;

        const string input =
            "{{Example|name=value}}";

        const string expected =
            "{{Replacement|name=value}}";

        Assert.That(
            rule.Apply(input, "Example"),
            Is.EqualTo(expected));
    }
}