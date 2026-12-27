using System;
using NUnit.Framework;
using Twain.Core.Parse;

namespace Twain.Tests.Wikilinks;

[TestFixture]
public sealed class DuplicateWikilinkResultTests
{
    [Test]
    public void Constructor_StoresTargetTitle()
    {
        DuplicateWikilinkResult result =
            new("Example", 2);

        Assert.That(
            result.TargetTitle,
            Is.EqualTo("Example"));
    }

    [Test]
    public void Constructor_StoresOccurrenceCount()
    {
        DuplicateWikilinkResult result =
            new("Example", 5);

        Assert.That(
            result.OccurrenceCount,
            Is.EqualTo(5));
    }

    [TestCase(2, 1)]
    [TestCase(3, 2)]
    [TestCase(5, 4)]
    [TestCase(100, 99)]
    public void RedundantOccurrenceCount_ExcludesFirstOccurrence(
        int occurrenceCount,
        int expected)
    {
        DuplicateWikilinkResult result =
            new("Example", occurrenceCount);

        Assert.That(
            result.RedundantOccurrenceCount,
            Is.EqualTo(expected));
    }

    [TestCase("Mercury (planet)")]
    [TestCase("Category:Example")]
    [TestCase("Example#History")]
    [TestCase("Example (2)")]
    [TestCase("example")]
    public void Constructor_PreservesTargetTitle(
        string targetTitle)
    {
        DuplicateWikilinkResult result =
            new(targetTitle, 2);

        Assert.That(
            result.TargetTitle,
            Is.EqualTo(targetTitle));
    }

    [Test]
    public void Constructor_NullTarget_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new DuplicateWikilinkResult(
                null!, 2));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("\r\n")]
    public void Constructor_WhitespaceTarget_Throws(
        string targetTitle)
    {
        Assert.Throws<ArgumentException>(
            () => new DuplicateWikilinkResult(
                targetTitle, 2));
    }

    [TestCase(-10)]
    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(1)]
    public void Constructor_InvalidOccurrenceCount_Throws(
        int occurrenceCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DuplicateWikilinkResult(
                "Example", occurrenceCount));
    }
}