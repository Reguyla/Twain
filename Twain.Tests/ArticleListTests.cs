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
}