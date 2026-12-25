using NUnit.Framework;
using Twain.Core.Alerts;

namespace Twain.Tests.Alerts;

[TestFixture]
public class ArticleAlertResultTests
{
    [Test]
    public void GetAlertLocations_ReturnsCorrectLocationCollection()
    {
        ArticleAlertResult result = new();

        Assert.Multiple(() =>
        {
            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.UnbalancedBrackets),
                Is.SameAs(result.UnbalancedBrackets));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.TargetlessLinks),
                Is.SameAs(result.TargetlessLinks));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.DoublePipeLinks),
                Is.SameAs(result.DoublePipeLinks));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.DeadLinks),
                Is.SameAs(result.DeadLinks));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.AmbiguousCitationDates),
                Is.SameAs(result.AmbiguousCiteDates));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.InvalidCitationParameters),
                Is.SameAs(result.BadCiteParameters));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.UnclosedTags),
                Is.SameAs(result.UnclosedTags));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.WikilinkedHeaders),
                Is.SameAs(result.WikilinkedHeaders));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.DuplicateBannerShellParameters),
                Is.SameAs(result.DuplicateBannerShellParameters));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.UnknownMultipleIssuesParameters),
                Is.SameAs(
                    result.UnknownMultipleIssuesParameterLocations));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.UnknownWikiProjectBannerShellParameters),
                Is.SameAs(
                    result.UnknownWikiProjectBannerShellParameterLocations));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.SeeAlsoOutOfPlace),
                Is.SameAs(result.OtherErrors));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.UserSignatureOrUserSpaceLink),
                Is.SameAs(result.UserSignatures));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.SicTag),
                Is.SameAs(result.SicTagLocations));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.DisambiguationPageWithReferences),
                Is.SameAs(result.DisambiguationReferenceLocations));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.UnformattedReferences),
                Is.SameAs(result.BareReferenceLocations));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.ReferenceAfterReferences),
                Is.SameAs(result.ReferencesAfterReflistLocations));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.FootnotesTemplateWithManyReferences),
                Is.SameAs(result.MoreFootnotesTemplateLocations));
        });
    }

    [TestCase(ArticleAlertId.MultipleDefaultSort)]
    [TestCase(ArticleAlertId.LongArticleWithStubTag)]
    [TestCase(ArticleAlertId.NoCategory)]
    [TestCase(ArticleAlertId.StartsWithHeading)]
    public void GetAlertLocations_AlertWithoutLocationsReturnsEmpty(
        ArticleAlertId alertId)
    {
        ArticleAlertResult result = new();

        Assert.That(
            result.GetAlertLocations(alertId),
            Is.Empty);
    }

    [Test]
    public void GetAlertLocations_PreservesOffsetsAndLengths()
    {
        ArticleAlertResult result = new();

        result.DeadLinks.Add(10, 13);
        result.DeadLinks.Add(50, 13);

        var locations = result.GetAlertLocations(
            ArticleAlertId.DeadLinks);

        Assert.Multiple(() =>
        {
            Assert.That(locations.Count, Is.EqualTo(2));
            Assert.That(locations[10], Is.EqualTo(13));
            Assert.That(locations[50], Is.EqualTo(13));
        });
    }

    [Test]
    public void GetAlertLocations_UnknownAlertReturnsEmpty()
    {
        ArticleAlertResult result = new();

        Assert.That(
            result.GetAlertLocations((ArticleAlertId)999),
            Is.Empty);
    }

    [Test]
    public void GetAlertLocations_DoesNotMixAlertTypes()
    {
        ArticleAlertResult result = new();

        result.DeadLinks.Add(10, 13);
        result.UnclosedTags.Add(50, 7);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.DeadLinks).Keys,
                Is.EqualTo(new[] { 10 }));

            Assert.That(
                result.GetAlertLocations(
                    ArticleAlertId.UnclosedTags).Keys,
                Is.EqualTo(new[] { 50 }));
        });
    }

    [Test]
    public void GetAlertMarkers_RejectsNegativeTextLength()
    {
        ArticleAlertResult result = new();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            result.GetAlertMarkers(-1);
        });
    }
}