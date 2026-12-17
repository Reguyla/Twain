using NUnit.Framework;
using Twain.Core;
using Twain.Core.Lists;

namespace Twain.Tests;

[TestFixture]
public class ArticleListTests : RequiresInitialization
{
    [Test]
    public void RemoveDuplicatesSimple()
    {
        ArticleList articles = new();

        Article first = new("A");

        articles.Add(first);
        articles.Add(new Article("B"));
        articles.Add(new Article("C"));
        articles.Add(new Article("A"));

        Assert.That(articles.RemoveDuplicates(), Is.True);

        Assert.That(articles.Count, Is.EqualTo(3));

        Assert.That(
            articles.Select(article => article.Name),
            Is.EqualTo(new[] { "A", "B", "C" }));

        Assert.That(articles[0], Is.SameAs(first));
    }

    [Test]
    public void RemoveDuplicates10K()
    {
        const int big = 10000;

        ArticleList articles = new();

        Article first = new("1");

        articles.Add(first);

        for (int i = 2; i < big; i++)
            articles.Add(new Article(i.ToString()));

        articles.Add(new Article("1"));

        Assert.That(articles.Count, Is.EqualTo(big));

        Assert.That(articles.RemoveDuplicates(), Is.True);

        Assert.That(articles.Count, Is.EqualTo(big - 1));

        Assert.That(
            articles.Contains(new Article("1")),
            Is.True);

        Assert.That(articles[0], Is.SameAs(first));
    }

    [Test]
    public void RemoveDuplicatesWithoutDuplicates()
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));
        articles.Add(new Article("B"));

        Assert.That(articles.RemoveDuplicates(), Is.False);

        Assert.That(articles.Count, Is.EqualTo(2));
    }

    [Test]
    public void RemoveNonMainArticlesVolume()
    {
        const int big = 500;

        ArticleList articles = new();

        for (int i = 1; i < big; i++)
            articles.Add(new Article(i.ToString()));

        articles.Add(new Article("Talk:Me"));

        List<Article> removed =
            articles.RemoveNonMainArticles();

        Assert.That(
            articles.Count,
            Is.EqualTo(big - 1));

        Assert.That(removed.Count, Is.EqualTo(1));

        Assert.That(
            removed[0].Name,
            Is.EqualTo("Talk:Me"));
    }

    [Test]
    public void RemoveNonMainArticles()
    {
        ArticleList articles = new();

        articles.Add(new Article("One"));
        articles.Add(new Article("Two"));
        articles.Add(new Article("Talk:Three"));
        articles.Add(new Article("Four"));
        articles.Add(new Article("Talk:Five"));
        articles.Add(new Article("Talk:Five2"));
        articles.Add(new Article("Six"));

        List<Article> removed =
            articles.RemoveNonMainArticles();

        Assert.That(articles.Count, Is.EqualTo(4));

        Assert.That(
            articles.Select(article => article.Name),
            Is.EqualTo(new[]
            {
                "One",
                "Two",
                "Four",
                "Six"
            }));

        Assert.That(
            removed.Select(article => article.Name),
            Is.EqualTo(new[]
            {
                "Talk:Three",
                "Talk:Five",
                "Talk:Five2"
            }));
    }

    [Test]
    public void AddRangeAndRemoveDuplicates()
    {
        ArticleList articles = new();

        List<Article> additional = new()
        {
            new Article("A"),
            new Article("B")
        };

        articles.Add(new Article("A"));
        articles.Add(new Article("B"));

        articles.AddRange(additional);
        articles.RemoveDuplicates();

        Assert.That(articles.Count, Is.EqualTo(2));

        additional.Add(new Article("C"));

        articles.AddRange(additional);
        articles.RemoveDuplicates();

        Assert.That(articles.Count, Is.EqualTo(3));

        additional.Add(new Article("C"));
        additional.Add(new Article("C"));
        additional.Add(new Article("C"));
        additional.Add(new Article("C"));

        articles.Add(new Article("D"));

        articles.AddRange(additional);
        articles.RemoveDuplicates();

        Assert.That(articles.Count, Is.EqualTo(4));

        Assert.That(
            articles.Select(article => article.Name),
            Is.EqualTo(new[] { "A", "B", "C", "D" }));
    }

    [Test]
    public void AddRangePreservesDuplicates()
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));

        articles.AddRange(new[]
        {
            new Article("A"),
            new Article("B")
        });

        Assert.That(articles.Count, Is.EqualTo(3));
    }

    [Test]
    public void ToList()
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));
        articles.Add(new Article("B"));

        List<Article> result = articles.ToList();

        Assert.That(result.Count, Is.EqualTo(2));

        Assert.That(
            result.Select(article => article.Name),
            Is.EqualTo(new[] { "A", "B" }));
    }

    [Test]
    public void ToListReturnsIndependentCollection()
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));
        articles.Add(new Article("B"));

        List<Article> result = articles.ToList();

        result.Clear();

        Assert.That(articles.Count, Is.EqualTo(2));
        Assert.That(result, Is.Empty);
    }

    [Test]
    public void RemoveAtIndicesLargeContiguousSelection()
    {
        const int big = 70000;
        const int selected = 5000;

        ArticleList articles = new();

        for (int i = 0; i < big; i++)
            articles.Add(new Article(i.ToString()));

        int removed = articles.RemoveAtIndices(
            Enumerable.Range(big - selected, selected));

        Assert.That(removed, Is.EqualTo(selected));
        Assert.That(articles.Count, Is.EqualTo(big - selected));
        Assert.That(
            articles[articles.Count - 1].Name,
            Is.EqualTo((big - selected - 1).ToString()));
    }

    [Test]
    public void RemoveAtIndicesLargeSingleSelection()
    {
        const int big = 210000;

        ArticleList articles = new();

        for (int i = 0; i < big; i++)
            articles.Add(new Article(i.ToString()));

        int removed = articles.RemoveAtIndices(
            new[] { 35000 });

        Assert.That(removed, Is.EqualTo(1));
        Assert.That(articles.Count, Is.EqualTo(big - 1));
        Assert.That(articles[35000].Name, Is.EqualTo("35001"));
    }

    [TestCase(1, 3)]
    [TestCase(1, 5)]
    public void RemoveAtIndicesNonContiguousSelection(
        int first,
        int second)
    {
        ArticleList articles = new();

        for (int i = 0; i < 10; i++)
            articles.Add(new Article(i.ToString()));

        int removed = articles.RemoveAtIndices(
            new[] { first, second });

        Assert.That(removed, Is.EqualTo(2));
        Assert.That(articles.Count, Is.EqualTo(8));

        Assert.That(
            articles.Contains(new Article(first.ToString())),
            Is.False);

        Assert.That(
            articles.Contains(new Article(second.ToString())),
            Is.False);

        Assert.That(
            articles.Contains(new Article("2")),
            Is.True);
    }

    [Test]
    public void RemoveAtIndicesPreservesUnselectedDuplicates()
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));
        articles.Add(new Article("A"));
        articles.Add(new Article("B"));

        articles.RemoveAtIndices(new[] { 2 });

        Assert.That(articles.Count, Is.EqualTo(2));

        Assert.That(
            articles.Select(article => article.Name),
            Is.EqualTo(new[] { "A", "A" }));
    }

    [Test]
    public void RemoveAtIndicesRemovesCorrectDuplicateOccurrence()
    {
        ArticleList articles = new();

        Article first = new("A");
        Article second = new("A");

        articles.Add(first);
        articles.Add(new Article("B"));
        articles.Add(second);

        articles.RemoveAtIndices(new[] { 2 });

        Assert.That(articles.Count, Is.EqualTo(2));
        Assert.That(articles[0], Is.SameAs(first));
        Assert.That(articles[1].Name, Is.EqualTo("B"));
    }

    [Test]
    public void RemoveAtIndicesAllArticles()
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));
        articles.Add(new Article("B"));
        articles.Add(new Article("C"));

        int removed = articles.RemoveAtIndices(
            new[] { 0, 1, 2 });

        Assert.That(removed, Is.EqualTo(3));
        Assert.That(articles.Count, Is.Zero);
    }

    [Test]
    public void RemoveAtIndicesEmptySelection()
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));

        int removed = articles.RemoveAtIndices(
            Array.Empty<int>());

        Assert.That(removed, Is.Zero);
        Assert.That(articles.Count, Is.EqualTo(1));
    }

    [Test]
    public void RemoveAtIndicesRepeatedIndices()
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));
        articles.Add(new Article("B"));
        articles.Add(new Article("C"));

        int removed = articles.RemoveAtIndices(
            new[] { 1, 1, 1 });

        Assert.That(removed, Is.EqualTo(1));

        Assert.That(
            articles.Select(article => article.Name),
            Is.EqualTo(new[] { "A", "C" }));
    }

    [TestCase(-1)]
    [TestCase(3)]
    public void RemoveAtIndicesInvalidIndexDoesNotModifyList(
        int invalidIndex)
    {
        ArticleList articles = new();

        articles.Add(new Article("A"));
        articles.Add(new Article("B"));
        articles.Add(new Article("C"));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => articles.RemoveAtIndices(
                new[] { 0, invalidIndex }));

        Assert.That(
            articles.Select(article => article.Name),
            Is.EqualTo(new[] { "A", "B", "C" }));
    }


}