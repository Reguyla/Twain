using NUnit.Framework;
using Twain.Core.Alerts;

namespace Twain.Tests.Alerts;

[TestFixture]
public class ArticleAlertDefinitionTests
{
    [Test]
    public void AlertDefinitions_ContainsEveryAlertId()
    {
        ArticleAlertId[] expectedIds =
            Enum.GetValues<ArticleAlertId>();

        Assert.That(
            ArticleAlertHelper.AlertDefinitions.Keys,
            Is.EquivalentTo(expectedIds));
    }

    [Test]
    public void AlertDefinitions_KeysMatchDefinitionIds()
    {
        foreach (var entry in ArticleAlertHelper.AlertDefinitions)
        {
            Assert.That(
                entry.Value.Id,
                Is.EqualTo(entry.Key));
        }
    }

    [Test]
    public void AlertDefinitions_AllHaveDescriptions()
    {
        foreach (var definition in
                 ArticleAlertHelper.AlertDefinitions.Values)
        {
            Assert.That(
                string.IsNullOrWhiteSpace(definition.Description),
                Is.False,
                $"Missing description for {definition.Id}");
        }
    }

    [Test]
    public void AlertDefinitions_AllHaveValidSeverity()
    {
        foreach (var definition in
                 ArticleAlertHelper.AlertDefinitions.Values)
        {
            Assert.That(
                Enum.IsDefined(definition.Severity),
                Is.True,
                $"Invalid severity for {definition.Id}");
        }
    }

    [Test]
    public void AlertDescriptions_MatchesAlertDefinitions()
    {
        Assert.That(
            ArticleAlertHelper.AlertDescriptions.Keys,
            Is.EquivalentTo(
                ArticleAlertHelper.AlertDefinitions.Keys));

        foreach (var definition in
                 ArticleAlertHelper.AlertDefinitions.Values)
        {
            Assert.That(
                ArticleAlertHelper.AlertDescriptions[definition.Id],
                Is.EqualTo(definition.Description));
        }
    }

    [TestCase(ArticleAlertId.UnbalancedBrackets,
        ArticleAlertSeverity.Error)]
    [TestCase(ArticleAlertId.UnclosedTags,
        ArticleAlertSeverity.Error)]
    [TestCase(ArticleAlertId.TargetlessLinks,
        ArticleAlertSeverity.Error)]
    [TestCase(ArticleAlertId.DoublePipeLinks,
        ArticleAlertSeverity.Error)]
    [TestCase(ArticleAlertId.AmbiguousCitationDates,
        ArticleAlertSeverity.Warning)]
    [TestCase(ArticleAlertId.DeadLinks,
        ArticleAlertSeverity.Warning)]
    [TestCase(ArticleAlertId.DuplicateBannerShellParameters,
        ArticleAlertSeverity.Warning)]
    [TestCase(ArticleAlertId.ReferenceAfterReferences,
        ArticleAlertSeverity.Warning)]
    [TestCase(ArticleAlertId.InvalidCitationParameters,
        ArticleAlertSeverity.Warning)]
    [TestCase(ArticleAlertId.MultipleDefaultSort,
        ArticleAlertSeverity.Warning)]
    [TestCase(ArticleAlertId.UnknownMultipleIssuesParameters,
        ArticleAlertSeverity.Warning)]
    [TestCase(ArticleAlertId.UnknownWikiProjectBannerShellParameters,
        ArticleAlertSeverity.Warning)]
    [TestCase(ArticleAlertId.DisambiguationPageWithReferences,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.FootnotesTemplateWithManyReferences,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.WikilinkedHeaders,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.LongArticleWithStubTag,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.NoCategory,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.SeeAlsoOutOfPlace,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.StartsWithHeading,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.UnformattedReferences,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.UserSignatureOrUserSpaceLink,
        ArticleAlertSeverity.Information)]
    [TestCase(ArticleAlertId.SicTag,
        ArticleAlertSeverity.Hint)]
    public void AlertDefinitions_HasExpectedSeverity(
        ArticleAlertId alertId,
        ArticleAlertSeverity expectedSeverity)
    {
        Assert.That(
            ArticleAlertHelper.AlertDefinitions[alertId].Severity,
            Is.EqualTo(expectedSeverity));
    }
}