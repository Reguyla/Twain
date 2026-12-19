using NUnit.Framework;
using Twain.Core.ReplaceSpecial;

namespace Twain.Tests.ReplaceSpecial;

/// <summary>
/// Tests the execution behavior of template parameter replacement rules.
/// </summary>
[TestFixture]
public class TemplateParamRuleTests
{
    /// <summary>
    /// Verifies that matching template parameters are renamed.
    /// </summary>
    [TestCase(
        "{{Example|old=value}}",
        "{{Example|new=value}}")]
    [TestCase(
        "{{Example| old = value}}",
        "{{Example| new = value}}")]
    [TestCase(
        "{{Example|old=value|other=test}}",
        "{{Example|new=value|other=test}}")]
    [TestCase(
        "{{Example|old=first|old=second}}",
        "{{Example|new=first|new=second}}")]
    public void Apply_RenamesMatchingParameters(
        string input,
        string expected)
    {
        TemplateParamRule rule = CreateRule();

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that nonmatching parameters remain unchanged.
    /// </summary>
    [TestCase("{{Example|other=value}}")]
    [TestCase("{{Example|older=value}}")]
    [TestCase("{{Example|OLD=value}}")]
    [TestCase("Ordinary article text")]
    [TestCase("")]
    public void Apply_NoMatchingParameters_PreservesText(
        string input)
    {
        TemplateParamRule rule = CreateRule();

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that disabled rules do not modify text.
    /// </summary>
    [Test]
    public void Apply_DisabledRule_PreservesText()
    {
        TemplateParamRule rule = CreateRule();

        rule.enabled_ = false;

        const string input = "{{Example|old=value}}";

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that matching parameters in multiple templates
    /// are renamed.
    /// </summary>
    [Test]
    public void Apply_MultipleTemplates_RenamesMatchingParameters()
    {
        TemplateParamRule rule = CreateRule();

        const string input =
            "{{First|old=one}} {{Second|old=two}}";

        const string expected =
            "{{First|new=one}} {{Second|new=two}}";

        string result = ApplyRule(rule, input);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that child rules execute after their parent.
    /// </summary>
    [Test]
    public void Apply_ChildRule_ExecutesAfterParent()
    {
        TemplateParamRule parent = CreateRule();

        TemplateParamRule child = new()
        {
            ParamName = "new",
            NewParamName = "final"
        };

        parent.Children = [child];

        string result = parent.Apply(
            "{{Example|old=value}}",
            "Example");

        Assert.That(
            result,
            Is.EqualTo("{{Example|final=value}}"));
    }

    /// <summary>
    /// Verifies that child rules do not execute when their
    /// parent rule is disabled.
    /// </summary>
    [Test]
    public void Apply_DisabledParent_DoesNotExecuteChild()
    {
        TemplateParamRule parent = CreateRule();

        parent.enabled_ = false;

        TemplateParamRule child = new()
        {
            ParamName = "other",
            NewParamName = "changed"
        };

        parent.Children = [child];

        const string input =
            "{{Example|old=value|other=test}}";

        string result = parent.Apply(
            input,
            "Example");

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that sibling child rules execute in their
    /// configured order.
    /// </summary>
    [Test]
    public void Apply_MultipleChildren_PreservesExecutionOrder()
    {
        TemplateParamRule parent = CreateRule();

        TemplateParamRule firstChild = new()
        {
            ParamName = "new",
            NewParamName = "intermediate"
        };

        TemplateParamRule secondChild = new()
        {
            ParamName = "intermediate",
            NewParamName = "final"
        };

        parent.Children =
        [
            firstChild,
        secondChild
        ];

        string result = parent.Apply(
            "{{Example|old=value}}",
            "Example");

        Assert.That(
            result,
            Is.EqualTo("{{Example|final=value}}"));
    }

    /// <summary>
    /// Creates a template parameter rule with standard
    /// test configuration.
    /// </summary>
    private static TemplateParamRule CreateRule()
    {
        return new TemplateParamRule
        {
            ParamName = "old",
            NewParamName = "new"
        };
    }

    /// <summary>
    /// Executes a template parameter rule independently
    /// of the user interface.
    /// </summary>
    /// <param name="rule">
    /// The rule to execute.
    /// </param>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <returns>
    /// The processed text.
    /// </returns>
    private static string ApplyRule(
        TemplateParamRule rule,
        string text)
    {
        return rule.Apply(text, "Example");
    }

    /// <summary>
    /// Verifies that UI-independent execution preserves
    /// child-rule execution order.
    /// </summary>
    [Test]
    public void Apply_IndependentExecution_PreservesChildOrder()
    {
        TemplateParamRule parent = new()
        {
            ParamName = "old",
            NewParamName = "new"
        };

        TemplateParamRule firstChild = new()
        {
            ParamName = "new",
            NewParamName = "intermediate"
        };

        TemplateParamRule secondChild = new()
        {
            ParamName = "intermediate",
            NewParamName = "final"
        };

        parent.Children =
        [
            firstChild,
        secondChild
        ];

        const string input = "{{Example|old=value}}";
        const string expected = "{{Example|final=value}}";

        string result = parent.Apply(input, "Example");

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that UI-independent execution does not execute
    /// children of a disabled parent rule.
    /// </summary>
    [Test]
    public void Apply_IndependentExecution_DisabledParentSkipsChildren()
    {
        TemplateParamRule parent = new()
        {
            enabled_ = false,
            ParamName = "old",
            NewParamName = "new"
        };

        TemplateParamRule child = new()
        {
            ParamName = "old",
            NewParamName = "final"
        };

        parent.Children = [child];

        const string input = "{{Example|old=value}}";

        string result = parent.Apply(input, "Example");

        Assert.That(result, Is.EqualTo(input));
    }

    /// <summary>
    /// Verifies that UI-independent execution supports
    /// multiple levels of nested child rules.
    /// </summary>
    [Test]
    public void Apply_IndependentExecution_ProcessesNestedChildren()
    {
        TemplateParamRule parent = new()
        {
            ParamName = "old",
            NewParamName = "new"
        };

        TemplateParamRule child = new()
        {
            ParamName = "new",
            NewParamName = "intermediate"
        };

        TemplateParamRule grandchild = new()
        {
            ParamName = "intermediate",
            NewParamName = "final"
        };

        parent.Children = [child];
        child.Children = [grandchild];

        const string input = "{{Example|old=value}}";
        const string expected = "{{Example|final=value}}";

        string result = parent.Apply(input, "Example");

        Assert.That(result, Is.EqualTo(expected));
    }
}