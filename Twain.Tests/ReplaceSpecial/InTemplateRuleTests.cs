using NUnit.Framework;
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
}