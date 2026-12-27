using NUnit.Framework;
using System;
using System.Linq;
using Twain.Core.Parse.Wikilinks;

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

    [Test]
    public void CountOnlyConstructor_HasNoOccurrenceDetails()
    {
        DuplicateWikilinkResult result =
            new("Example", 3);

        Assert.Multiple(() =>
        {
            Assert.That(result.Occurrences, Is.Empty);
            Assert.That(result.HasOccurrenceDetails, Is.False);
            Assert.That(result.OccurrenceCount, Is.EqualTo(3));
        });
    }

    [Test]
    public void OccurrenceConstructor_DerivesOccurrenceCount()
    {
        DuplicateWikilinkResult result = new(
            "Example",
            new[]
            {
            CreateOccurrence(10),
            CreateOccurrence(30),
            CreateOccurrence(50)
            });

        Assert.Multiple(() =>
        {
            Assert.That(result.TargetTitle, Is.EqualTo("Example"));
            Assert.That(result.OccurrenceCount, Is.EqualTo(3));
            Assert.That(result.RedundantOccurrenceCount, Is.EqualTo(2));
            Assert.That(result.Occurrences, Has.Count.EqualTo(3));
            Assert.That(result.HasOccurrenceDetails, Is.True);
        });
    }

    [Test]
    public void OccurrenceConstructor_OrdersByStartIndex()
    {
        DuplicateWikilinkResult result = new(
            "Example",
            new[]
            {
            CreateOccurrence(50),
            CreateOccurrence(10),
            CreateOccurrence(30)
            });

        Assert.That(
            result.Occurrences.Select(
                occurrence => occurrence.StartIndex),
            Is.EqualTo(new[] { 10, 30, 50 }));
    }

    [Test]
    public void OccurrenceConstructor_PreservesOriginalOccurrences()
    {
        WikilinkOccurrence first = CreateOccurrence(10);
        WikilinkOccurrence second = CreateOccurrence(30);

        DuplicateWikilinkResult result = new(
            "Example",
            new[] { first, second });

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Occurrences[0],
                Is.SameAs(first));

            Assert.That(
                result.Occurrences[1],
                Is.SameAs(second));
        });
    }

    [Test]
    public void OccurrenceConstructor_CopiesInputCollection()
    {
        List<WikilinkOccurrence> occurrences =
        [
            CreateOccurrence(10),
        CreateOccurrence(30)
        ];

        DuplicateWikilinkResult result =
            new("Example", occurrences);

        occurrences.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(result.Occurrences, Has.Count.EqualTo(2));
            Assert.That(result.OccurrenceCount, Is.EqualTo(2));
            Assert.That(result.HasOccurrenceDetails, Is.True);
        });
    }

    [Test]
    public void OccurrenceConstructor_CollectionIsReadOnly()
    {
        DuplicateWikilinkResult result = new(
            "Example",
            new[]
            {
            CreateOccurrence(10),
            CreateOccurrence(30)
            });

        IList<WikilinkOccurrence> occurrences =
            (IList<WikilinkOccurrence>)result.Occurrences;

        Assert.Multiple(() =>
        {
            Assert.That(occurrences.IsReadOnly, Is.True);

            Assert.Throws<NotSupportedException>(
                () => occurrences.Add(CreateOccurrence(50)));
        });
    }

    [Test]
    public void OccurrenceConstructor_NullCollection_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new DuplicateWikilinkResult(
                "Example",
                (IEnumerable<WikilinkOccurrence>)null!));
    }

    [Test]
    public void OccurrenceConstructor_EmptyCollection_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new DuplicateWikilinkResult(
                "Example",
                Array.Empty<WikilinkOccurrence>()));
    }

    [Test]
    public void OccurrenceConstructor_SingleOccurrence_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new DuplicateWikilinkResult(
                "Example",
                new[] { CreateOccurrence(10) }));
    }

    [Test]
    public void OccurrenceConstructor_NullEntry_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new DuplicateWikilinkResult(
                "Example",
                new WikilinkOccurrence[]
                {
                CreateOccurrence(10),
                null!
                }));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void OccurrenceConstructor_InvalidTargetTitle_Throws(
        string targetTitle)
    {
        Assert.Throws<ArgumentException>(
            () => new DuplicateWikilinkResult(
                targetTitle,
                new[]
                {
                CreateOccurrence(10),
                CreateOccurrence(30)
                }));
    }

    [Test]
    public void OccurrenceConstructor_NullTargetTitle_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new DuplicateWikilinkResult(
                null!,
                new[]
                {
                CreateOccurrence(10),
                CreateOccurrence(30)
                }));
    }

    private static WikilinkOccurrence CreateOccurrence(
        int startIndex)
    {
        return new WikilinkOccurrence
        {
            OriginalText = "[[Example]]",
            OriginalTarget = "Example",
            TargetTitle = "Example",
            StartIndex = startIndex,
            TargetStartIndex = startIndex + 2,
            LinkKind = WikilinkKind.Local
        };
    }
}