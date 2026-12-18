using NUnit.Framework;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Twain.Core.ReplaceSpecial;

namespace Twain.Tests.ReplaceSpecial;

/// <summary>
/// Tests the execution behavior of standard replacement rules.
/// </summary>
[TestFixture]
public class RuleTests
{
    /// <summary>
    /// Verifies that literal replacement rules replace matching text.
    /// </summary>
    [TestCase("old text", "new text")]
    [TestCase("old old old", "new new new")]
    [TestCase("Before old after", "Before new after")]
    [TestCase("Unchanged text", "Unchanged text")]
    [TestCase("OLD text", "OLD text")]
    [TestCase("", "")]
    public void Apply_LiteralReplacement_ProducesExpectedText(
        string input,
        string expected)
    {
        Rule rule = CreateRule();

        Assert.That(
            ApplyRule(rule, input),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that literal replacement expressions do not
    /// interpret regular expression metacharacters.
    /// </summary>
    [Test]
    public void Apply_LiteralMetacharacters_MatchesLiteralText()
    {
        Rule rule = CreateRule(
            "a.b",
            "replacement");

        Assert.That(
            ApplyRule(rule, "a.b axb"),
            Is.EqualTo("replacement axb"));
    }

    /// <summary>
    /// Verifies that case-insensitive replacements match
    /// differently capitalized text.
    /// </summary>
    [Test]
    public void Apply_IgnoreCase_ReplacesMatchingText()
    {
        Rule rule = CreateRule();

        rule.regexOptions_ =
            RegexOptions.IgnoreCase;

        Assert.That(
            ApplyRule(rule, "old Old OLD"),
            Is.EqualTo("new new new"));
    }

    /// <summary>
    /// Verifies that regular expression replacements support
    /// capture groups.
    /// </summary>
    [Test]
    public void Apply_RegularExpression_SupportsCaptureGroups()
    {
        Rule rule = CreateRule(
            @"(\w+)-(\d+)",
            "$2:$1");

        rule.regex_ = true;

        Assert.That(
            ApplyRule(rule, "Example-123"),
            Is.EqualTo("123:Example"));
    }

    /// <summary>
    /// Verifies that an empty replacement removes matching text.
    /// </summary>
    [Test]
    public void Apply_EmptyReplacement_RemovesMatchingText()
    {
        Rule rule = CreateRule(
            "old",
            string.Empty);

        Assert.That(
            ApplyRule(rule, "old text"),
            Is.EqualTo(" text"));
    }

    /// <summary>
    /// Verifies that an empty find expression does not
    /// modify article text.
    /// </summary>
    [Test]
    public void Apply_EmptyFind_PreservesText()
    {
        Rule rule = CreateRule(
            string.Empty,
            "replacement");

        Assert.That(
            ApplyRule(rule, "Example text"),
            Is.EqualTo("Example text"));
    }

    /// <summary>
    /// Verifies that disabled rules do not modify article text.
    /// </summary>
    [Test]
    public void Apply_DisabledRule_PreservesText()
    {
        Rule rule = CreateRule();

        rule.enabled_ = false;

        Assert.That(
            ApplyRule(rule, "old text"),
            Is.EqualTo("old text"));
    }

    /// <summary>
    /// Verifies that escaped newline sequences are converted
    /// into actual newline characters.
    /// </summary>
    [TestCase(@"first\nsecond", "first\nsecond")]
    [TestCase(@"first\r\nsecond", "first\r\nsecond")]
    public void Apply_EscapedNewlines_ProducesNewlines(
        string replacement,
        string expected)
    {
        Rule rule = CreateRule(
            "old",
            replacement);

        Assert.That(
            ApplyRule(rule, "old"),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that literal contains conditions determine
    /// whether a replacement executes.
    /// </summary>
    [TestCase("required old", "required new")]
    [TestCase("old text", "old text")]
    [TestCase("REQUIRED old", "REQUIRED old")]
    public void Apply_ContainsCondition_ControlsExecution(
        string input,
        string expected)
    {
        Rule rule = CreateRule();

        rule.ifContains_ = "required";

        Assert.That(
            ApplyRule(rule, input),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that literal not-contains conditions prevent
    /// replacement when prohibited text is present.
    /// </summary>
    [TestCase("blocked old", "blocked old")]
    [TestCase("allowed old", "allowed new")]
    public void Apply_NotContainsCondition_ControlsExecution(
        string input,
        string expected)
    {
        Rule rule = CreateRule();

        rule.ifNotContains_ = "blocked";

        Assert.That(
            ApplyRule(rule, input),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that both configured conditions must be satisfied.
    /// </summary>
    [TestCase("required old", "required new")]
    [TestCase("required blocked old", "required blocked old")]
    [TestCase("old", "old")]
    public void Apply_CombinedConditions_RequireBothConditions(
        string input,
        string expected)
    {
        Rule rule = CreateRule();

        rule.ifContains_ = "required";
        rule.ifNotContains_ = "blocked";

        Assert.That(
            ApplyRule(rule, input),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that condition matching can be case-insensitive.
    /// </summary>
    [Test]
    public void Apply_IgnoreCaseCondition_ControlsExecution()
    {
        Rule rule = CreateRule();

        rule.ifContains_ = "required";

        rule.ifRegexOptions_ =
            RegexOptions.IgnoreCase;

        Assert.That(
            ApplyRule(rule, "REQUIRED old"),
            Is.EqualTo("REQUIRED new"));
    }

    /// <summary>
    /// Verifies that contains conditions support regular expressions.
    /// </summary>
    [TestCase("123 old", "123 new")]
    [TestCase("Example old", "Example old")]
    public void Apply_RegexContainsCondition_ControlsExecution(
        string input,
        string expected)
    {
        Rule rule = CreateRule();

        rule.ifContains_ = @"\d+";
        rule.ifIsRegex_ = true;

        Assert.That(
            ApplyRule(rule, input),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that not-contains conditions support regular
    /// expressions.
    /// </summary>
    [TestCase("123 old", "123 old")]
    [TestCase("Example old", "Example new")]
    public void Apply_RegexNotContainsCondition_ControlsExecution(
        string input,
        string expected)
    {
        Rule rule = CreateRule();

        rule.ifNotContains_ = @"\d+";
        rule.ifIsRegex_ = true;

        Assert.That(
            ApplyRule(rule, input),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that rules execute the configured number of times.
    /// </summary>
    [TestCase(0, "a")]
    [TestCase(1, "ab")]
    [TestCase(2, "abb")]
    [TestCase(3, "abbb")]
    public void Apply_ReplacementCount_ControlsExecution(
        int count,
        string expected)
    {
        Rule rule = CreateRule(
            "a",
            "ab");

        rule.numoftimes_ = count;

        Assert.That(
            ApplyRule(rule, "a"),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that negative replacement counts do not
    /// execute the rule.
    /// </summary>
    [Test]
    public void Apply_NegativeReplacementCount_PreservesText()
    {
        Rule rule = CreateRule();

        rule.numoftimes_ = -1;

        Assert.That(
            ApplyRule(rule, "old"),
            Is.EqualTo("old"));
    }

    /// <summary>
    /// Verifies that replacement execution is limited to
    /// one hundred iterations.
    /// </summary>
    [Test]
    public void Apply_ExcessiveReplacementCount_IsLimited()
    {
        Rule rule = CreateRule(
            "a",
            "ab");

        rule.numoftimes_ = 150;

        Assert.That(
            ApplyRule(rule, "a"),
            Is.EqualTo("a" + new string('b', 100)));
    }

    /// <summary>
    /// Verifies that conditions are evaluated again during
    /// repeated execution.
    /// </summary>
    [Test]
    public void Apply_RepeatedExecution_ReevaluatesConditions()
    {
        Rule rule = CreateRule(
            "a",
            "ab");

        rule.ifNotContains_ = "b";
        rule.numoftimes_ = 3;

        Assert.That(
            ApplyRule(rule, "a"),
            Is.EqualTo("ab"));
    }

    /// <summary>
    /// Verifies that child rules execute after their parent.
    /// </summary>
    [Test]
    public void Apply_ChildRule_ExecutesAfterParent()
    {
        Rule parent = CreateRule();

        Rule child = CreateRule(
            "new",
            "final");

        Assert.That(
            ApplyRule(parent, "old", child),
            Is.EqualTo("final"));
    }

    /// <summary>
    /// Verifies that disabled parent rules prevent child execution.
    /// </summary>
    [Test]
    public void Apply_DisabledParent_DoesNotExecuteChild()
    {
        Rule parent = CreateRule();

        parent.enabled_ = false;

        Rule child = CreateRule(
            "old",
            "final");

        Assert.That(
            ApplyRule(parent, "old", child),
            Is.EqualTo("old"));
    }

    /// <summary>
    /// Verifies that failed parent conditions prevent
    /// child execution.
    /// </summary>
    [Test]
    public void Apply_FailedParentCondition_DoesNotExecuteChild()
    {
        Rule parent = CreateRule();

        parent.ifContains_ = "required";

        Rule child = CreateRule(
            "old",
            "final");

        Assert.That(
            ApplyRule(parent, "old", child),
            Is.EqualTo("old"));
    }

    /// <summary>
    /// Verifies that sibling child rules execute in their
    /// configured order.
    /// </summary>
    [Test]
    public void Apply_MultipleChildren_PreservesExecutionOrder()
    {
        Rule parent = CreateRule();

        Rule firstChild = CreateRule(
            "new",
            "intermediate");

        Rule secondChild = CreateRule(
            "intermediate",
            "final");

        Assert.That(
            ApplyRule(
                parent,
                "old",
                firstChild,
                secondChild),
            Is.EqualTo("final"));
    }

    /// <summary>
    /// Verifies that child rules can execute when the parent
    /// has no replacement expression.
    /// </summary>
    [Test]
    public void Apply_EmptyParentFind_StillExecutesChild()
    {
        Rule parent = CreateRule(
            string.Empty,
            string.Empty);

        Rule child = CreateRule(
            "old",
            "final");

        Assert.That(
            ApplyRule(parent, "old", child),
            Is.EqualTo("final"));
    }

    /// <summary>
    /// Verifies that template-scoped rules only replace text
    /// inside template invocations.
    /// </summary>
    [TestCase(
        "old {{Example|old}} old",
        "old {{Example|new}} old")]
    [TestCase(
        "{{First|old}} {{Second|old}}",
        "{{First|new}} {{Second|new}}")]
    [TestCase(
        "old text",
        "old text")]
    public void Apply_InsideTemplate_RestrictsReplacement(
        string input,
        string expected)
    {
        Rule rule = CreateRule();

        rule.ruletype_ =
            Rule.T.InsideTemplate;

        Assert.That(
            ApplyRule(rule, input),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that template-scoped conditions are evaluated
    /// against individual template invocations.
    /// </summary>
    [Test]
    public void Apply_InsideTemplate_EvaluatesTemplateConditions()
    {
        Rule rule = CreateRule();

        rule.ruletype_ =
            Rule.T.InsideTemplate;

        rule.ifContains_ = "required";

        const string input =
            "{{First|required|old}} {{Second|old}}";

        const string expected =
            "{{First|required|new}} {{Second|old}}";

        Assert.That(
            ApplyRule(rule, input),
            Is.EqualTo(expected));
    }

    /// <summary>
    /// Creates a standard replacement rule with the specified
    /// find and replacement expressions.
    /// </summary>
    private static Rule CreateRule(
        string find = "old",
        string replacement = "new")
    {
        return new Rule
        {
            enabled_ = true,
            ruletype_ = Rule.T.OnWholePage,
            replace_ = find,
            with_ = replacement,
            regex_ = false,
            regexOptions_ = RegexOptions.None,
            ifContains_ = string.Empty,
            ifNotContains_ = string.Empty,
            ifIsRegex_ = false,
            ifRegexOptions_ = RegexOptions.None,
            numoftimes_ = 1
        };
    }

    /// <summary>
    /// Executes a replacement rule using both the legacy and
    /// UI-independent execution paths and verifies that their
    /// results are identical.
    /// </summary>
    /// <param name="rule">
    /// The parent rule to execute.
    /// </param>
    /// <param name="text">
    /// The article text to process.
    /// </param>
    /// <param name="children">
    /// Optional child rules to execute after the parent rule.
    /// </param>
    /// <returns>
    /// The processed article text.
    /// </returns>
    private static string ApplyRule(
        Rule rule,
        string text,
        params IRule[] children)
    {
        rule.Children = new List<IRule>(children);

        TreeNode node = CreateRuleNode(rule);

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
    /// Creates a legacy tree-node hierarchy from the supplied
    /// rule and its descendants.
    /// </summary>
    /// <param name="rule">
    /// The rule represented by the tree node.
    /// </param>
    /// <returns>
    /// A tree node containing the rule and its descendants.
    /// </returns>
    private static TreeNode CreateRuleNode(IRule rule)
    {
        TreeNode node = new()
        {
            Tag = rule
        };

        if (rule.Children != null)
        {
            foreach (IRule child in rule.Children)
            {
                node.Nodes.Add(CreateRuleNode(child));
            }
        }

        return node;
    }

    /// <summary>
    /// Verifies that UI-independent execution supports rules
    /// without an initialized child-rule collection.
    /// </summary>
    [Test]
    public void Apply_NullChildren_ReplacesMatchingText()
    {
        Rule rule = CreateRule("old", "new");

        rule.Children = null;

        Assert.That(
            rule.Apply("old text", "Example"),
            Is.EqualTo("new text"));
    }

    /// <summary>
    /// Verifies that a standard rule can execute an in-template
    /// child rule after applying its own replacement.
    /// </summary>
    [Test]
    public void Apply_InTemplateChild_ExecutesAfterParent()
    {
        Rule parent = CreateRule("old", "new");

        InTemplateRule child = new()
        {
            TemplateNames_ = ["Example"],
            DoReplace_ = true,
            ReplaceWith_ = "Replacement"
        };

        string result = ApplyRule(
            parent,
            "{{Example|name=old}} old",
            child);

        Assert.That(
            result,
            Is.EqualTo("{{Replacement|name=new}} new"));
    }

    /// <summary>
    /// Verifies that all three rule types execute correctly
    /// within a nested rule hierarchy.
    /// </summary>
    [Test]
    public void Apply_MixedNestedRules_PreservesExecutionOrder()
    {
        Rule parent = CreateRule("old", "new");

        TemplateParamRule parameterRule = new()
        {
            ParamName = "name",
            NewParamName = "label"
        };

        InTemplateRule templateRule = new()
        {
            TemplateNames_ = ["Example"],
            DoReplace_ = true,
            ReplaceWith_ = "Replacement",
            Children = [parameterRule]
        };

        string result = ApplyRule(
            parent,
            "{{Example|name=old}} {{Other|name=old}}",
            templateRule);

        Assert.That(
            result,
            Is.EqualTo(
                "{{Replacement|label=new}} {{Other|name=new}}"));
    }

    /// <summary>
    /// Verifies that a standard rule can execute as a descendant
    /// of a template parameter rule within a matching template.
    /// </summary>
    [Test]
    public void Apply_StandardRuleAsDescendant_ProcessesMatchingTemplate()
    {
        Rule parent = CreateRule(string.Empty, string.Empty);

        Rule valueRule = CreateRule("old", "new");

        TemplateParamRule parameterRule = new()
        {
            ParamName = "name",
            NewParamName = "label",
            Children = [valueRule]
        };

        InTemplateRule templateRule = new()
        {
            TemplateNames_ = ["Example"],
            DoReplace_ = false,
            Children = [parameterRule]
        };

        string result = ApplyRule(
            parent,
            "{{Example|name=old}} {{Other|name=old}}",
            templateRule);

        Assert.That(
            result,
            Is.EqualTo(
                "{{Example|label=new}} {{Other|name=old}}"));
    }
}