using NUnit.Framework;
using Twain.Core.Parse.Templates;

namespace Twain.Tests.Parsing.Templates;

[TestFixture]
public class TemplateNameResolverTests
{
    [TestCase("Reflist", "Reflist")]
    [TestCase("reflist", "Reflist")]
    [TestCase("REFLIST", "REFLIST")]
    [TestCase(" Reflist ", "Reflist")]
    [TestCase("cite book", "Cite book")]
    [TestCase("cite_book", "Cite book")]
    [TestCase("cite__book", "Cite book")]
    [TestCase("__cite_book__", "Cite book")]
    [TestCase("cite   book", "Cite book")]
    [TestCase("Cite BOOK", "Cite BOOK")]
    [TestCase("éxample", "Éxample")]
    [TestCase("例", "例")]
    public void Resolve_NormalizesTemplateNames(
        string rawName,
        string expected)
    {
        var result =
            TemplateNameResolver.Resolve(rawName);

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.Status,
            Is.EqualTo(
                TemplateNameResolutionStatus.Resolved));

        Assert.That(
            result.NormalizedName,
            Is.EqualTo(expected));

        Assert.That(
            result.RawName,
            Is.EqualTo(rawName));
    }

    [TestCase("Template:Reflist")]
    [TestCase("template:reflist")]
    [TestCase("TEMPLATE:Reflist")]
    [TestCase("Template : Reflist")]
    [TestCase("Template:_Reflist")]
    public void Resolve_RemovesTemplateNamespace(
        string rawName)
    {
        var result =
            TemplateNameResolver.Resolve(rawName);

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.NormalizedName,
            Is.EqualTo("Reflist"));

        Assert.That(
            result.HadExplicitTemplateNamespace,
            Is.True);
    }

    [TestCase("Vorlage:Beispiel", "Beispiel")]
    [TestCase("vorlage:beispiel", "Beispiel")]
    [TestCase("Template:beispiel", "Beispiel")]
    public void Resolve_SupportsLocalizedNamespaceAliases(
        string rawName,
        string expected)
    {
        var options =
            new TemplateNameResolutionOptions
            {
                TemplateNamespaceAliases =
                    new[] { "Template", "Vorlage" }
            };

        var result =
            TemplateNameResolver.Resolve(
                rawName,
                options);

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.NormalizedName,
            Is.EqualTo(expected));

        Assert.That(
            result.HadExplicitTemplateNamespace,
            Is.True);
    }

    [Test]
    public void Resolve_SupportsCaseSensitiveWikis()
    {
        var options =
            new TemplateNameResolutionOptions
            {
                CapitalizeFirstLetter = false
            };

        var result =
            TemplateNameResolver.Resolve(
                "reflist",
                options);

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.NormalizedName,
            Is.EqualTo("reflist"));
    }

    [Test]
    public void Resolve_DoesNotNormalizeEntireNameCase()
    {
        var first =
            TemplateNameResolver.Resolve("Reflist");

        var second =
            TemplateNameResolver.Resolve("REFLIST");

        Assert.That(
            first.NormalizedName,
            Is.Not.EqualTo(second.NormalizedName));
    }

    [TestCase("Ref<!-- comment -->list")]
    [TestCase("<!-- comment -->Reflist")]
    [TestCase("Reflist<!-- comment -->")]
    [TestCase("Template:Ref<!-- comment -->list")]
    [TestCase("Tem<!-- comment -->plate:Reflist")]
    public void Resolve_RemovesCommentsFromNames(
        string rawName)
    {
        var result =
            TemplateNameResolver.Resolve(rawName);

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.NormalizedName,
            Is.EqualTo("Reflist"));

        Assert.That(
            result.RawName,
            Is.EqualTo(rawName));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("___")]
    [TestCase("<!-- comment -->")]
    [TestCase("Template:")]
    [TestCase("Template:___")]
    public void Resolve_RecognizesEmptyNames(
        string rawName)
    {
        var result =
            TemplateNameResolver.Resolve(rawName);

        Assert.That(result.IsResolved, Is.False);

        Assert.That(
            result.Status,
            Is.EqualTo(
                TemplateNameResolutionStatus.Empty));

        Assert.That(result.NormalizedName, Is.Null);
    }

    [TestCase("{{Example}}")]
    [TestCase("{{{argument}}}")]
    [TestCase("Prefix{{Example}}")]
    [TestCase("Template:{{Example}}")]
    public void Resolve_RecognizesDynamicNames(
        string rawName)
    {
        var result =
            TemplateNameResolver.Resolve(rawName);

        Assert.That(result.IsResolved, Is.False);

        Assert.That(
            result.Status,
            Is.EqualTo(
                TemplateNameResolutionStatus.Dynamic));

        Assert.That(result.NormalizedName, Is.Null);
    }

    [TestCase(":Article")]
    [TestCase("User:Example")]
    [TestCase("Wikipedia:Example")]
    [TestCase("Category:Example")]
    [TestCase("subst:Example")]
    [TestCase("safesubst:Example")]
    [TestCase("#if:Example")]
    [TestCase("#invoke:Example")]
    [TestCase("Example#Section")]
    [TestCase("Example|Other")]
    [TestCase("[[Example]]")]
    [TestCase("<nowiki>Example</nowiki>")]
    [TestCase("Example<!-- Unclosed")]
    public void Resolve_RecognizesUnsupportedNames(
        string rawName)
    {
        var result =
            TemplateNameResolver.Resolve(rawName);

        Assert.That(result.IsResolved, Is.False);

        Assert.That(
            result.Status,
            Is.EqualTo(
                TemplateNameResolutionStatus.Unsupported));

        Assert.That(result.NormalizedName, Is.Null);
    }

    [TestCase("Reflist", false)]
    [TestCase("reflist", true)]
    [TestCase("Template:Reflist", true)]
    [TestCase(" Reflist ", true)]
    public void Resolve_ReportsNormalization(
        string rawName,
        bool expected)
    {
        var result =
            TemplateNameResolver.Resolve(rawName);

        Assert.That(
            result.WasNormalized,
            Is.EqualTo(expected));
    }

    [Test]
    public void Resolve_DoesNotInferTemplateAliases()
    {
        var reflist =
            TemplateNameResolver.Resolve("Reflist");

        var references =
            TemplateNameResolver.Resolve("References");

        Assert.That(reflist.IsResolved, Is.True);
        Assert.That(references.IsResolved, Is.True);

        Assert.That(
            reflist.NormalizedName,
            Is.Not.EqualTo(references.NormalizedName));
    }

    [Test]
    public void Resolve_SupportsParsedTemplateOccurrences()
    {
        const string input =
            "{{ template:cite_book |title=Example}}";

        var occurrence =
            TemplateOccurrenceParser.Parse(input);

        Assert.That(occurrence, Is.Not.Null);

        var result =
            TemplateNameResolver.Resolve(occurrence!);

        Assert.That(result.IsResolved, Is.True);

        Assert.That(
            result.NormalizedName,
            Is.EqualTo("Cite book"));

        Assert.That(
            result.RawName,
            Is.EqualTo(occurrence!.RawName));

        Assert.That(
            occurrence.RawText,
            Is.EqualTo(input));
    }

    [Test]
    public void Resolve_RejectsNullName()
    {
        Assert.Throws<ArgumentNullException>(
            () => TemplateNameResolver.Resolve(
                (string)null!));
    }

    [Test]
    public void Resolve_RejectsNullOccurrence()
    {
        Assert.Throws<ArgumentNullException>(
            () => TemplateNameResolver.Resolve(
                (TemplateOccurrence)null!));
    }
}