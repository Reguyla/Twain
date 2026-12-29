using NUnit.Framework;
using Twain.Core.Parse.Shared;

namespace Twain.Tests.Parsing.Shared;

[TestFixture]
public class ProtectedSourceRangeTests
{
    [Test]
    public void End_ReturnsExclusiveEndPosition()
    {
        var range = new ProtectedSourceRange(10, 5);

        Assert.That(range.End, Is.EqualTo(15));
    }

    [TestCase(0, false)]
    [TestCase(9, false)]
    [TestCase(10, true)]
    [TestCase(11, true)]
    [TestCase(14, true)]
    [TestCase(15, false)]
    [TestCase(16, false)]
    public void Contains_RespectsRangeBoundaries(
        int position,
        bool expected)
    {
        var range = new ProtectedSourceRange(10, 5);

        Assert.That(
            range.Contains(position),
            Is.EqualTo(expected));
    }

    [TestCase(0, 5, false)]
    [TestCase(5, 5, false)]
    [TestCase(5, 6, true)]
    [TestCase(10, 1, true)]
    [TestCase(10, 5, true)]
    [TestCase(10, 10, true)]
    [TestCase(11, 2, true)]
    [TestCase(14, 1, true)]
    [TestCase(14, 2, true)]
    [TestCase(15, 1, false)]
    [TestCase(16, 5, false)]
    [TestCase(0, 100, true)]
    public void Overlaps_IdentifiesIntersectingRanges(
        int start,
        int length,
        bool expected)
    {
        var range = new ProtectedSourceRange(10, 5);

        Assert.That(
            range.Overlaps(start, length),
            Is.EqualTo(expected));
    }

    [TestCase(9, false)]
    [TestCase(10, true)]
    [TestCase(12, true)]
    [TestCase(14, true)]
    [TestCase(15, false)]
    public void Overlaps_HandlesInsertionPositions(
        int position,
        bool expected)
    {
        var range = new ProtectedSourceRange(10, 5);

        Assert.That(
            range.Overlaps(position, 0),
            Is.EqualTo(expected));
    }

    [TestCase(-1, 20)]
    [TestCase(10, -1)]
    [TestCase(int.MinValue, 5)]
    public void Overlaps_RejectsInvalidRanges(
        int start,
        int length)
    {
        var range = new ProtectedSourceRange(10, 5);

        Assert.That(
            range.Overlaps(start, length),
            Is.False);
    }

    [Test]
    public void Overlaps_HandlesLargeLengths()
    {
        var range = new ProtectedSourceRange(10, 5);

        Assert.That(
            range.Overlaps(5, int.MaxValue),
            Is.True);
    }
}