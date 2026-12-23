using System;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class ProfileIdAllocatorTests
{
    [Test]
    public void Allocate_EmptyDocument_ReturnsOne()
    {
        ProfileStorageDocument document =
            CreateDocument();

        int id = ProfileIdAllocator.Allocate(document);

        Assert.Multiple(() =>
        {
            Assert.That(id, Is.EqualTo(1));

            Assert.That(
                document.HighestAllocatedProfileID,
                Is.EqualTo(1));
        });
    }

    [Test]
    public void Allocate_MultipleCalls_ReturnSequentialIdentifiers()
    {
        ProfileStorageDocument document =
            CreateDocument();

        int first = ProfileIdAllocator.Allocate(document);
        int second = ProfileIdAllocator.Allocate(document);
        int third = ProfileIdAllocator.Allocate(document);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(1));
            Assert.That(second, Is.EqualTo(2));
            Assert.That(third, Is.EqualTo(3));

            Assert.That(
                document.HighestAllocatedProfileID,
                Is.EqualTo(3));
        });
    }

    [Test]
    public void Allocate_ExistingProfiles_UsesHighestIdentifier()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles.Add(
            new ProfileMetadata
            {
                ID = 2,
                Username = "FirstUser"
            });

        document.Profiles.Add(
            new ProfileMetadata
            {
                ID = 15,
                Username = "SecondUser"
            });

        int id = ProfileIdAllocator.Allocate(document);

        Assert.Multiple(() =>
        {
            Assert.That(id, Is.EqualTo(16));

            Assert.That(
                document.HighestAllocatedProfileID,
                Is.EqualTo(16));
        });
    }

    [Test]
    public void Allocate_DeletedProfile_DoesNotReuseIdentifier()
    {
        ProfileStorageDocument document =
            CreateDocument();

        int firstId =
            ProfileIdAllocator.Allocate(document);

        document.Profiles.Add(
            new ProfileMetadata
            {
                ID = firstId,
                Username = "FirstUser"
            });

        document.Profiles.Clear();

        int secondId =
            ProfileIdAllocator.Allocate(document);

        Assert.That(
            secondId,
            Is.EqualTo(2));
    }

    [Test]
    public void Allocate_HighestAllocatedIdentifierExceedsExistingProfiles()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.HighestAllocatedProfileID = 20;

        document.Profiles.Add(
            new ProfileMetadata
            {
                ID = 5,
                Username = "ExampleUser"
            });

        int id = ProfileIdAllocator.Allocate(document);

        Assert.That(
            id,
            Is.EqualTo(21));
    }

    [Test]
    public void Allocate_AllProfilesDeleted_ContinuesAllocation()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.HighestAllocatedProfileID = 50;

        int id = ProfileIdAllocator.Allocate(document);

        Assert.That(
            id,
            Is.EqualTo(51));
    }

    [Test]
    public void Allocate_NullDocument_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => ProfileIdAllocator.Allocate(null!));
    }

    [Test]
    public void Allocate_NegativeHighestIdentifier_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.HighestAllocatedProfileID = -1;

        Assert.Throws<InvalidOperationException>(
            () => ProfileIdAllocator.Allocate(document));
    }

    [Test]
    public void Allocate_MaximumIdentifier_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.HighestAllocatedProfileID =
            int.MaxValue;

        Assert.Throws<InvalidOperationException>(
            () => ProfileIdAllocator.Allocate(document));
    }

    [Test]
    public void Allocate_MaximumExistingProfileIdentifier_Throws()
    {
        ProfileStorageDocument document =
            CreateDocument();

        document.Profiles.Add(
            new ProfileMetadata
            {
                ID = int.MaxValue,
                Username = "ExampleUser"
            });

        Assert.Throws<InvalidOperationException>(
            () => ProfileIdAllocator.Allocate(document));
    }

    private static ProfileStorageDocument CreateDocument() =>
        new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion
        };
}