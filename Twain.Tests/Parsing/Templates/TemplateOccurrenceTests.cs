using NUnit.Framework;
using Twain.Core.Parse.Templates;

namespace Twain.Tests.Parsing.Templates;

[TestFixture]
public class TemplateOccurrenceTests
{
    [Test]
    public void TemplateParameter_PreservesNamedParameter()
    {
        const string text = "| name = Smith ";

        var parameter = new TemplateParameter(
            " name ",
            " Smith ",
            text,
            10,
            11,
            18,
            1);

        Assert.That(parameter.IsNamed, Is.True);
        Assert.That(parameter.IsPositional, Is.False);
        Assert.That(parameter.Name, Is.EqualTo("name"));
        Assert.That(parameter.RawName, Is.EqualTo(" name "));
        Assert.That(parameter.RawValue, Is.EqualTo(" Smith "));
        Assert.That(parameter.RawText, Is.EqualTo(text));
        Assert.That(parameter.Start, Is.EqualTo(10));
        Assert.That(parameter.Length, Is.EqualTo(text.Length));
        Assert.That(parameter.End, Is.EqualTo(25));
        Assert.That(parameter.NameStart, Is.EqualTo(11));
        Assert.That(parameter.NameLength, Is.EqualTo(6));
        Assert.That(parameter.ValueStart, Is.EqualTo(18));
        Assert.That(parameter.ValueLength, Is.EqualTo(7));
        Assert.That(parameter.ValueEnd, Is.EqualTo(25));
        Assert.That(parameter.Ordinal, Is.EqualTo(1));
    }

    [Test]
    public void TemplateParameter_PreservesPositionalParameter()
    {
        var parameter = new TemplateParameter(
            null,
            "Example",
            "|Example",
            20,
            null,
            21,
            2);

        Assert.That(parameter.IsNamed, Is.False);
        Assert.That(parameter.IsPositional, Is.True);
        Assert.That(parameter.Name, Is.Null);
        Assert.That(parameter.NameStart, Is.Null);
        Assert.That(parameter.NameLength, Is.Zero);
        Assert.That(parameter.RawValue, Is.EqualTo("Example"));
        Assert.That(parameter.Ordinal, Is.EqualTo(2));
        Assert.That(parameter.End, Is.EqualTo(28));
    }

    [Test]
    public void TemplateParameter_PreservesEmptyNamedValue()
    {
        var parameter = new TemplateParameter(
            "group",
            string.Empty,
            "|group=",
            10,
            11,
            17,
            1);

        Assert.That(parameter.IsNamed, Is.True);
        Assert.That(parameter.Name, Is.EqualTo("group"));
        Assert.That(parameter.RawValue, Is.Empty);
        Assert.That(parameter.ValueLength, Is.Zero);
        Assert.That(parameter.ValueEnd, Is.EqualTo(17));
    }

    [Test]
    public void TemplateParameter_DistinguishesEmptyExplicitName()
    {
        var parameter = new TemplateParameter(
            string.Empty,
            "value",
            "|=value",
            10,
            11,
            12,
            1);

        Assert.That(parameter.IsNamed, Is.True);
        Assert.That(parameter.IsPositional, Is.False);
        Assert.That(parameter.Name, Is.Empty);
        Assert.That(parameter.NameLength, Is.Zero);
    }

    [Test]
    public void TemplateOccurrence_PreservesOriginalName()
    {
        const string text = "{{ Reflist }}";

        var occurrence = new TemplateOccurrence(
            " Reflist ",
            text,
            10,
            12,
            Array.Empty<TemplateParameter>());

        Assert.That(occurrence.RawName, Is.EqualTo(" Reflist "));
        Assert.That(occurrence.Name, Is.EqualTo("Reflist"));
        Assert.That(occurrence.RawText, Is.EqualTo(text));
        Assert.That(occurrence.Start, Is.EqualTo(10));
        Assert.That(occurrence.Length, Is.EqualTo(text.Length));
        Assert.That(occurrence.End, Is.EqualTo(23));
        Assert.That(occurrence.NameStart, Is.EqualTo(12));
        Assert.That(occurrence.NameLength, Is.EqualTo(9));
        Assert.That(occurrence.NameEnd, Is.EqualTo(21));
        Assert.That(occurrence.ClosingBraceStart, Is.EqualTo(21));
        Assert.That(occurrence.HasParameters, Is.False);
    }

    [Test]
    public void TemplateOccurrence_PreservesDuplicateParameters()
    {
        const string text =
            "{{Reflist|group=note|group=source}}";

        var first = new TemplateParameter(
            "group",
            "note",
            "|group=note",
            9,
            10,
            16,
            1);

        var second = new TemplateParameter(
            "group",
            "source",
            "|group=source",
            20,
            21,
            27,
            2);

        var occurrence = new TemplateOccurrence(
            "Reflist",
            text,
            0,
            2,
            new[] { first, second });

        var groups = occurrence.GetNamedParameters("group");

        Assert.That(occurrence.HasParameters, Is.True);
        Assert.That(occurrence.Parameters.Count, Is.EqualTo(2));
        Assert.That(groups.Count, Is.EqualTo(2));
        Assert.That(groups[0].RawValue, Is.EqualTo("note"));
        Assert.That(groups[1].RawValue, Is.EqualTo("source"));
        Assert.That(groups[0].Ordinal, Is.EqualTo(1));
        Assert.That(groups[1].Ordinal, Is.EqualTo(2));
    }

    [Test]
    public void TemplateOccurrence_UsesCaseSensitiveParameterNames()
    {
        var lower = new TemplateParameter(
            "group",
            "note",
            "|group=note",
            9,
            10,
            16,
            1);

        var upper = new TemplateParameter(
            "Group",
            "source",
            "|Group=source",
            20,
            21,
            27,
            2);

        var occurrence = new TemplateOccurrence(
            "Reflist",
            "{{Reflist|group=note|Group=source}}",
            0,
            2,
            new[] { lower, upper });

        Assert.That(
            occurrence.GetNamedParameters("group").Count,
            Is.EqualTo(1));

        Assert.That(
            occurrence.GetNamedParameters("Group").Count,
            Is.EqualTo(1));

        Assert.That(
            occurrence.GetNamedParameters("GROUP"),
            Is.Empty);
    }

    [Test]
    public void TemplateOccurrence_PreservesUnnormalizedNames()
    {
        const string text = "{{Template:reference_list}}";

        var occurrence = new TemplateOccurrence(
            "Template:reference_list",
            text,
            0,
            2,
            Array.Empty<TemplateParameter>());

        Assert.That(
            occurrence.Name,
            Is.EqualTo("Template:reference_list"));
    }

    [Test]
    public void TemplateOccurrence_ReturnsEmptyForMissingParameter()
    {
        var occurrence = new TemplateOccurrence(
            "Reflist",
            "{{Reflist}}",
            0,
            2,
            Array.Empty<TemplateParameter>());

        Assert.That(
            occurrence.GetNamedParameters("refs"),
            Is.Empty);
    }
}