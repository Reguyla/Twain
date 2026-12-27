using NUnit.Framework;
using Twain.Core.Lists;

namespace Twain.Tests.Lists;

[TestFixture]
public class ListGenerationProcessorTests : RequiresInitialization
{
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&diff=3&oldid=4", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&diff=3&curid=4", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Health_effects_of_chocolate&diff=4018&oldid=40182", "Health effects of chocolate")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&action=history", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&action=edit", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&oldid=5", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Science%20%28journal%29&action=history", "Science (journal)")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Wikipedia:AutoWikiBrowser/Sandbox&action=edit", "Wikipedia:AutoWikiBrowser/Sandbox")]
    [TestCase(@"en.wikipedia.org/w/index.php?title=Wikipedia:AutoWikiBrowser/Sandbox&action=edit", "Wikipedia:AutoWikiBrowser/Sandbox")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo#References", "Foo")]
    [TestCase("   Foo", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&pe=1&#Date_on", "Foo")]
    [TestCase("Foo\u200E", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&offset=20130214190000&action=history", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/?title=Foo", "Foo")]
    [TestCase(@"https://en.wikipedia.org/wiki/Foo", "Foo")]
    [TestCase(@"http://en.wikipedia.org/wiki/Foo", "Foo")]
    [TestCase(@"//en.wikipedia.org/w/index.php?title=Foo&action=history", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&redirect=no", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Foo&type=revision&diff=75558108&oldid=65316243", "Foo")]
    [TestCase("#[[Foo]]", "#[[Foo]]")]
    [TestCase("Foo#bar", "Foo")]
    [TestCase(@"https://en.wikipedia.org/w/index.php?title=Sandeep+Nayak&diff=prev&oldid=1320026009", "Sandeep Nayak")]
    public void NormalizeTitle(
        string input,
        string expected)
    {
        Assert.That(
            ListGenerationProcessor.NormalizeTitle(input),
            Is.EqualTo(expected));
    }
}