using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class ProfileCredentialInspectorTests
{
    private InspectionCredentialStore _credentialStore = null!;

    private ProfileCredentialInspector _inspector = null!;

    [SetUp]
    public void SetUp()
    {
        _credentialStore = new InspectionCredentialStore();

        _inspector = new ProfileCredentialInspector(
            _credentialStore);
    }

    [Test]
    public void Constructor_NullProvider_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ProfileCredentialInspector(null!));
    }

    [Test]
    public void Inspect_NullMetadata_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => _inspector.Inspect(null!));
    }

    [Test]
    public void Inspect_MissingCredential_ReturnsMissing()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        ProfileCredentialAssessment result =
            _inspector.Inspect(metadata);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(ProfileCredentialStatus.Missing));

            Assert.That(
                result.HasStoredCredential,
                Is.False);

            Assert.That(
                result.AvailabilityKnown,
                Is.True);
        });
    }

    [Test]
    public void Inspect_ExistingCredential_ReturnsPresentUnverified()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        _credentialStore.ExistingCredentials.Add(
            metadata.CredentialID);

        ProfileCredentialAssessment result =
            _inspector.Inspect(metadata);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    ProfileCredentialStatus.PresentUnverified));

            Assert.That(
                result.HasStoredCredential,
                Is.True);

            Assert.That(
                result.AvailabilityKnown,
                Is.True);
        });
    }

    [Test]
    public void Inspect_UnavailableProvider_ReturnsUnavailable()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        _credentialStore.IsAvailable = false;

        ProfileCredentialAssessment result =
            _inspector.Inspect(metadata);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    ProfileCredentialStatus.ProviderUnavailable));

            Assert.That(
                result.AvailabilityKnown,
                Is.False);

            Assert.That(
                _credentialStore.HasPasswordAttempts,
                Is.Zero);
        });
    }

    [Test]
    public void Inspect_ProviderFailure_ReturnsVerificationFailed()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        _credentialStore.FailingCredentials.Add(
            metadata.CredentialID);

        ProfileCredentialAssessment result =
            _inspector.Inspect(metadata);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Status,
                Is.EqualTo(
                    ProfileCredentialStatus.VerificationFailed));

            Assert.That(
                result.AvailabilityKnown,
                Is.False);
        });
    }

    [Test]
    public void Inspect_PreservesProfileIdentity()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                7,
                "ExampleUser");

        ProfileCredentialAssessment result =
            _inspector.Inspect(metadata);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.ProfileID,
                Is.EqualTo(metadata.ID));

            Assert.That(
                result.CredentialID,
                Is.EqualTo(metadata.CredentialID));

            Assert.That(
                result.Username,
                Is.EqualTo(metadata.Username));
        });
    }

    [Test]
    public void Inspect_EmptyCredentialID_Throws()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        metadata.CredentialID = Guid.Empty;

        Assert.Throws<ArgumentException>(
            () => _inspector.Inspect(metadata));

        Assert.That(
            _credentialStore.HasPasswordAttempts,
            Is.Zero);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Inspect_InvalidProfileID_Throws(int id)
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        metadata.ID = id;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => _inspector.Inspect(metadata));
    }

    [Test]
    public void InspectAll_EmptyDocument_ReturnsEmptyResults()
    {
        ProfileStorageDocument document = new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion
        };

        Assert.That(
            _inspector.InspectAll(document),
            Is.Empty);
    }

    [Test]
    public void InspectAll_MixedCredentials_ReturnsIndividualStatuses()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "FirstUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "SecondUser");

        ProfileMetadata third =
            ProfileMetadataFactory.Create(
                3,
                "ThirdUser");

        _credentialStore.ExistingCredentials.Add(
            first.CredentialID);

        _credentialStore.FailingCredentials.Add(
            second.CredentialID);

        ProfileStorageDocument document = new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion,

            HighestAllocatedProfileID = 3,

            Profiles =
            {
                first,
                second,
                third
            }
        };

        IReadOnlyList<ProfileCredentialAssessment> results =
            _inspector.InspectAll(document);

        Assert.Multiple(() =>
        {
            Assert.That(
                results,
                Has.Count.EqualTo(3));

            Assert.That(
                results[0].Status,
                Is.EqualTo(
                    ProfileCredentialStatus.PresentUnverified));

            Assert.That(
                results[1].Status,
                Is.EqualTo(
                    ProfileCredentialStatus.VerificationFailed));

            Assert.That(
                results[2].Status,
                Is.EqualTo(
                    ProfileCredentialStatus.Missing));

            Assert.That(
                _credentialStore.HasPasswordAttempts,
                Is.EqualTo(3));
        });
    }

    [Test]
    public void Inspect_DuplicateUsernames_UsesCredentialIdentity()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "ExampleUser");

        _credentialStore.ExistingCredentials.Add(
            first.CredentialID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _inspector.Inspect(first).Status,
                Is.EqualTo(
                    ProfileCredentialStatus.PresentUnverified));

            Assert.That(
                _inspector.Inspect(second).Status,
                Is.EqualTo(
                    ProfileCredentialStatus.Missing));
        });
    }

    [Test]
    public void Inspect_DoesNotModifyMetadata()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser",
                "Settings.xml",
                "Original notes");

        Guid credentialId = metadata.CredentialID;
        Guid revisionId = metadata.RevisionID;

        _inspector.Inspect(metadata);

        Assert.Multiple(() =>
        {
            Assert.That(
                metadata.CredentialID,
                Is.EqualTo(credentialId));

            Assert.That(
                metadata.RevisionID,
                Is.EqualTo(revisionId));

            Assert.That(
                metadata.Username,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                metadata.DefaultSettings,
                Is.EqualTo("Settings.xml"));

            Assert.That(
                metadata.Notes,
                Is.EqualTo("Original notes"));
        });
    }

    [Test]
    public void Inspect_DoesNotRetrieveOrModifyPasswords()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        _credentialStore.ExistingCredentials.Add(
            metadata.CredentialID);

        _inspector.Inspect(metadata);

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentialStore.GetPasswordAttempts,
                Is.Zero);

            Assert.That(
                _credentialStore.SetPasswordAttempts,
                Is.Zero);

            Assert.That(
                _credentialStore.DeletePasswordAttempts,
                Is.Zero);

            Assert.That(
                _credentialStore.ExistingCredentials,
                Does.Contain(metadata.CredentialID));
        });
    }

    private sealed class InspectionCredentialStore
        : ICredentialStore
    {
        public bool IsAvailable { get; set; } = true;

        public HashSet<Guid> ExistingCredentials { get; } =
            new();

        public HashSet<Guid> FailingCredentials { get; } =
            new();

        public int HasPasswordAttempts { get; private set; }

        public int GetPasswordAttempts { get; private set; }

        public int SetPasswordAttempts { get; private set; }

        public int DeletePasswordAttempts { get; private set; }

        public bool HasPassword(Guid credentialId)
        {
            HasPasswordAttempts++;

            if (FailingCredentials.Contains(credentialId))
            {
                throw new IOException(
                    "Simulated credential provider failure.");
            }

            return ExistingCredentials.Contains(
                credentialId);
        }

        public string? GetPassword(Guid credentialId)
        {
            GetPasswordAttempts++;

            throw new NotSupportedException(
                "Password retrieval is not permitted " +
                "during credential inspection.");
        }

        public void SetPassword(
            Guid credentialId,
            string password)
        {
            SetPasswordAttempts++;

            throw new NotSupportedException(
                "Password modification is not permitted " +
                "during credential inspection.");
        }

        public void DeletePassword(Guid credentialId)
        {
            DeletePasswordAttempts++;

            throw new NotSupportedException(
                "Password deletion is not permitted " +
                "during credential inspection.");
        }
    }
}