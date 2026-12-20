using NUnit.Framework;
using Twain.Core;

namespace Twain.Tests;

[TestFixture]
public class ToolsFileWritingTests
{
    private string _testDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "TwainTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_testDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_testDirectory))
            Directory.Delete(_testDirectory, recursive: true);
    }

    [Test]
    public void WriteTextFile_AbsolutePath_CreatesFile()
    {
        string file = Path.Combine(_testDirectory, "test.txt");

        Tools.WriteTextFile("Example text", file, false);

        Assert.That(File.Exists(file), Is.True);
        Assert.That(File.ReadAllText(file), Is.EqualTo("Example text"));
    }

    [Test]
    public void WriteTextFile_RelativePath_UsesApplicationBaseDirectory()
    {
        string fileName = $"TwainTest-{Guid.NewGuid():N}.txt";

        string expectedPath = Path.Combine(
            AppContext.BaseDirectory,
            fileName);

        try
        {
            Tools.WriteTextFile("Relative path test", fileName, false);

            Assert.That(File.Exists(expectedPath), Is.True);
            Assert.That(
                File.ReadAllText(expectedPath),
                Is.EqualTo("Relative path test"));
        }
        finally
        {
            if (File.Exists(expectedPath))
                File.Delete(expectedPath);
        }
    }

    [Test]
    public void WriteTextFile_Append_PreservesExistingContent()
    {
        string file = Path.Combine(_testDirectory, "append.txt");

        Tools.WriteTextFile("First", file, false);
        Tools.WriteTextFile("Second", file, true);

        Assert.That(
            File.ReadAllText(file),
            Is.EqualTo("FirstSecond"));
    }

    [Test]
    public void WriteTextFile_Overwrite_ReplacesExistingContent()
    {
        string file = Path.Combine(_testDirectory, "overwrite.txt");

        Tools.WriteTextFile("Original content", file, false);
        Tools.WriteTextFile("Replacement", file, false);

        Assert.That(
            File.ReadAllText(file),
            Is.EqualTo("Replacement"));
    }

    [Test]
    public void WriteTextFileAbsolutePath_CreatesFile()
    {
        string file = Path.Combine(_testDirectory, "absolute.txt");

        Tools.WriteTextFileAbsolutePath("Absolute path test", file, false);

        Assert.That(File.Exists(file), Is.True);
        Assert.That(
            File.ReadAllText(file),
            Is.EqualTo("Absolute path test"));
    }
}