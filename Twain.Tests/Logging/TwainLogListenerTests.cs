using System;
using NUnit.Framework;
using Twain.Core.Logging;

namespace Twain.Tests.Logging;

/// <summary>
/// Tests the framework-independent article logging functionality.
/// </summary>
[TestFixture]
public class TwainLogListenerTests
{
    [Test]
    public void Constructor_StoresArticleTitle()
    {
        TwainLogListener listener = new("Example article");

        Assert.That(listener.ArticleTitle, Is.EqualTo("Example article"));
    }

    [Test]
    public void Constructor_InitializesEmptyLog()
    {
        TwainLogListener listener = new("Example article");

        Assert.Multiple(() =>
        {
            Assert.That(listener.Skipped, Is.False);
            Assert.That(listener.SkipReason, Is.Empty);
            Assert.That(listener.SkippedBy, Is.Empty);
            Assert.That(listener.TimeStamp, Is.Empty);
            Assert.That(listener.LogMessages, Is.Empty);
        });
    }

    [Test]
    public void Write_StoresMessage()
    {
        TwainLogListener listener = new("Example article");

        listener.Write("Updated references");

        Assert.That(
            listener.LogMessages,
            Is.EqualTo("Updated references"));
    }

    [Test]
    public void Write_PrependsMostRecentMessage()
    {
        TwainLogListener listener = new("Example article");

        listener.Write("First action");
        listener.Write("Second action");

        Assert.That(
            listener.LogMessages,
            Is.EqualTo(
                "Second action" +
                Environment.NewLine +
                "First action"));
    }

    [Test]
    public void WriteLine_IncludesSender()
    {
        TwainLogListener listener = new("Example article");

        listener.WriteLine("Updated references", "Twain");

        Assert.That(
            listener.LogMessages,
            Is.EqualTo("Twain: Updated references"));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void WriteLine_IgnoresEmptyMessages(string message)
    {
        TwainLogListener listener = new("Example article");

        listener.WriteLine(message, "Twain");

        Assert.That(listener.LogMessages, Is.Empty);
    }

    [Test]
    public void UserSkipped_RecordsSkipInformation()
    {
        TwainLogListener listener = new("Example article");

        listener.UserSkipped();

        Assert.Multiple(() =>
        {
            Assert.That(listener.Skipped, Is.True);
            Assert.That(listener.SkippedBy, Is.EqualTo("User"));
            Assert.That(
                listener.SkipReason,
                Is.EqualTo("Clicked skip"));
            Assert.That(
                listener.LogMessages,
                Is.EqualTo("User: Clicked skip"));
        });
    }

    [Test]
    public void TwainSkipped_RecordsSkipInformation()
    {
        TwainLogListener listener = new("Example article");

        listener.TwainSkipped("No changes");

        Assert.Multiple(() =>
        {
            Assert.That(listener.Skipped, Is.True);
            Assert.That(listener.SkippedBy, Is.EqualTo("Twain"));
            Assert.That(listener.SkipReason, Is.EqualTo("No changes"));
            Assert.That(
                listener.LogMessages,
                Is.EqualTo("Twain: No changes"));
        });
    }

    [Test]
    public void PluginSkipped_RecordsSkipInformation()
    {
        TwainLogListener listener = new("Example article");

        listener.PluginSkipped();

        Assert.Multiple(() =>
        {
            Assert.That(listener.Skipped, Is.True);
            Assert.That(listener.SkippedBy, Is.EqualTo("Plugin"));
            Assert.That(
                listener.SkipReason,
                Is.EqualTo("Plugin sent skip event"));
        });
    }

    [Test]
    public void Skip_PreservesPreviousMessages()
    {
        TwainLogListener listener = new("Example article");

        listener.Write("Article loaded");
        listener.TwainSkipped("No changes");

        Assert.That(
            listener.LogMessages,
            Is.EqualTo(
                "Twain: No changes" +
                Environment.NewLine +
                "Article loaded"));
    }

    [Test]
    public void DateStamp_RecordsTimestamp()
    {
        TwainLogListener listener = new("Example article");

        listener.DateStamp();

        Assert.That(listener.TimeStamp, Is.Not.Empty);
    }

    [Test]
    public void Output_PlainText_ReturnsArticleTitle()
    {
        TwainLogListener listener = new("Example article");

        Assert.That(
            listener.Output(LogFileType.PlainText),
            Is.EqualTo("Example article"));
    }

    [Test]
    public void Output_WikiText_ReturnsWikiLink()
    {
        TwainLogListener listener = new("Example article");

        Assert.That(
            listener.Output(LogFileType.WikiText),
            Is.EqualTo("#[[:Example article]]"));
    }

    [Test]
    public void Output_AnnotatedWikiText_IncludesProcessingMessages()
    {
        TwainLogListener listener = new("Example article");

        listener.DateStamp();
        listener.Write("Updated references");

        string output = listener.Output(
            LogFileType.AnnotatedWikiText);

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("[[Example article]]"));
            Assert.That(output, Does.Contain(listener.TimeStamp));
            Assert.That(output, Does.Contain("Updated references"));
        });
    }

    [Test]
    public void Output_AnnotatedWikiText_IncludesSkipInformation()
    {
        TwainLogListener listener = new("Example article");

        listener.DateStamp();
        listener.TwainSkipped("No changes");

        string output = listener.Output(
            LogFileType.AnnotatedWikiText);

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("[[Example article]]"));
            Assert.That(output, Does.Contain("'''Skipped''' by: Twain"));
            Assert.That(output, Does.Contain("Skip reason: No changes"));
        });
    }

    [Test]
    public void Output_InvalidFormat_ThrowsArgumentOutOfRangeException()
    {
        TwainLogListener listener = new("Example article");

        Assert.Throws<ArgumentOutOfRangeException>(
            () => listener.Output((LogFileType)999));
    }

    [Test]
    public void TraceListener_SkippedArticle_RecordsSkipInformation()
    {
        TwainLogListener listener = new("Example article");
        IMyTraceListener trace = listener;

        trace.SkippedArticle("General fixes", "No changes");

        Assert.Multiple(() =>
        {
            Assert.That(listener.Skipped, Is.True);
            Assert.That(listener.SkippedBy, Is.EqualTo("General fixes"));
            Assert.That(listener.SkipReason, Is.EqualTo("No changes"));
        });
    }

    [Test]
    public void TraceListener_SkippedArticleBadTag_RecordsReason()
    {
        TwainLogListener listener = new("Example article");
        IMyTraceListener trace = listener;

        trace.SkippedArticleBadTag("Twain", "Example article", 0);

        Assert.Multiple(() =>
        {
            Assert.That(listener.Skipped, Is.True);
            Assert.That(listener.SkipReason, Is.EqualTo("Bad tag"));
        });
    }

    [Test]
    public void TraceListener_SkippedArticleRedlink_RecordsReason()
    {
        TwainLogListener listener = new("Example article");
        IMyTraceListener trace = listener;

        trace.SkippedArticleRedlink("Twain", "Example article", 0);

        Assert.Multiple(() =>
        {
            Assert.That(listener.Skipped, Is.True);
            Assert.That(
                listener.SkipReason,
                Is.EqualTo("Red link (article deleted)"));
        });
    }

    [TestCase(false, "Twain: Updated references")]
    [TestCase(true, "")]
    public void TraceListener_WriteArticleActionLine_RespectsVerboseOnly(
        bool verboseOnly,
        string expected)
    {
        TwainLogListener listener = new("Example article");
        IMyTraceListener trace = listener;

        trace.WriteArticleActionLine(
            "Updated references",
            "Twain",
            verboseOnly);

        Assert.That(listener.LogMessages, Is.EqualTo(expected));
    }

    [TestCase(false, "Processing action")]
    [TestCase(true, "")]
    public void TraceListener_WriteBulletedLine_RespectsVerboseOnly(
        bool verboseOnly,
        string expected)
    {
        TwainLogListener listener = new("Example article");
        IMyTraceListener trace = listener;

        trace.WriteBulletedLine(
            "Processing action",
            false,
            verboseOnly);

        Assert.That(listener.LogMessages, Is.EqualTo(expected));
    }

    [Test]
    public void TraceListener_WriteTemplateAdded_RecordsTemplate()
    {
        TwainLogListener listener = new("Example article");
        IMyTraceListener trace = listener;

        trace.WriteTemplateAdded("Example", "Twain");

        Assert.That(
            listener.LogMessages,
            Is.EqualTo("Twain: {{Example}} added"));
    }

    [Test]
    public void TraceListener_WriteLine_RecordsMessage()
    {
        TwainLogListener listener = new("Example article");
        IMyTraceListener trace = listener;

        trace.WriteLine("Article processed");

        Assert.That(
            listener.LogMessages,
            Is.EqualTo("Article processed"));
    }
}