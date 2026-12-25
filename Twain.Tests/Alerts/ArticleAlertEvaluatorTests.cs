using NUnit.Framework;
using Twain.Core;
using Twain.Core.Alerts;

namespace Twain.Tests.Alerts;

[TestFixture]
public class ArticleAlertEvaluatorTests : RequiresInitialization
{
    /// <summary>
    /// Evaluates an article using the specified enabled alerts.
    /// </summary>
    private static ArticleAlertResult Evaluate(
        string articleText,
        params ArticleAlertId[] enabledAlerts)
    {
        Article article = new("A", articleText);

        return ArticleAlertEvaluator.Evaluate(
            article,
            articleText,
            articleText,
            wordCount: 0,
            categoryCount: 0,
            allAlertsEnabled: false,
            enabledAlertIds: enabledAlerts
                .Select(id => (int)id)
                .ToArray(),
            regexTypoFixEnabled: false);
    }

    [TestCase(
        "{{dead link}}",
        ArticleAlertId.DeadLinks,
        ArticleAlertSeverity.Warning)]
    [TestCase(
        "<small>",
        ArticleAlertId.UnclosedTags,
        ArticleAlertSeverity.Error)]
    [TestCase(
        "[[|A]]",
        ArticleAlertId.TargetlessLinks,
        ArticleAlertSeverity.Error)]
    [TestCase(
        "[[A|B|C]]",
        ArticleAlertId.DoublePipeLinks,
        ArticleAlertSeverity.Error)]
    [TestCase(
        "==[[A]]==",
        ArticleAlertId.WikilinkedHeaders,
        ArticleAlertSeverity.Information)]
    [TestCase(
        "{{cite web|date=5-4-10}}",
        ArticleAlertId.AmbiguousCitationDates,
        ArticleAlertSeverity.Warning)]
    [TestCase(
        "{{cite web|sajksdfa=a}}",
        ArticleAlertId.InvalidCitationParameters,
        ArticleAlertSeverity.Warning)]
    [TestCase(
        "[[User talk:Noobie]]",
        ArticleAlertId.UserSignatureOrUserSpaceLink,
        ArticleAlertSeverity.Information)]
    public void Evaluate_ReturnsStructuredAlert(
        string articleText,
        ArticleAlertId alertId,
        ArticleAlertSeverity expectedSeverity)
    {
        ArticleAlertResult result =
            Evaluate(articleText, alertId);

        Assert.That(
            result.DetectedAlerts.Count,
            Is.EqualTo(1));

        DetectedArticleAlert alert =
            result.DetectedAlerts.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                alert.Id,
                Is.EqualTo(alertId));

            Assert.That(
                alert.Severity,
                Is.EqualTo(expectedSeverity));

            Assert.That(
                alert.Definition,
                Is.SameAs(
                    ArticleAlertHelper.AlertDefinitions[alertId]));

            Assert.That(
                alert.Description,
                Is.EqualTo(
                    ArticleAlertHelper.AlertDescriptions[alertId]));

            Assert.That(
                string.IsNullOrWhiteSpace(alert.Message),
                Is.False);
        });
    }

    [Test]
    public void Evaluate_PreservesLegacyAlertMessages()
    {
        ArticleAlertResult result = Evaluate(
            "{{dead link}}\n<small>",
            ArticleAlertId.DeadLinks,
            ArticleAlertId.UnclosedTags);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts.Count,
                Is.EqualTo(2));

            Assert.That(
                result.Alerts,
                Is.EqualTo(
                    result.DetectedAlerts
                        .Select(alert => alert.Message)
                        .ToArray()));

            Assert.That(
                result.Alerts,
                Does.Contain("Dead links (1)"));

            Assert.That(
                result.Alerts,
                Does.Contain("Unclosed tag(s) (1)"));
        });
    }

    [Test]
    public void Evaluate_ReturnsMultipleSeverityLevels()
    {
        ArticleAlertResult result = Evaluate(
            "{{dead link}}\n<small>\n==[[A]]==",
            ArticleAlertId.DeadLinks,
            ArticleAlertId.UnclosedTags,
            ArticleAlertId.WikilinkedHeaders);

        Assert.That(
            result.DetectedAlerts
                .Select(alert => alert.Severity),
            Is.EquivalentTo(new[]
            {
                ArticleAlertSeverity.Error,
                ArticleAlertSeverity.Warning,
                ArticleAlertSeverity.Information
            }));
    }

    [Test]
    public void Evaluate_ExcludesDisabledAlerts()
    {
        ArticleAlertResult result = Evaluate(
            "{{dead link}}\n<small>",
            ArticleAlertId.DeadLinks);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts
                    .Select(alert => alert.Id),
                Is.EqualTo(new[]
                {
                    ArticleAlertId.DeadLinks
                }));

            Assert.That(
                result.UnclosedTags,
                Is.Empty);
        });
    }

    [Test]
    public void Evaluate_NoEnabledAlertsReturnsEmptyResults()
    {
        ArticleAlertResult result = Evaluate(
            "{{dead link}}\n<small>\n[[|A]]");

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts,
                Is.Empty);

            Assert.That(
                result.Alerts,
                Is.Empty);
        });
    }

    [Test]
    public void Evaluate_NoDetectedIssuesReturnsEmptyResults()
    {
        ArticleAlertResult result = Evaluate(
            "Ordinary article text.",
            ArticleAlertId.DeadLinks,
            ArticleAlertId.UnclosedTags,
            ArticleAlertId.TargetlessLinks);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts,
                Is.Empty);

            Assert.That(
                result.Alerts,
                Is.Empty);
        });
    }

    [Test]
    public void Evaluate_PreservesAlertLocations()
    {
        const string articleText =
            "Article text. {{dead link}}";

        ArticleAlertResult result = Evaluate(
            articleText,
            ArticleAlertId.DeadLinks);

        int expectedOffset = articleText.IndexOf(
            "{{dead link}}",
            StringComparison.Ordinal);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts.Count,
                Is.EqualTo(1));

            Assert.That(
                result.DeadLinks.Count,
                Is.EqualTo(1));

            Assert.That(
                result.DeadLinks.ContainsKey(expectedOffset),
                Is.True);
        });
    }

    [Test]
    public void Evaluate_PreservesMultipleOccurrenceCount()
    {
        ArticleAlertResult result = Evaluate(
            "{{dead link}}\n{{dead link}}",
            ArticleAlertId.DeadLinks);

        Assert.That(
            result.DetectedAlerts.Count,
            Is.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DeadLinks.Count,
                Is.EqualTo(2));

            Assert.That(
                result.DetectedAlerts.Single().Message,
                Is.EqualTo("Dead links (2)"));
        });
    }

    [Test]
    public void Evaluate_MultipleDefaultSortDoesNotRequireDoublePipeLinks()
    {
        ArticleAlertResult result = Evaluate(
            "{{DEFAULTSORT:Example}}\n{{DEFAULTSORT:Another}}",
            ArticleAlertId.MultipleDefaultSort);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts.Select(alert => alert.Id),
                Is.EqualTo(new[]
                {
                ArticleAlertId.MultipleDefaultSort
                }));

            Assert.That(
                result.DoublePipeLinks,
                Is.Empty);
        });
    }

    [Test]
    public void Evaluate_SeeAlsoOutOfPlaceDoesNotRequireDoublePipeLinks()
    {
        const string articleText =
            "Article text.\n" +
            "==References==\n" +
            "{{reflist}}\n" +
            "==See also==\n" +
            "* [[Example]]";

        ArticleAlertResult result = Evaluate(
            articleText,
            ArticleAlertId.SeeAlsoOutOfPlace);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts.Select(alert => alert.Id),
                Is.EqualTo(new[]
                {
                ArticleAlertId.SeeAlsoOutOfPlace
                }));

            Assert.That(
                result.OtherErrors,
                Is.Not.Empty);

            Assert.That(
                result.DoublePipeLinks,
                Is.Empty);
        });
    }

    [Test]
    public void Evaluate_DisabledMultipleDefaultSortIsNotReported()
    {
        ArticleAlertResult result = Evaluate(
            "{{DEFAULTSORT:Example}}\n{{DEFAULTSORT:Another}}",
            ArticleAlertId.DoublePipeLinks);

        Assert.That(
            result.DetectedAlerts,
            Is.Empty);
    }

    [Test]
    public void Evaluate_DisabledSeeAlsoOutOfPlaceIsNotReported()
    {
        const string articleText =
            "Article text.\n" +
            "==References==\n" +
            "{{reflist}}\n" +
            "==See also==\n" +
            "* [[Example]]";

        ArticleAlertResult result = Evaluate(
            articleText,
            ArticleAlertId.DoublePipeLinks);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts,
                Is.Empty);

            Assert.That(
                result.OtherErrors,
                Is.Empty);
        });
    }

    [Test]
    public void GetAlertMarkers_PreservesAlertMetadata()
    {
        const string text = "{{dead link}}";

        ArticleAlertResult result = Evaluate(
            text,
            ArticleAlertId.DeadLinks);

        ArticleAlertMarker marker =
            result.GetAlertMarkers(text.Length).Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                marker.AlertId,
                Is.EqualTo(ArticleAlertId.DeadLinks));

            Assert.That(
                marker.Severity,
                Is.EqualTo(ArticleAlertSeverity.Warning));

            Assert.That(
                marker.Message,
                Is.EqualTo("Dead links (1)"));

            Assert.That(
                marker.Offset,
                Is.EqualTo(0));

            Assert.That(
                marker.Length,
                Is.GreaterThan(0));
        });
    }

    [Test]
    public void GetAlertMarkers_ReturnsMarkerForEachOccurrence()
    {
        const string text =
            "{{dead link}}\n{{dead link}}";

        ArticleAlertResult result = Evaluate(
            text,
            ArticleAlertId.DeadLinks);

        var markers = result.GetAlertMarkers(text.Length);

        Assert.Multiple(() =>
        {
            Assert.That(markers.Count, Is.EqualTo(2));

            Assert.That(
                markers.All(marker =>
                    marker.AlertId == ArticleAlertId.DeadLinks),
                Is.True);

            Assert.That(
                markers[1].Offset,
                Is.GreaterThan(markers[0].Offset));
        });
    }

    [Test]
    public void GetAlertMarkers_PreservesDifferentSeverities()
    {
        const string text =
            "{{dead link}}\n<small>";

        ArticleAlertResult result = Evaluate(
            text,
            ArticleAlertId.DeadLinks,
            ArticleAlertId.UnclosedTags);

        var markers = result.GetAlertMarkers(text.Length);

        Assert.That(
            markers.Select(marker => marker.Severity),
            Is.EquivalentTo(new[]
            {
            ArticleAlertSeverity.Warning,
            ArticleAlertSeverity.Error
            }));
    }

    [Test]
    public void GetAlertMarkers_ExcludesAlertsWithoutLocations()
    {
        const string text = "Ordinary article text.";

        ArticleAlertResult result = Evaluate(
            text,
            ArticleAlertId.NoCategory);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.DetectedAlerts.Count,
                Is.EqualTo(1));

            Assert.That(
                result.GetAlertMarkers(text.Length),
                Is.Empty);
        });
    }

    [Test]
    public void GetAlertMarkers_ExcludesInvalidLocations()
    {
        const string text = "{{dead link}}";

        ArticleAlertResult result = Evaluate(
            text,
            ArticleAlertId.DeadLinks);

        result.DeadLinks.Clear();

        result.DeadLinks.Add(-1, 5);
        result.DeadLinks.Add(0, 0);
        result.DeadLinks.Add(1, -1);
        result.DeadLinks.Add(2, int.MaxValue);
        result.DeadLinks.Add(text.Length, 1);

        Assert.That(
            result.GetAlertMarkers(text.Length),
            Is.Empty);
    }

    [Test]
    public void GetAlertMarkers_ReturnsMarkersInDocumentOrder()
    {
        const string text =
            "<small>\n{{dead link}}";

        ArticleAlertResult result = Evaluate(
            text,
            ArticleAlertId.DeadLinks,
            ArticleAlertId.UnclosedTags);

        var markers = result.GetAlertMarkers(text.Length);

        Assert.Multiple(() =>
        {
            Assert.That(markers.Count, Is.EqualTo(2));

            Assert.That(
                markers.Select(marker => marker.Offset),
                Is.Ordered.Ascending);

            Assert.That(
                markers[0].AlertId,
                Is.EqualTo(ArticleAlertId.UnclosedTags));
        });
    }
}