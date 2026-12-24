using System;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class ProfileMetadataFactoryTests
{
    [Test]
    public void Create_ValidProfile_PreservesMetadata()
    {
        ProfileMetadata profile =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser",
                "ExampleSettings.xml",
                "Example notes");

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.ID,
                Is.EqualTo(1));

            Assert.That(
                profile.Username,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                profile.DefaultSettings,
                Is.EqualTo("ExampleSettings.xml"));

            Assert.That(
                profile.Notes,
                Is.EqualTo("Example notes"));

            Assert.That(
                profile.CredentialID,
                Is.Not.EqualTo(Guid.Empty));
        });
    }

    [Test]
    public void Create_MultipleProfiles_AssignsUniqueCredentialIDs()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "ExampleUser");

        Assert.That(
            first.CredentialID,
            Is.Not.EqualTo(second.CredentialID));
    }

    [Test]
    public void Create_ReusedNumericID_AssignsNewCredentialID()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "FirstUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                1,
                "SecondUser");

        Assert.Multiple(() =>
        {
            Assert.That(
                first.ID,
                Is.EqualTo(second.ID));

            Assert.That(
                first.CredentialID,
                Is.Not.EqualTo(second.CredentialID));
        });
    }

    [Test]
    public void Create_OptionalMetadata_DefaultsToEmptyStrings()
    {
        ProfileMetadata profile =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.DefaultSettings,
                Is.Empty);

            Assert.That(
                profile.Notes,
                Is.Empty);
        });
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void Create_InvalidProfileID_Throws(
        int profileId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ProfileMetadataFactory.Create(
                profileId,
                "ExampleUser"));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("   ")]
    public void Create_InvalidUsername_Throws(
        string username)
    {
        Assert.Throws<ArgumentException>(
            () => ProfileMetadataFactory.Create(
                1,
                username));
    }

    [Test]
    public void Create_NullUsername_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => ProfileMetadataFactory.Create(
                1,
                null!));
    }

    [Test]
    public void Create_NullDefaultSettings_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => ProfileMetadataFactory.Create(
                1,
                "ExampleUser",
                null!));
    }

    [Test]
    public void Create_NullNotes_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => ProfileMetadataFactory.Create(
                1,
                "ExampleUser",
                string.Empty,
                null!));
    }

    [Test]
    public void ModifyMetadata_PreservesCredentialID()
    {
        ProfileMetadata profile =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        Guid originalCredentialId =
            profile.CredentialID;

        profile.Username = "UpdatedUser";
        profile.Notes = "Updated notes";
        profile.DefaultSettings = "UpdatedSettings.xml";

        Assert.That(
            profile.CredentialID,
            Is.EqualTo(originalCredentialId));
    }

    [Test]
    public void Create_GeneratesNonEmptyRevisionID()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        Assert.That(
            metadata.RevisionID,
            Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void Create_GeneratesUniqueRevisionIDs()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "FirstUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "SecondUser");

        Assert.That(
            first.RevisionID,
            Is.Not.EqualTo(second.RevisionID));
    }

    [Test]
    public void Create_RevisionIDIsIndependentOfCredentialID()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        Assert.That(
            metadata.RevisionID,
            Is.Not.EqualTo(metadata.CredentialID));
    }
}