using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileStoreIdentityTests
{
    private string _directory = null!;

    private string _filePath = null!;

    private JsonProfileMetadataStore _metadataStore = null!;

    private InMemoryCredentialStore _credentialStore = null!;

    private JsonProfileStore _store = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileStoreIdentityTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _metadataStore = new JsonProfileMetadataStore(
            _filePath,
            _filePath + ".bak");

        _credentialStore = new InMemoryCredentialStore();

        _store = new JsonProfileStore(
            _metadataStore,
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
    public void SaveProfile_NewProfile_CanBeSavedAgain()
    {
        Profile profile = CreateSavedProfile();

        profile.Notes = "Updated notes";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetProfile(profile.ID)?.Notes,
            Is.EqualTo("Updated notes"));
    }

    [Test]
    public void SaveProfile_ReloadedProfile_CanBeUpdated()
    {
        Profile original = CreateSavedProfile();

        Profile reloaded =
            _store.GetProfile(original.ID)!;

        reloaded.Notes = "Updated notes";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(reloaded));

        Assert.That(
            _store.GetProfile(original.ID)?.Notes,
            Is.EqualTo("Updated notes"));
    }

    [Test]
    public void SaveProfile_ProfileWithoutIdentity_Throws()
    {
        Profile original = CreateSavedProfile();

        Profile detached = new()
        {
            ID = original.ID,
            Username = original.Username,
            Password = "ReplacementPassword"
        };

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(detached));

        Assert.That(
            _store.GetPassword(original.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SaveProfile_ChangedStoredIdentity_Throws()
    {
        Profile original = CreateSavedProfile();

        ReplaceStoredIdentity(original.ID);

        original.Notes = "Outdated notes";

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(original));
    }

    [Test]
    public void SaveProfile_ChangedStoredIdentity_PreservesMetadata()
    {
        Profile original = CreateSavedProfile();

        ReplaceStoredIdentity(original.ID);

        string originalJson =
            File.ReadAllText(_filePath);

        original.Username = "OutdatedUser";
        original.Notes = "Outdated notes";

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(original));

        Assert.That(
            File.ReadAllText(_filePath),
            Is.EqualTo(originalJson));
    }

    [Test]
    public void SaveProfile_ChangedStoredIdentity_PreservesCredential()
    {
        Profile original = CreateSavedProfile();

        Guid replacementCredentialId =
            ReplaceStoredIdentity(original.ID);

        _credentialStore.SetPassword(
            replacementCredentialId,
            "ReplacementPassword");

        original.Password = "OutdatedPassword";

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(original));

        Assert.That(
            _credentialStore.GetPassword(
                replacementCredentialId),
            Is.EqualTo("ReplacementPassword"));
    }

    [Test]
    public void SaveProfile_ChangedStoredIdentity_DoesNotAccessCredentials()
    {
        Profile original = CreateSavedProfile();

        ReplaceStoredIdentity(original.ID);

        int originalGetAttempts =
            _credentialStore.GetPasswordAttempts;

        int originalSetAttempts =
            _credentialStore.SetPasswordAttempts;

        int originalDeleteAttempts =
            _credentialStore.DeletePasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(original));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentialStore.GetPasswordAttempts,
                Is.EqualTo(originalGetAttempts));

            Assert.That(
                _credentialStore.SetPasswordAttempts,
                Is.EqualTo(originalSetAttempts));

            Assert.That(
                _credentialStore.DeletePasswordAttempts,
                Is.EqualTo(originalDeleteAttempts));
        });
    }

    [Test]
    public void SaveProfile_DeletedProfile_Throws()
    {
        Profile original = CreateSavedProfile();

        _store.DeleteProfile(original.ID);

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(original));

        Assert.That(
            _store.GetProfiles(),
            Is.Empty);
    }

    [Test]
    public void SaveProfile_ExistingProfileResetToNewID_Throws()
    {
        Profile original = CreateSavedProfile();

        original.ID = -1;

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(original));

        Assert.That(
            _store.GetProfiles(),
            Has.Count.EqualTo(1));
    }

    [Test]
    public void SaveProfile_ProfileAssignedAnotherID_Throws()
    {
        Profile first = CreateSavedProfile();

        Profile second = new()
        {
            Username = "SecondUser",
            Password = "SecondPassword"
        };

        _store.SaveProfile(second);

        first.ID = second.ID;

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(first));

        Assert.That(
            _store.GetPassword(second.ID),
            Is.EqualTo("SecondPassword"));
    }

    [Test]
    public void SaveProfile_FailedInitialSave_CanBeRetried()
    {
        FaultInjectingProfileMetadataStore faultingStore =
            new(_metadataStore);

        JsonProfileStore store = new(
            faultingStore,
            _credentialStore);

        Profile profile = new()
        {
            Username = "ExampleUser",
            Password = "ExamplePassword"
        };

        faultingStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => store.SaveProfile(profile));

        faultingStore.SaveException = null;

        Assert.DoesNotThrow(
            () => store.SaveProfile(profile));

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.ID,
                Is.Positive);

            Assert.That(
                store.GetPassword(profile.ID),
                Is.EqualTo("ExamplePassword"));

            Assert.That(
                _credentialStore.CredentialCount,
                Is.EqualTo(1));
        });
    }

    private Profile CreateSavedProfile()
    {
        Profile profile = new()
        {
            Username = "OriginalUser",
            Password = "OriginalPassword",
            Notes = "Original notes"
        };

        _store.SaveProfile(profile);

        return profile;
    }

    private Guid ReplaceStoredIdentity(int profileId)
    {
        ProfileStorageDocument document =
            _metadataStore.Load();

        ProfileMetadata metadata =
            document.Profiles.Single(
                profile => profile.ID == profileId);

        metadata.CredentialID = Guid.NewGuid();

        metadata.Username = "ReplacementUser";

        metadata.Notes = "Replacement notes";

        _metadataStore.Save(document);

        return metadata.CredentialID;
    }
}