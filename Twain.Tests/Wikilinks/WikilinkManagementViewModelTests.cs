using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using Twain.Core.API;
using Twain.Core.Editing;
using Twain.Core.Parse.Wikilinks;
using Twain.UI.Wikilinks;

namespace Twain.Tests.Wikilinks;

/// <summary>
/// Tests the state management and property notifications
/// of the wikilink management view model.
/// </summary>
[TestFixture]
public sealed class WikilinkManagementViewModelTests
{
    [Test]
    public void InitialState_IsEmpty()
    {
        WikilinkManagementViewModel viewModel = new();

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks,
                Is.Empty);

            Assert.That(
                viewModel.DuplicateWikilinkCount,
                Is.Zero);

            Assert.That(
                viewModel.HasDuplicateWikilinks,
                Is.False);
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_PopulatesCollection()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 3),
            new("Another article", 2)
        ]);

        Assert.That(
            viewModel.DuplicateWikilinks
                .Select(item => item.DisplayText),
            Is.EqualTo(new[]
            {
                "Example (3)",
                "Another article (2)"
            }));
    }

    [Test]
    public void UpdateDuplicateWikilinks_UpdatesTargetCount()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 5),
            new("Another article", 3),
            new("Third article", 2)
        ]);

        Assert.That(
            viewModel.DuplicateWikilinkCount,
            Is.EqualTo(3));
    }

    [Test]
    public void UpdateDuplicateWikilinks_SetsHasDuplicateWikilinks()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 2)
        ]);

        Assert.That(
            viewModel.HasDuplicateWikilinks,
            Is.True);
    }

    [Test]
    public void UpdateDuplicateWikilinks_ReplacesPreviousResults()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 3),
            new("Another article", 2)
        ]);

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Replacement article", 4)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks
                    .Select(item => item.DisplayText),
                Is.EqualTo(new[]
                {
                    "Replacement article (4)"
                }));

            Assert.That(
                viewModel.DuplicateWikilinkCount,
                Is.EqualTo(1));

            Assert.That(
                viewModel.HasDuplicateWikilinks,
                Is.True);
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_EmptyResultsClearPreviousResults()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 2)
        ]);

        viewModel.UpdateDuplicateWikilinks(
            Array.Empty<DuplicateWikilinkResult>());

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks,
                Is.Empty);

            Assert.That(
                viewModel.DuplicateWikilinkCount,
                Is.Zero);

            Assert.That(
                viewModel.HasDuplicateWikilinks,
                Is.False);
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_PreservesInputOrder()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Zulu", 2),
            new("Alpha", 4),
            new("Bravo", 3)
        ]);

        Assert.That(
            viewModel.DuplicateWikilinks
                .Select(item => item.DisplayText),
            Is.EqualTo(new[]
            {
                "Zulu (2)",
                "Alpha (4)",
                "Bravo (3)"
            }));
    }

    [Test]
    public void Clear_RemovesAllResults()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 3),
            new("Another article", 2)
        ]);

        viewModel.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks,
                Is.Empty);

            Assert.That(
                viewModel.DuplicateWikilinkCount,
                Is.Zero);

            Assert.That(
                viewModel.HasDuplicateWikilinks,
                Is.False);
        });
    }

    [Test]
    public void Clear_WhenAlreadyEmpty_RemainsEmpty()
    {
        WikilinkManagementViewModel viewModel = new();

        Assert.DoesNotThrow(() => viewModel.Clear());

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks,
                Is.Empty);

            Assert.That(
                viewModel.DuplicateWikilinkCount,
                Is.Zero);

            Assert.That(
                viewModel.HasDuplicateWikilinks,
                Is.False);
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_RaisesPropertyChangedNotifications()
    {
        WikilinkManagementViewModel viewModel = new();

        List<string?> changedProperties = [];

        viewModel.PropertyChanged += (_, args) =>
            changedProperties.Add(args.PropertyName);

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 2)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel
                        .DuplicateWikilinkCount)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel
                        .HasDuplicateWikilinks)));
        });
    }

    [Test]
    public void Clear_RaisesPropertyChangedNotifications()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 2)
        ]);

        List<string?> changedProperties = [];

        viewModel.PropertyChanged += (_, args) =>
            changedProperties.Add(args.PropertyName);

        viewModel.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel
                        .DuplicateWikilinkCount)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel
                        .HasDuplicateWikilinks)));
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_NullArgument_ThrowsAndPreservesResults()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example", 2)
        ]);

        Assert.Throws<ArgumentNullException>(
            () => viewModel.UpdateDuplicateWikilinks(
                (IEnumerable<DuplicateWikilinkResult>)null!));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks
                    .Select(item => item.DisplayText),
                Is.EqualTo(new[]
                {
                    "Example (2)"
                }));

            Assert.That(
                viewModel.DuplicateWikilinkCount,
                Is.EqualTo(1));

            Assert.That(
                viewModel.HasDuplicateWikilinks,
                Is.True);
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_CreatesStructuredItems()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Example article", 5)
        ]);

        DuplicateWikilinkItem item =
            viewModel.DuplicateWikilinks.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                item.TargetTitle,
                Is.EqualTo("Example article"));

            Assert.That(
                item.OccurrenceCount,
                Is.EqualTo(5));

            Assert.That(
                item.RedundantOccurrenceCount,
                Is.EqualTo(4));

            Assert.That(
                item.DisplayText,
                Is.EqualTo("Example article (5)"));
        });
    }

    [TestCase("Mercury (planet)", 3)]
    [TestCase("Example (2)", 4)]
    [TestCase("Example (article) (2)", 5)]
    public void UpdateDuplicateWikilinks_PreservesParenthesesInTitle(
        string targetTitle,
        int occurrenceCount)
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new(targetTitle, occurrenceCount)
        ]);

        DuplicateWikilinkItem item =
            viewModel.DuplicateWikilinks.Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                item.TargetTitle,
                Is.EqualTo(targetTitle));

            Assert.That(
                item.OccurrenceCount,
                Is.EqualTo(occurrenceCount));

            Assert.That(
                item.DisplayText,
                Is.EqualTo(
                    $"{targetTitle} ({occurrenceCount})"));
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_StructuredResults_PopulatesItems()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Mercury (planet)", 3),
            new("Example (2)", 4)
        ]);

        Assert.That(
            viewModel.DuplicateWikilinks,
            Has.Count.EqualTo(2));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks[0].TargetTitle,
                Is.EqualTo("Mercury (planet)"));

            Assert.That(
                viewModel.DuplicateWikilinks[0].OccurrenceCount,
                Is.EqualTo(3));

            Assert.That(
                viewModel.DuplicateWikilinks[0].DisplayText,
                Is.EqualTo("Mercury (planet) (3)"));

            Assert.That(
                viewModel.DuplicateWikilinks[1].TargetTitle,
                Is.EqualTo("Example (2)"));

            Assert.That(
                viewModel.DuplicateWikilinks[1].OccurrenceCount,
                Is.EqualTo(4));

            Assert.That(
                viewModel.DuplicateWikilinks[1].DisplayText,
                Is.EqualTo("Example (2) (4)"));
        });
    }

    #region Redlink management

    [Test]
    public void Redlinks_InitiallyEmpty()
    {
        WikilinkManagementViewModel viewModel = new();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Redlinks, Is.Empty);
            Assert.That(viewModel.RedlinkCount, Is.Zero);
            Assert.That(viewModel.RedlinkOccurrenceCount, Is.Zero);
            Assert.That(viewModel.HasRedlinks, Is.False);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_PopulatesRedlinks()
    {
        WikilinkManagementViewModel viewModel = new();

        ArticleWikilinkAnalysis analysis = CreateWikilinkAnalysis(
            ("Missing article", RedirectDestinationStatus.Missing),
            ("Another article", RedirectDestinationStatus.Missing));

        viewModel.UpdateWikilinkAnalysis(analysis);

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.Redlinks.Select(
                    result => result.Occurrence.TargetTitle),
                Is.EqualTo(new[]
                {
                "Missing article",
                "Another article"
                }));

            Assert.That(viewModel.RedlinkCount, Is.EqualTo(2));
            Assert.That(viewModel.RedlinkOccurrenceCount, Is.EqualTo(2));
            Assert.That(viewModel.HasRedlinks, Is.True);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_PreservesOriginalResults()
    {
        WikilinkManagementViewModel viewModel = new();

        ArticleWikilinkAnalysis analysis = CreateWikilinkAnalysis(
            ("Missing article", RedirectDestinationStatus.Missing),
            ("Another article", RedirectDestinationStatus.Missing));

        viewModel.UpdateWikilinkAnalysis(analysis);

        WikilinkAnalysisResult[] results =
            viewModel.Redlinks.ToArray();

        Assert.That(results, Has.Length.EqualTo(2));

        Assert.Multiple(() =>
        {
            Assert.That(
                results[0],
                Is.SameAs(analysis.Results[0]));

            Assert.That(
                results[1],
                Is.SameAs(analysis.Results[1]));
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_CountsTargetsAndOccurrences()
    {
        WikilinkManagementViewModel viewModel = new();

        ArticleWikilinkAnalysis analysis = CreateWikilinkAnalysis(
            ("Missing article", RedirectDestinationStatus.Missing),
            ("Another article", RedirectDestinationStatus.Missing),
            ("Missing article", RedirectDestinationStatus.Missing));

        viewModel.UpdateWikilinkAnalysis(analysis);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Redlinks.Count(), Is.EqualTo(3));
            Assert.That(viewModel.RedlinkCount, Is.EqualTo(2));
            Assert.That(viewModel.RedlinkOccurrenceCount, Is.EqualTo(3));
            Assert.That(viewModel.HasRedlinks, Is.True);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_ExcludesNonRedlinks()
    {
        WikilinkManagementViewModel viewModel = new();

        ArticleWikilinkAnalysis analysis = CreateWikilinkAnalysis(
            ("Existing article", RedirectDestinationStatus.Exists),
            ("Missing article", RedirectDestinationStatus.Missing),
            ("Invalid article", RedirectDestinationStatus.Invalid),
            ("Unconfirmed article", RedirectDestinationStatus.Unconfirmed),
            ("Interwiki article", RedirectDestinationStatus.Interwiki));

        viewModel.UpdateWikilinkAnalysis(analysis);

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.Redlinks.Select(
                    result => result.Occurrence.TargetTitle),
                Is.EqualTo(new[] { "Missing article" }));

            Assert.That(viewModel.RedlinkCount, Is.EqualTo(1));
            Assert.That(viewModel.RedlinkOccurrenceCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_ReplacesPreviousResults()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Previous article", RedirectDestinationStatus.Missing)));

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Replacement article", RedirectDestinationStatus.Missing)));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.Redlinks.Select(
                    result => result.Occurrence.TargetTitle),
                Is.EqualTo(new[] { "Replacement article" }));

            Assert.That(viewModel.RedlinkCount, Is.EqualTo(1));
            Assert.That(viewModel.RedlinkOccurrenceCount, Is.EqualTo(1));
        });

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Existing article", RedirectDestinationStatus.Exists)));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Redlinks, Is.Empty);
            Assert.That(viewModel.RedlinkCount, Is.Zero);
            Assert.That(viewModel.RedlinkOccurrenceCount, Is.Zero);
            Assert.That(viewModel.HasRedlinks, Is.False);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_NullClearsRedlinksAndPreservesDuplicates()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Duplicate article", 3)
        ]);

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Missing article", RedirectDestinationStatus.Missing)));

        viewModel.UpdateWikilinkAnalysis(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Redlinks, Is.Empty);
            Assert.That(viewModel.RedlinkCount, Is.Zero);
            Assert.That(viewModel.RedlinkOccurrenceCount, Is.Zero);
            Assert.That(viewModel.HasRedlinks, Is.False);

            Assert.That(viewModel.DuplicateWikilinkCount, Is.EqualTo(1));
            Assert.That(viewModel.HasDuplicateWikilinks, Is.True);

            Assert.That(
                viewModel.DuplicateWikilinks.Single().TargetTitle,
                Is.EqualTo("Duplicate article"));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void UpdateWikilinkAnalysis_RaisesPropertyChangedNotifications(
        bool clearAnalysis)
    {
        WikilinkManagementViewModel viewModel = new();

        ArticleWikilinkAnalysis analysis = CreateWikilinkAnalysis(
            ("Missing article", RedirectDestinationStatus.Missing));

        if (clearAnalysis)
        {
            viewModel.UpdateWikilinkAnalysis(analysis);
        }

        List<string?> changedProperties = [];

        viewModel.PropertyChanged += (_, args) =>
            changedProperties.Add(args.PropertyName);

        viewModel.UpdateWikilinkAnalysis(
            clearAnalysis ? null : analysis);

        Assert.Multiple(() =>
        {
            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.Redlinks)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.RedlinkCount)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.RedlinkOccurrenceCount)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.HasRedlinks)));
        });
    }

    [Test]
    public void Clear_RemovesAllWikilinkInformation()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Duplicate article", 3)
        ]);

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Missing article", RedirectDestinationStatus.Missing, null),
                ("USA", RedirectDestinationStatus.Exists, "United States")));

        viewModel.Clear();

        Assert.Multiple(() =>
        {
            // Duplicate wikilinks
            Assert.That(viewModel.DuplicateWikilinks, Is.Empty);
            Assert.That(viewModel.DuplicateWikilinkCount, Is.Zero);
            Assert.That(viewModel.HasDuplicateWikilinks, Is.False);

            // Redlinks
            Assert.That(viewModel.Redlinks, Is.Empty);
            Assert.That(viewModel.RedlinkCount, Is.Zero);
            Assert.That(viewModel.RedlinkOccurrenceCount, Is.Zero);
            Assert.That(viewModel.HasRedlinks, Is.False);

            // Redirects
            Assert.That(viewModel.Redirects, Is.Empty);
            Assert.That(viewModel.RedirectCount, Is.Zero);
            Assert.That(viewModel.RedirectOccurrenceCount, Is.Zero);
            Assert.That(viewModel.HasRedirects, Is.False);
        });
    }

    #endregion

    /// <summary>
    /// Creates deterministic wikilink analysis results without
    /// performing MediaWiki API requests.
    /// </summary>
    private static ArticleWikilinkAnalysis CreateWikilinkAnalysis(
        params (string Title, RedirectDestinationStatus Status)[] links)
    {
        return CreateWikilinkAnalysis(
            links.Select(link =>
                (
                    link.Title,
                    link.Status,
                    (string?)null
                )).ToArray());
    }

    /// <summary>
    /// Creates deterministic wikilink analysis results with
    /// optional redirect destinations.
    /// </summary>
    private static ArticleWikilinkAnalysis CreateWikilinkAnalysis(
        params (
            string Title,
            RedirectDestinationStatus Status,
            string? RedirectTarget)[] links)
    {
        List<string> markup = [];
        List<WikilinkAnalysisResult> results = [];

        int startIndex = 0;

        foreach (var link in links)
        {
            string originalText = $"[[{link.Title}]]";

            WikilinkOccurrence occurrence = new()
            {
                OriginalText = originalText,
                OriginalTarget = link.Title,
                TargetTitle = link.Title,
                StartIndex = startIndex,
                TargetStartIndex = startIndex + 2,
                LinkKind = WikilinkKind.Local,
                NamespaceId = 0
            };

            RedirectResolution resolution = new()
            {
                OriginalTitle = link.Title,
                NormalizedTitle = link.Title,
                TargetTitle = link.RedirectTarget ?? link.Title,
                SourceNamespace = 0,
                TargetNamespace = 0,
                DestinationStatus = link.Status,

                RedirectChain = link.RedirectTarget is null
                    ? Array.Empty<RedirectStep>()
                    : new[]
                    {
                    new RedirectStep(
                        link.Title,
                        link.RedirectTarget,
                        string.Empty)
                    }
            };

            WikilinkAnalysisStatus analysisStatus =
                resolution.IsResolved
                    ? WikilinkAnalysisStatus.Resolved
                    : WikilinkAnalysisStatus.Unconfirmed;

            results.Add(
                new WikilinkAnalysisResult(
                    occurrence,
                    analysisStatus,
                    resolution));

            markup.Add(originalText);

            startIndex += originalText.Length + 1;
        }

        return new ArticleWikilinkAnalysis(
            string.Join(" ", markup),
            results);
    }

    #region Redirect management

    [Test]
    public void Redirects_InitiallyEmpty()
    {
        WikilinkManagementViewModel viewModel = new();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Redirects, Is.Empty);
            Assert.That(viewModel.RedirectCount, Is.Zero);
            Assert.That(viewModel.RedirectOccurrenceCount, Is.Zero);
            Assert.That(viewModel.HasRedirects, Is.False);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_PopulatesRedirects()
    {
        WikilinkManagementViewModel viewModel = new();

        ArticleWikilinkAnalysis analysis = CreateWikilinkAnalysis(
            ("USA", RedirectDestinationStatus.Exists, "United States"),
            ("UK", RedirectDestinationStatus.Exists, "United Kingdom"));

        viewModel.UpdateWikilinkAnalysis(analysis);

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.Redirects.Select(
                    result => result.Occurrence.TargetTitle),
                Is.EqualTo(new[] { "USA", "UK" }));

            Assert.That(
                viewModel.Redirects.Select(
                    result => result.Resolution!.FullTarget),
                Is.EqualTo(new[]
                {
                "United States",
                "United Kingdom"
                }));

            Assert.That(viewModel.RedirectCount, Is.EqualTo(2));
            Assert.That(viewModel.RedirectOccurrenceCount, Is.EqualTo(2));
            Assert.That(viewModel.HasRedirects, Is.True);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_PreservesOriginalRedirectResults()
    {
        WikilinkManagementViewModel viewModel = new();

        ArticleWikilinkAnalysis analysis = CreateWikilinkAnalysis(
            ("USA", RedirectDestinationStatus.Exists, "United States"));

        viewModel.UpdateWikilinkAnalysis(analysis);

        Assert.That(
            viewModel.Redirects.Single(),
            Is.SameAs(analysis.Results[0]));
    }

    [Test]
    public void UpdateWikilinkAnalysis_CountsRedirectSourcesAndOccurrences()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("USA", RedirectDestinationStatus.Exists, "United States"),
                ("US", RedirectDestinationStatus.Exists, "United States"),
                ("USA", RedirectDestinationStatus.Exists, "United States")));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Redirects.Count(), Is.EqualTo(3));
            Assert.That(viewModel.RedirectCount, Is.EqualTo(2));
            Assert.That(viewModel.RedirectOccurrenceCount, Is.EqualTo(3));
            Assert.That(viewModel.HasRedirects, Is.True);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_ExcludesNonRedirects()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Existing article", RedirectDestinationStatus.Exists, null),
                ("Missing article", RedirectDestinationStatus.Missing, null),
                ("Invalid article", RedirectDestinationStatus.Invalid, null),
                ("Unknown article", RedirectDestinationStatus.Unconfirmed, null),
                ("USA", RedirectDestinationStatus.Exists, "United States")));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.Redirects.Select(
                    result => result.Occurrence.TargetTitle),
                Is.EqualTo(new[] { "USA" }));

            Assert.That(viewModel.RedirectCount, Is.EqualTo(1));
            Assert.That(viewModel.RedirectOccurrenceCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_IncludesBrokenRedirects()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Broken redirect",
                    RedirectDestinationStatus.Missing,
                    "Missing destination")));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.RedirectCount, Is.EqualTo(1));

            Assert.That(
                viewModel.Redirects.Single().Resolution!.IsBrokenRedirect,
                Is.True);

            Assert.That(viewModel.Redlinks, Is.Empty);
            Assert.That(viewModel.RedlinkCount, Is.Zero);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_ReplacesPreviousRedirects()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("USA", RedirectDestinationStatus.Exists, "United States")));

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("UK", RedirectDestinationStatus.Exists, "United Kingdom")));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.Redirects.Single().Occurrence.TargetTitle,
                Is.EqualTo("UK"));

            Assert.That(viewModel.RedirectCount, Is.EqualTo(1));
            Assert.That(viewModel.RedirectOccurrenceCount, Is.EqualTo(1));
        });

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Existing article", RedirectDestinationStatus.Exists)));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Redirects, Is.Empty);
            Assert.That(viewModel.RedirectCount, Is.Zero);
            Assert.That(viewModel.RedirectOccurrenceCount, Is.Zero);
            Assert.That(viewModel.HasRedirects, Is.False);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_PopulatesAllCategoriesIndependently()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Duplicate article", 3)
        ]);

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Missing article", RedirectDestinationStatus.Missing, null),
                ("USA", RedirectDestinationStatus.Exists, "United States")));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.DuplicateWikilinkCount, Is.EqualTo(1));
            Assert.That(viewModel.RedlinkCount, Is.EqualTo(1));
            Assert.That(viewModel.RedirectCount, Is.EqualTo(1));

            Assert.That(viewModel.HasDuplicateWikilinks, Is.True);
            Assert.That(viewModel.HasRedlinks, Is.True);
            Assert.That(viewModel.HasRedirects, Is.True);
        });
    }

    [Test]
    public void UpdateWikilinkAnalysis_NullClearsDestinationAnalysis()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            new("Duplicate article", 3)
        ]);

        viewModel.UpdateWikilinkAnalysis(
            CreateWikilinkAnalysis(
                ("Missing article", RedirectDestinationStatus.Missing, null),
                ("USA", RedirectDestinationStatus.Exists, "United States")));

        viewModel.UpdateWikilinkAnalysis(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Redirects, Is.Empty);
            Assert.That(viewModel.RedirectCount, Is.Zero);
            Assert.That(viewModel.RedirectOccurrenceCount, Is.Zero);
            Assert.That(viewModel.HasRedirects, Is.False);

            Assert.That(viewModel.Redlinks, Is.Empty);
            Assert.That(viewModel.RedlinkCount, Is.Zero);

            Assert.That(viewModel.DuplicateWikilinkCount, Is.EqualTo(1));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void UpdateWikilinkAnalysis_RaisesRedirectPropertyChangedNotifications(
        bool clearAnalysis)
    {
        WikilinkManagementViewModel viewModel = new();

        ArticleWikilinkAnalysis analysis = CreateWikilinkAnalysis(
            ("USA", RedirectDestinationStatus.Exists, "United States"));

        if (clearAnalysis)
        {
            viewModel.UpdateWikilinkAnalysis(analysis);
        }

        List<string?> changedProperties = [];

        viewModel.PropertyChanged += (_, args) =>
            changedProperties.Add(args.PropertyName);

        viewModel.UpdateWikilinkAnalysis(
            clearAnalysis ? null : analysis);

        Assert.Multiple(() =>
        {
            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.Redirects)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.RedirectCount)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.RedirectOccurrenceCount)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.HasRedirects)));
        });
    }

    #endregion
}