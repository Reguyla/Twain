using System;
using NUnit.Framework;
using Twain.UI.Wikilinks;

namespace Twain.Tests.Wikilinks;

/// <summary>
/// Tests the structured representation of duplicate wikilinks.
/// </summary>
[TestFixture]
public sealed class DuplicateWikilinkItemTests
{
    [Test]
    public void Constructor_StoresTargetTitleAndOccurrenceCount()
    {
        DuplicateWikilinkItem item = new("Example article", 5);

        Assert.Multiple(() =>
        {
            Assert.That(item.TargetTitle, Is.EqualTo("Example article"));
            Assert.That(item.OccurrenceCount, Is.EqualTo(5));
        });
    }

    [TestCase(2, 1)]
    [TestCase(3, 2)]
    [TestCase(5, 4)]
    [TestCase(100, 99)]
    public void RedundantOccurrenceCount_ReturnsOccurrencesBeyondFirst(
        int occurrenceCount,
        int expectedRedundantCount)
    {
        DuplicateWikilinkItem item = new("Example", occurrenceCount);

        Assert.That(
            item.RedundantOccurrenceCount,
            Is.EqualTo(expectedRedundantCount));
    }

    [TestCase("Example", 2, "Example (2)")]
    [TestCase("Mercury (planet)", 3, "Mercury (planet) (3)")]
    [TestCase("Example article", 10, "Example article (10)")]
    public void DisplayText_FormatsTargetAndOccurrenceCount(
        string targetTitle,
        int occurrenceCount,
        string expectedDisplayText)
    {
        DuplicateWikilinkItem item = new(
            targetTitle,
            occurrenceCount);

        Assert.That(
            item.DisplayText,
            Is.EqualTo(expectedDisplayText));
    }

    [Test]
    public void ToString_ReturnsDisplayText()
    {
        DuplicateWikilinkItem item = new("Example", 5);

        Assert.That(
            item.ToString(),
            Is.EqualTo(item.DisplayText));
    }

    [Test]
    public void Constructor_NullTargetTitle_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new DuplicateWikilinkItem(null!, 2));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("\r\n")]
    public void Constructor_EmptyOrWhitespaceTargetTitle_Throws(
        string targetTitle)
    {
        Assert.Throws<ArgumentException>(
            () => new DuplicateWikilinkItem(targetTitle, 2));
    }

    [TestCase(1)]
    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MinValue)]
    public void Constructor_InvalidOccurrenceCount_Throws(
        int occurrenceCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DuplicateWikilinkItem(
                "Example",
                occurrenceCount));
    }

    [Test]
    public void Constructor_PreservesOriginalTargetTitle()
    {
        const string targetTitle = "Mercury (planet)";

        DuplicateWikilinkItem item = new(targetTitle, 3);

        Assert.That(item.TargetTitle, Is.EqualTo(targetTitle));
    }
}