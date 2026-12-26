using NUnit.Framework;
using System.Linq;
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
            Assert.That(viewModel.DuplicateWikilinks, Is.Empty);
            Assert.That(viewModel.DuplicateWikilinkCount, Is.Zero);
            Assert.That(viewModel.HasDuplicateWikilinks, Is.False);
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_PopulatesCollection()
    {
        WikilinkManagementViewModel viewModel = new();

        string[] duplicates =
        [
            "Example (3)",
            "Another article (2)"
        ];

        viewModel.UpdateDuplicateWikilinks(duplicates);

        Assert.That(
            viewModel.DuplicateWikilinks.Select(item => item.DisplayText),
            Is.EqualTo(duplicates));
    }

    [Test]
    public void UpdateDuplicateWikilinks_UpdatesTargetCount()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            "Example (5)",
            "Another article (3)",
            "Third article (2)"
        ]);

        Assert.That(
            viewModel.DuplicateWikilinkCount,
            Is.EqualTo(3));
    }

    [Test]
    public void UpdateDuplicateWikilinks_SetsHasDuplicateWikilinks()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(["Example (2)"]);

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
            "Example (3)",
            "Another article (2)"
        ]);

        viewModel.UpdateDuplicateWikilinks(
        [
            "Replacement article (4)"
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks.Select(item => item.DisplayText),
                Is.EqualTo(new[] { "Replacement article (4)" }));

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

        viewModel.UpdateDuplicateWikilinks(["Example (2)"]);

        viewModel.UpdateDuplicateWikilinks([]);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.DuplicateWikilinks, Is.Empty);
            Assert.That(viewModel.DuplicateWikilinkCount, Is.Zero);
            Assert.That(viewModel.HasDuplicateWikilinks, Is.False);
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_PreservesInputOrder()
    {
        WikilinkManagementViewModel viewModel = new();

        string[] duplicates =
        [
            "Zulu (2)",
            "Alpha (4)",
            "Bravo (3)"
        ];

        viewModel.UpdateDuplicateWikilinks(duplicates);

        Assert.That(
            viewModel.DuplicateWikilinks.Select(item => item.DisplayText),
            Is.EqualTo(duplicates));
    }

    [Test]
    public void Clear_RemovesAllResults()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            "Example (3)",
            "Another article (2)"
        ]);

        viewModel.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.DuplicateWikilinks, Is.Empty);
            Assert.That(viewModel.DuplicateWikilinkCount, Is.Zero);
            Assert.That(viewModel.HasDuplicateWikilinks, Is.False);
        });
    }

    [Test]
    public void Clear_WhenAlreadyEmpty_RemainsEmpty()
    {
        WikilinkManagementViewModel viewModel = new();

        Assert.DoesNotThrow(() => viewModel.Clear());

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.DuplicateWikilinks, Is.Empty);
            Assert.That(viewModel.DuplicateWikilinkCount, Is.Zero);
            Assert.That(viewModel.HasDuplicateWikilinks, Is.False);
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_RaisesPropertyChangedNotifications()
    {
        WikilinkManagementViewModel viewModel = new();

        List<string?> changedProperties = [];

        viewModel.PropertyChanged += (_, args) =>
            changedProperties.Add(args.PropertyName);

        viewModel.UpdateDuplicateWikilinks(["Example (2)"]);

        Assert.Multiple(() =>
        {
            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.DuplicateWikilinkCount)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.HasDuplicateWikilinks)));
        });
    }

    [Test]
    public void Clear_RaisesPropertyChangedNotifications()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(["Example (2)"]);

        List<string?> changedProperties = [];

        viewModel.PropertyChanged += (_, args) =>
            changedProperties.Add(args.PropertyName);

        viewModel.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.DuplicateWikilinkCount)));

            Assert.That(
                changedProperties,
                Does.Contain(
                    nameof(WikilinkManagementViewModel.HasDuplicateWikilinks)));
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_NullArgument_ThrowsAndPreservesResults()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(["Example (2)"]);

        Assert.Throws<ArgumentNullException>(
            () => viewModel.UpdateDuplicateWikilinks(null!));

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.DuplicateWikilinks.Select(item => item.DisplayText),
                Is.EqualTo(new[] { "Example (2)" }));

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

        viewModel.UpdateDuplicateWikilinks(["Example article (5)"]);

        DuplicateWikilinkItem item =
            viewModel.DuplicateWikilinks.Single();

        Assert.Multiple(() =>
        {
            Assert.That(item.TargetTitle, Is.EqualTo("Example article"));
            Assert.That(item.OccurrenceCount, Is.EqualTo(5));
            Assert.That(item.RedundantOccurrenceCount, Is.EqualTo(4));
            Assert.That(item.DisplayText, Is.EqualTo("Example article (5)"));
        });
    }

    [Test]
    public void UpdateDuplicateWikilinks_PreservesParenthesesInTitle()
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(["Mercury (planet) (3)"]);

        DuplicateWikilinkItem item =
            viewModel.DuplicateWikilinks.Single();

        Assert.Multiple(() =>
        {
            Assert.That(item.TargetTitle, Is.EqualTo("Mercury (planet)"));
            Assert.That(item.OccurrenceCount, Is.EqualTo(3));
        });
    }

    [TestCase("")]
    [TestCase("Example")]
    [TestCase("Example (invalid)")]
    [TestCase("Example (1)")]
    [TestCase("Example (0)")]
    public void UpdateDuplicateWikilinks_IgnoresMalformedEntries(
        string entry)
    {
        WikilinkManagementViewModel viewModel = new();

        viewModel.UpdateDuplicateWikilinks(
        [
            entry,
        "Valid article (3)"
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.DuplicateWikilinkCount, Is.EqualTo(1));

            Assert.That(
                viewModel.DuplicateWikilinks.Single().TargetTitle,
                Is.EqualTo("Valid article"));
        });
    }
}