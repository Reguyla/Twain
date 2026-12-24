using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileStoreFailureTests
{
    private string _directory = null!;

    private string _filePath = null!;

    private JsonProfileMetadataStore _metadataStore = null!;

    private FaultInjectingProfileMetadataStore
        _faultingMetadataStore = null!;

    private InMemoryCredentialStore _credentialStore = null!;

    private JsonProfileStore _store = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileStoreFailureTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _metadataStore = new JsonProfileMetadataStore(
            _filePath,
            _filePath + ".bak");

        _faultingMetadataStore =
            new FaultInjectingProfileMetadataStore(
                _metadataStore);

        _credentialStore =
            new InMemoryCredentialStore();

        _store = new JsonProfileStore(
            _faultingMetadataStore,
            _credentialStore);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(
                _directory,
                recursive: true);
        }
    }

    [Test]
    public void SaveProfile_NewProfile_MetadataFailure_RemovesCredential()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        _faultingMetadataStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => _store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(profile.ID, Is.EqualTo(-1));

            Assert.That(
                _credentialStore.CredentialCount,
                Is.Zero);

            Assert.That(
                _credentialStore.SetPasswordAttempts,
                Is.EqualTo(1));

            Assert.That(
                _credentialStore.DeletePasswordAttempts,
                Is.EqualTo(1));

            Assert.That(
                File.Exists(_filePath),
                Is.False);
        });
    }

    [Test]
    public void SaveProfile_ExistingProfile_MetadataFailure_RestoresPassword()
    {
        Profile profile = CreateSavedProfile();

        profile.Password = "UpdatedPassword";
        profile.Notes = "Updated notes";

        _faultingMetadataStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => _store.SaveProfile(profile));

        Profile? reloaded =
            _store.GetProfile(profile.ID);

        Assert.Multiple(() =>
        {
            Assert.That(
                reloaded?.Password,
                Is.EqualTo("OriginalPassword"));

            Assert.That(
                reloaded?.Notes,
                Is.EqualTo("Original notes"));

            Assert.That(
                _credentialStore.CredentialCount,
                Is.EqualTo(1));
        });
    }

    [Test]
    public void SaveProfile_ExistingProfileWithoutPassword_Failure_RemovesNewCredential()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        profile.Password = "NewPassword";

        _faultingMetadataStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => _store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentialStore.CredentialCount,
                Is.Zero);

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.Empty);

            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);
        });
    }

    [Test]
    public void SaveProfile_UnchangedPassword_MetadataFailure_DoesNotRewriteCredential()
    {
        Profile profile = CreateSavedProfile();

        int originalSetAttempts =
            _credentialStore.SetPasswordAttempts;

        int originalDeleteAttempts =
            _credentialStore.DeletePasswordAttempts;

        profile.Notes = "Updated notes";

        _faultingMetadataStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => _store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentialStore.SetPasswordAttempts,
                Is.EqualTo(originalSetAttempts));

            Assert.That(
                _credentialStore.DeletePasswordAttempts,
                Is.EqualTo(originalDeleteAttempts));

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [Test]
    public void SaveProfile_CredentialWriteFailure_DoesNotPersistMetadata()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        _credentialStore.SetPasswordException =
            new IOException("Simulated credential failure.");

        Assert.Throws<IOException>(
            () => _store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(profile.ID, Is.EqualTo(-1));

            Assert.That(
                _faultingMetadataStore.SaveAttempts,
                Is.Zero);

            Assert.That(
                _credentialStore.CredentialCount,
                Is.Zero);

            Assert.That(
                File.Exists(_filePath),
                Is.False);
        });
    }

    [Test]
    public void SaveProfile_CredentialReadFailure_DoesNotModifyStorage()
    {
        Profile profile = CreateSavedProfile();

        string originalJson =
            File.ReadAllText(_filePath);

        int originalSaveAttempts =
            _faultingMetadataStore.SaveAttempts;

        int originalSetAttempts =
            _credentialStore.SetPasswordAttempts;

        profile.Password = "UpdatedPassword";

        _credentialStore.GetPasswordException =
            new IOException("Simulated credential read failure.");

        Assert.Throws<IOException>(
            () => _store.SaveProfile(profile));

        _credentialStore.GetPasswordException = null;

        Assert.Multiple(() =>
        {
            Assert.That(
                _faultingMetadataStore.SaveAttempts,
                Is.EqualTo(originalSaveAttempts));

            Assert.That(
                _credentialStore.SetPasswordAttempts,
                Is.EqualTo(originalSetAttempts));

            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(originalJson));

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [Test]
    public void SaveProfile_MetadataLoadFailure_DoesNotAccessCredentials()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        _faultingMetadataStore.LoadException =
            new IOException("Simulated metadata load failure.");

        Assert.Throws<IOException>(
            () => _store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentialStore.GetPasswordAttempts,
                Is.Zero);

            Assert.That(
                _credentialStore.SetPasswordAttempts,
                Is.Zero);

            Assert.That(
                _faultingMetadataStore.SaveAttempts,
                Is.Zero);
        });
    }

    [Test]
    public void DeleteProfile_MetadataFailure_RestoresCredential()
    {
        Profile profile = CreateSavedProfile();

        _faultingMetadataStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => _store.DeleteProfile(profile.ID));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(profile.ID),
                Is.Not.Null);

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));

            Assert.That(
                _credentialStore.CredentialCount,
                Is.EqualTo(1));
        });
    }

    [Test]
    public void DeleteProfile_MetadataFailure_PreservesLastUsedReference()
    {
        Profile profile = CreateSavedProfile();

        _store.SetLastUsedProfileID(profile.ID);

        _faultingMetadataStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => _store.DeleteProfile(profile.ID));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetLastUsedProfileID(),
                Is.EqualTo(profile.ID));

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [Test]
    public void DeleteProfile_CredentialFailure_PreservesMetadata()
    {
        Profile profile = CreateSavedProfile();

        string originalJson =
            File.ReadAllText(_filePath);

        int originalSaveAttempts =
            _faultingMetadataStore.SaveAttempts;

        _credentialStore.DeletePasswordException =
            new IOException("Simulated credential deletion failure.");

        Assert.Throws<IOException>(
            () => _store.DeleteProfile(profile.ID));

        Assert.Multiple(() =>
        {
            Assert.That(
                File.ReadAllText(_filePath),
                Is.EqualTo(originalJson));

            Assert.That(
                _faultingMetadataStore.SaveAttempts,
                Is.EqualTo(originalSaveAttempts));

            Assert.That(
                _store.GetPassword(profile.ID),
                Is.EqualTo("OriginalPassword"));
        });
    }

    [Test]
    public void SaveProfile_RollbackFailure_ReportsBothExceptions()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        IOException persistenceException =
            new("Simulated metadata failure.");

        IOException recoveryException =
            new("Simulated credential rollback failure.");

        _faultingMetadataStore.SaveException =
            persistenceException;

        _credentialStore.DeletePasswordException =
            recoveryException;

        AggregateException? exception =
            Assert.Throws<AggregateException>(
                () => _store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.InnerExceptions,
                Has.Count.EqualTo(2));

            Assert.That(
                exception.InnerExceptions[0],
                Is.SameAs(persistenceException));

            Assert.That(
                exception.InnerExceptions[1],
                Is.SameAs(recoveryException));

            Assert.That(profile.ID, Is.EqualTo(-1));
        });
    }

    [Test]
    public void DeleteProfile_RollbackFailure_ReportsBothExceptions()
    {
        Profile profile = CreateSavedProfile();

        IOException persistenceException =
            new("Simulated metadata failure.");

        IOException recoveryException =
            new("Simulated credential restoration failure.");

        _faultingMetadataStore.SaveException =
            persistenceException;

        _credentialStore.SetPasswordException =
            recoveryException;

        AggregateException? exception =
            Assert.Throws<AggregateException>(
                () => _store.DeleteProfile(profile.ID));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.InnerExceptions,
                Has.Count.EqualTo(2));

            Assert.That(
                exception.InnerExceptions[0],
                Is.SameAs(persistenceException));

            Assert.That(
                exception.InnerExceptions[1],
                Is.SameAs(recoveryException));

            Assert.That(
                _metadataStore.Load().Profiles,
                Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void SetPassword_CredentialFailure_PreservesExistingPassword()
    {
        Profile profile = CreateSavedProfile();

        _credentialStore.SetPasswordException =
            new IOException("Simulated credential failure.");

        Assert.Throws<IOException>(
            () => _store.SetPassword(
                profile.ID,
                "UpdatedPassword"));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SetLastUsedProfileID_MetadataFailure_PreservesPreviousReference()
    {
        Profile first = CreateSavedProfile();

        Profile second = new()
        {
            Username = "SecondUser"
        };

        _store.SaveProfile(second);

        _store.SetLastUsedProfileID(first.ID);

        _faultingMetadataStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => _store.SetLastUsedProfileID(second.ID));

        Assert.That(
            _store.GetLastUsedProfileID(),
            Is.EqualTo(first.ID));
    }

    [Test]
    public void GetProfiles_CredentialFailure_PropagatesException()
    {
        CreateSavedProfile();

        IOException expectedException =
            new("Simulated credential read failure.");

        _credentialStore.GetPasswordException =
            expectedException;

        IOException? exception =
            Assert.Throws<IOException>(
                () => _store.GetProfiles());

        Assert.That(
            exception,
            Is.SameAs(expectedException));
    }

    private Profile CreateSavedProfile()
    {
        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "OriginalPassword",
            Notes = "Original notes"
        };

        _store.SaveProfile(profile);

        return profile;
    }
}