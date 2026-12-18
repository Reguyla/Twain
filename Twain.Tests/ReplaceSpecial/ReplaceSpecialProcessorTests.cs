using NUnit.Framework;
using Twain.Core.ReplaceSpecial;

namespace Twain.Tests.ReplaceSpecial;

/// <summary>
/// Tests UI-independent advanced replacement processing,
/// rule ordering and configuration isolation.
/// </summary>
[TestFixture]
public class ReplaceSpecialProcessorTests
{
    /// <summary>
    /// Creates an enabled standard replacement rule.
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
            numoftimes_ = 1
        };
    }

    #region Configuration

    /// <summary>
    /// Verifies that a newly created processor contains no rules.
    /// </summary>
    [Test]
    public void Constructor_InitializesEmptyProcessor()
    {
        ReplaceSpecialProcessor processor = new();

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfRules, Is.Zero);
            Assert.That(processor.HasRules, Is.False);
            Assert.That(processor.GetRules(), Is.Empty);
        });
    }

    /// <summary>
    /// Verifies that loading rules updates the processor's
    /// configuration and availability properties.
    /// </summary>
    [Test]
    public void LoadRules_UpdatesConfiguration()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules(
        [
            CreateRule(),
            CreateRule("first", "second")
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfRules, Is.EqualTo(2));
            Assert.That(processor.HasRules, Is.True);
            Assert.That(processor.GetRules(), Has.Count.EqualTo(2));
        });
    }

    /// <summary>
    /// Verifies that loading a new configuration replaces
    /// the previously configured rules.
    /// </summary>
    [Test]
    public void LoadRules_ReplacesExistingConfiguration()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule("old", "new")]);
        processor.LoadRules([CreateRule("old", "replacement")]);

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfRules, Is.EqualTo(1));

            Assert.That(
                processor.ApplyRules("old", "Example"),
                Is.EqualTo("replacement"));
        });
    }

    /// <summary>
    /// Verifies that loading an empty collection removes
    /// previously configured rules.
    /// </summary>
    [Test]
    public void LoadRules_EmptyCollection_ClearsConfiguration()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule()]);
        processor.LoadRules([]);

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfRules, Is.Zero);
            Assert.That(processor.HasRules, Is.False);
            Assert.That(processor.GetRules(), Is.Empty);
        });
    }

    /// <summary>
    /// Verifies that a null rule collection is rejected.
    /// </summary>
    [Test]
    public void LoadRules_NullCollection_ThrowsArgumentNullException()
    {
        ReplaceSpecialProcessor processor = new();

        Assert.Throws<ArgumentNullException>(
            () => processor.LoadRules(null!));
    }

    /// <summary>
    /// Verifies that a null rule is rejected without losing
    /// the previously loaded configuration.
    /// </summary>
    [Test]
    public void LoadRules_NullRule_PreservesExistingConfiguration()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule()]);

        Assert.Throws<ArgumentNullException>(
            () => processor.LoadRules(
            [
                CreateRule("first", "second"),
                null!
            ]));

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfRules, Is.EqualTo(1));

            Assert.That(
                processor.ApplyRules("old", "Example"),
                Is.EqualTo("new"));
        });
    }

    /// <summary>
    /// Verifies that clearing the processor removes all
    /// configured rules.
    /// </summary>
    [Test]
    public void Clear_RemovesAllRules()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule()]);
        processor.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfRules, Is.Zero);
            Assert.That(processor.HasRules, Is.False);
            Assert.That(processor.GetRules(), Is.Empty);

            Assert.That(
                processor.ApplyRules("old", "Example"),
                Is.EqualTo("old"));
        });
    }

    /// <summary>
    /// Verifies that the rule count includes only top-level
    /// rules and excludes their descendants.
    /// </summary>
    [Test]
    public void NoOfRules_CountsOnlyTopLevelRules()
    {
        ReplaceSpecialProcessor processor = new();

        Rule parent = CreateRule();

        parent.Children =
        [
            CreateRule("new", "intermediate"),
            CreateRule("intermediate", "final")
        ];

        processor.LoadRules([parent]);

        Assert.That(processor.NoOfRules, Is.EqualTo(1));
    }

    /// <summary>
    /// Verifies that disabled rules are still considered
    /// configured rules.
    /// </summary>
    [Test]
    public void HasRules_DisabledRule_ReturnsTrue()
    {
        ReplaceSpecialProcessor processor = new();

        Rule rule = CreateRule();
        rule.enabled_ = false;

        processor.LoadRules([rule]);

        Assert.Multiple(() =>
        {
            Assert.That(processor.HasRules, Is.True);
            Assert.That(processor.NoOfRules, Is.EqualTo(1));
        });
    }

    #endregion

    #region Execution

    /// <summary>
    /// Verifies that processing without configured rules
    /// preserves the supplied text.
    /// </summary>
    [TestCase("")]
    [TestCase("Ordinary article text")]
    [TestCase("{{Example|name=value}}")]
    public void ApplyRules_NoRules_PreservesText(string text)
    {
        ReplaceSpecialProcessor processor = new();

        Assert.That(
            processor.ApplyRules(text, "Example"),
            Is.EqualTo(text));
    }

    /// <summary>
    /// Verifies that a configured standard rule is executed.
    /// </summary>
    [Test]
    public void ApplyRules_SingleRule_ReplacesMatchingText()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule()]);

        Assert.That(
            processor.ApplyRules("old text", "Example"),
            Is.EqualTo("new text"));
    }

    /// <summary>
    /// Verifies that top-level rules execute sequentially
    /// in their configured order.
    /// </summary>
    [Test]
    public void ApplyRules_MultipleRules_PreservesExecutionOrder()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules(
        [
            CreateRule("old", "new"),
            CreateRule("new", "intermediate"),
            CreateRule("intermediate", "final")
        ]);

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("final"));
    }

    /// <summary>
    /// Verifies that reversing the configured rule order
    /// changes the processing result as expected.
    /// </summary>
    [Test]
    public void ApplyRules_ReversedRules_UsesConfiguredOrder()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules(
        [
            CreateRule("new", "final"),
            CreateRule("old", "new")
        ]);

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("new"));
    }

    /// <summary>
    /// Verifies that disabled rules do not modify the text
    /// or prevent subsequent rules from executing.
    /// </summary>
    [Test]
    public void ApplyRules_DisabledRule_ContinuesProcessing()
    {
        ReplaceSpecialProcessor processor = new();

        Rule disabledRule = CreateRule("old", "incorrect");
        disabledRule.enabled_ = false;

        processor.LoadRules(
        [
            disabledRule,
            CreateRule("old", "new")
        ]);

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("new"));
    }

    /// <summary>
    /// Verifies that a rule whose conditions are not satisfied
    /// does not prevent subsequent rules from executing.
    /// </summary>
    [Test]
    public void ApplyRules_FailedCondition_ContinuesProcessing()
    {
        ReplaceSpecialProcessor processor = new();

        Rule conditionalRule = CreateRule("old", "incorrect");
        conditionalRule.ifContains_ = "required";

        processor.LoadRules(
        [
            conditionalRule,
            CreateRule("old", "new")
        ]);

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("new"));
    }

    /// <summary>
    /// Verifies that child rules execute before processing
    /// continues with the next top-level rule.
    /// </summary>
    [Test]
    public void ApplyRules_ChildRules_ExecuteBeforeNextTopLevelRule()
    {
        ReplaceSpecialProcessor processor = new();

        Rule parent = CreateRule("old", "new");

        parent.Children =
        [
            CreateRule("new", "intermediate")
        ];

        processor.LoadRules(
        [
            parent,
            CreateRule("intermediate", "final")
        ]);

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("final"));
    }

    /// <summary>
    /// Verifies that the processor supports all three rule
    /// types as independent top-level rules.
    /// </summary>
    [Test]
    public void ApplyRules_MixedTopLevelRules_ProcessesAllTypes()
    {
        ReplaceSpecialProcessor processor = new();

        InTemplateRule templateRule = new()
        {
            TemplateNames_ = ["Example"],
            DoReplace_ = true,
            ReplaceWith_ = "Replacement"
        };

        TemplateParamRule parameterRule = new()
        {
            ParamName = "name",
            NewParamName = "label"
        };

        processor.LoadRules(
        [
            CreateRule("old", "new"),
            templateRule,
            parameterRule
        ]);

        Assert.That(
            processor.ApplyRules(
                "{{Example|name=old}}",
                "Example"),
            Is.EqualTo("{{Replacement|label=new}}"));
    }

    /// <summary>
    /// Verifies that mixed nested rule hierarchies retain
    /// their execution order and template scope.
    /// </summary>
    [Test]
    public void ApplyRules_MixedHierarchy_PreservesTemplateScope()
    {
        ReplaceSpecialProcessor processor = new();

        Rule parent = CreateRule("old", "new");

        TemplateParamRule parameterRule = new()
        {
            ParamName = "name",
            NewParamName = "label",
            Children =
            [
                CreateRule("new", "final")
            ]
        };

        InTemplateRule templateRule = new()
        {
            TemplateNames_ = ["Example"],
            DoReplace_ = true,
            ReplaceWith_ = "Replacement",
            Children = [parameterRule]
        };

        parent.Children = [templateRule];

        processor.LoadRules([parent]);

        Assert.That(
            processor.ApplyRules(
                "{{Example|name=old}} {{Other|name=old}}",
                "Example"),
            Is.EqualTo(
                "{{Replacement|label=final}} {{Other|name=new}}"));
    }

    /// <summary>
    /// Verifies that configured rules preserve empty input.
    /// </summary>
    [Test]
    public void ApplyRules_EmptyText_PreservesText()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule()]);

        Assert.That(
            processor.ApplyRules(string.Empty, "Example"),
            Is.Empty);
    }

    /// <summary>
    /// Verifies that the same processor can process multiple
    /// articles without changing its rule configuration.
    /// </summary>
    [Test]
    public void ApplyRules_MultipleArticles_RetainsConfiguration()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule()]);

        Assert.Multiple(() =>
        {
            Assert.That(
                processor.ApplyRules("old first", "First"),
                Is.EqualTo("new first"));

            Assert.That(
                processor.ApplyRules("second old", "Second"),
                Is.EqualTo("second new"));

            Assert.That(
                processor.ApplyRules("unchanged", "Third"),
                Is.EqualTo("unchanged"));

            Assert.That(processor.NoOfRules, Is.EqualTo(1));
        });
    }

    #endregion

    #region Configuration Isolation

    /// <summary>
    /// Verifies that modifying a source collection after
    /// loading does not affect the processor.
    /// </summary>
    [Test]
    public void LoadRules_SourceCollectionModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        List<IRule> source = [CreateRule()];

        processor.LoadRules(source);

        source.Clear();
        source.Add(CreateRule("old", "incorrect"));

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfRules, Is.EqualTo(1));

            Assert.That(
                processor.ApplyRules("old", "Example"),
                Is.EqualTo("new"));
        });
    }

    /// <summary>
    /// Verifies that modifying a source rule after loading
    /// does not affect the processor's configuration.
    /// </summary>
    [Test]
    public void LoadRules_SourceRuleModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        Rule source = CreateRule();

        processor.LoadRules([source]);

        source.with_ = "incorrect";
        source.enabled_ = false;

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("new"));
    }

    /// <summary>
    /// Verifies that modifying source child rules does not
    /// affect the processor's rule hierarchy.
    /// </summary>
    [Test]
    public void LoadRules_SourceChildModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        Rule parent = CreateRule("old", "new");
        Rule child = CreateRule("new", "final");

        parent.Children = [child];

        processor.LoadRules([parent]);

        child.with_ = "incorrect";
        parent.Children.Clear();

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("final"));
    }

    /// <summary>
    /// Verifies that deeply nested source rules are cloned
    /// independently of the original configuration.
    /// </summary>
    [Test]
    public void LoadRules_SourceGrandchildModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        Rule parent = CreateRule("old", "new");
        Rule child = CreateRule("new", "intermediate");
        Rule grandchild = CreateRule("intermediate", "final");

        child.Children = [grandchild];
        parent.Children = [child];

        processor.LoadRules([parent]);

        grandchild.with_ = "incorrect";
        child.Children.Clear();

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("final"));
    }

    /// <summary>
    /// Verifies that template-name collections are cloned
    /// independently when loading rules.
    /// </summary>
    [Test]
    public void LoadRules_SourceTemplateNamesModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        InTemplateRule source = new()
        {
            TemplateNames_ = ["Example"],
            DoReplace_ = true,
            ReplaceWith_ = "Replacement"
        };

        processor.LoadRules([source]);

        source.TemplateNames_.Clear();
        source.TemplateNames_.Add("Other");

        Assert.That(
            processor.ApplyRules(
                "{{Example}} {{Other}}",
                "Example"),
            Is.EqualTo("{{Replacement}} {{Other}}"));
    }

    /// <summary>
    /// Verifies that modifying a returned rule collection
    /// does not affect the processor.
    /// </summary>
    [Test]
    public void GetRules_ReturnedCollectionModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule()]);

        List<IRule> returnedRules = processor.GetRules();

        returnedRules.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(processor.NoOfRules, Is.EqualTo(1));
            Assert.That(processor.HasRules, Is.True);
        });
    }

    /// <summary>
    /// Verifies that modifying a returned rule does not
    /// affect the processor's internal configuration.
    /// </summary>
    [Test]
    public void GetRules_ReturnedRuleModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules([CreateRule()]);

        Rule returnedRule = (Rule)processor.GetRules()[0];

        returnedRule.with_ = "incorrect";
        returnedRule.enabled_ = false;

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("new"));
    }

    /// <summary>
    /// Verifies that returned child rules are independent
    /// of the processor's internal rule hierarchy.
    /// </summary>
    [Test]
    public void GetRules_ReturnedChildModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        Rule parent = CreateRule("old", "new");

        parent.Children =
        [
            CreateRule("new", "final")
        ];

        processor.LoadRules([parent]);

        Rule returnedParent = (Rule)processor.GetRules()[0];
        Rule returnedChild = (Rule)returnedParent.Children![0];

        returnedChild.with_ = "incorrect";
        returnedParent.Children.Clear();

        Assert.That(
            processor.ApplyRules("old", "Example"),
            Is.EqualTo("final"));
    }

    /// <summary>
    /// Verifies that returned template-name collections
    /// are independent of the processor's configuration.
    /// </summary>
    [Test]
    public void GetRules_ReturnedTemplateNamesModified_IsIndependent()
    {
        ReplaceSpecialProcessor processor = new();

        InTemplateRule source = new()
        {
            TemplateNames_ = ["Example"],
            DoReplace_ = true,
            ReplaceWith_ = "Replacement"
        };

        processor.LoadRules([source]);

        InTemplateRule returnedRule =
            (InTemplateRule)processor.GetRules()[0];

        returnedRule.TemplateNames_.Clear();
        returnedRule.TemplateNames_.Add("Other");

        Assert.That(
            processor.ApplyRules(
                "{{Example}} {{Other}}",
                "Example"),
            Is.EqualTo("{{Replacement}} {{Other}}"));
    }

    /// <summary>
    /// Verifies that retrieving the configured rules
    /// preserves their original execution order.
    /// </summary>
    [Test]
    public void GetRules_PreservesRuleOrder()
    {
        ReplaceSpecialProcessor processor = new();

        processor.LoadRules(
        [
            CreateRule("first", "second"),
            CreateRule("second", "third"),
            CreateRule("third", "fourth")
        ]);

        List<IRule> rules = processor.GetRules();

        Assert.Multiple(() =>
        {
            Assert.That(
                ((Rule)rules[0]).replace_,
                Is.EqualTo("first"));

            Assert.That(
                ((Rule)rules[1]).replace_,
                Is.EqualTo("second"));

            Assert.That(
                ((Rule)rules[2]).replace_,
                Is.EqualTo("third"));
        });
    }

    /// <summary>
    /// Verifies that null and empty child collections
    /// retain their original configuration structure.
    /// </summary>
    [Test]
    public void GetRules_PreservesChildCollectionStructure()
    {
        ReplaceSpecialProcessor processor = new();

        Rule nullChildren = CreateRule();
        nullChildren.Children = null;

        Rule emptyChildren = CreateRule();
        emptyChildren.Children = [];

        processor.LoadRules([nullChildren, emptyChildren]);

        List<IRule> rules = processor.GetRules();

        Assert.Multiple(() =>
        {
            Assert.That(rules[0].Children, Is.Null);
            Assert.That(rules[1].Children, Is.Not.Null);
            Assert.That(rules[1].Children, Is.Empty);
        });
    }

    #endregion
}