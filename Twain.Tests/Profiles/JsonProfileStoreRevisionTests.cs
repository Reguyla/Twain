using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileStoreRevisionTests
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
            "TwainProfileStoreRevisionTests",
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
    public void SaveProfile_NewProfile_AssignsRevision()
    {
        CreateSavedProfile();

        Assert.That(
            _metadataStore.Load()
                .Profiles.Single().RevisionID,
            Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void SaveProfile_ExistingProfile_AssignsNewRevision()
    {
        Profile profile = CreateSavedProfile();

        Guid originalRevision =
            GetRevision(profile.ID);

        profile.Notes = "Updated notes";

        _store.SaveProfile(profile);

        Assert.That(
            GetRevision(profile.ID),
            Is.Not.EqualTo(originalRevision));
    }

    [Test]
    public void SaveProfile_SameProfileInstance_CanBeSavedRepeatedly()
    {
        Profile profile = CreateSavedProfile();

        profile.Notes = "First update";

        _store.SaveProfile(profile);

        profile.Notes = "Second update";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetProfile(profile.ID)?.Notes,
            Is.EqualTo("Second update"));
    }

    [Test]
    public void SaveProfile_StaleMetadata_Throws()
    {
        Profile original = CreateSavedProfile();

        Profile stale =
            _store.GetProfile(original.ID)!;

        original.Notes = "Updated notes";

        _store.SaveProfile(original);

        stale.Notes = "Outdated notes";

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(stale));

        Assert.That(
            _store.GetProfile(original.ID)?.Notes,
            Is.EqualTo("Updated notes"));
    }

    [Test]
    public void SaveProfile_StaleMetadata_DoesNotModifyFile()
    {
        Profile original = CreateSavedProfile();

        Profile stale =
            _store.GetProfile(original.ID)!;

        original.Notes = "Updated notes";

        _store.SaveProfile(original);

        string originalJson =
            File.ReadAllText(_filePath);

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(stale));

        Assert.That(
            File.ReadAllText(_filePath),
            Is.EqualTo(originalJson));
    }

    [Test]
    public void SaveProfile_StaleMetadata_DoesNotAccessCredentials()
    {
        Profile original = CreateSavedProfile();

        Profile stale =
            _store.GetProfile(original.ID)!;

        original.Notes = "Updated notes";

        _store.SaveProfile(original);

        int originalGetAttempts =
            _credentialStore.GetPasswordAttempts;

        int originalSetAttempts =
            _credentialStore.SetPasswordAttempts;

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(stale));

        Assert.Multiple(() =>
        {
            Assert.That(
                _credentialStore.GetPasswordAttempts,
                Is.EqualTo(originalGetAttempts));

            Assert.That(
                _credentialStore.SetPasswordAttempts,
                Is.EqualTo(originalSetAttempts));
        });
    }

    [Test]
    public void SaveProfile_ReloadedProfile_CanBeUpdated()
    {
        Profile original = CreateSavedProfile();

        original.Notes = "First update";

        _store.SaveProfile(original);

        Profile reloaded =
            _store.GetProfile(original.ID)!;

        reloaded.Notes = "Second update";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(reloaded));

        Assert.That(
            _store.GetProfile(original.ID)?.Notes,
            Is.EqualTo("Second update"));
    }

    [Test]
    public void SaveProfile_IndependentlyChangedPassword_Throws()
    {
        Profile profile = CreateSavedProfile();

        _store.SetPassword(
            profile.ID,
            "UpdatedPassword");

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("UpdatedPassword"));
    }

    [Test]
    public void SaveProfile_IndependentlyRemovedPassword_Throws()
    {
        Profile profile = CreateSavedProfile();

        _store.SetPassword(
            profile.ID,
            string.Empty);

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.Empty);
    }

    [Test]
    public void SaveProfile_IndependentlyAddedPassword_Throws()
    {
        Profile profile = new()
        {
            Username = "ExampleUser"
        };

        _store.SaveProfile(profile);

        _store.SetPassword(
            profile.ID,
            "NewPassword");

        Assert.Throws<InvalidOperationException>(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("NewPassword"));
    }

    [Test]
    public void SaveProfile_IntentionalPasswordChange_Succeeds()
    {
        Profile profile = CreateSavedProfile();

        profile.Password = "UpdatedPassword";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("UpdatedPassword"));
    }

    [Test]
    public void SaveProfile_RepeatedPasswordChanges_Succeed()
    {
        Profile profile = CreateSavedProfile();

        profile.Password = "FirstPassword";

        _store.SaveProfile(profile);

        profile.Password = "SecondPassword";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("SecondPassword"));
    }

    [Test]
    public void SaveProfile_EmptyPassword_PreservesCredentialSnapshot()
    {
        Profile profile = CreateSavedProfile();

        profile.Password = string.Empty;

        _store.SaveProfile(profile);

        profile.Notes = "Updated notes";

        Assert.DoesNotThrow(
            () => _store.SaveProfile(profile));

        Assert.That(
            _store.GetPassword(profile.ID),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void SaveProfile_FailedSave_PreservesPersistedRevision()
    {
        Profile profile = CreateSavedProfile();

        Guid originalRevision =
            GetRevision(profile.ID);

        FaultInjectingProfileMetadataStore faultingStore =
            new(_metadataStore);

        JsonProfileStore store = new(
            faultingStore,
            _credentialStore);

        faultingStore.SaveException =
            new IOException("Simulated metadata failure.");

        profile.Notes = "Updated notes";

        Assert.Throws<IOException>(
            () => store.SaveProfile(profile));

        Assert.That(
            GetRevision(profile.ID),
            Is.EqualTo(originalRevision));
    }

    [Test]
    public void SaveProfile_FailedSave_CanBeRetried()
    {
        Profile profile = CreateSavedProfile();

        FaultInjectingProfileMetadataStore faultingStore =
            new(_metadataStore);

        JsonProfileStore store = new(
            faultingStore,
            _credentialStore);

        profile.Password = "UpdatedPassword";

        faultingStore.SaveException =
            new IOException("Simulated metadata failure.");

        Assert.Throws<IOException>(
            () => store.SaveProfile(profile));

        faultingStore.SaveException = null;

        Assert.DoesNotThrow(
            () => store.SaveProfile(profile));

        Assert.That(
            store.GetPassword(profile.ID),
            Is.EqualTo("UpdatedPassword"));
    }

    [Test]
    public void SetLastUsedProfileID_DoesNotChangeProfileRevision()
    {
        Profile profile = CreateSavedProfile();

        Guid originalRevision =
            GetRevision(profile.ID);

        _store.SetLastUsedProfileID(profile.ID);

        Assert.That(
            GetRevision(profile.ID),
            Is.EqualTo(originalRevision));
    }

    [Test]
    public void SaveProfile_OtherProfile_DoesNotChangeRevision()
    {
        Profile first = CreateSavedProfile();

        Guid originalRevision =
            GetRevision(first.ID);

        Profile second = new()
        {
            Username = "SecondUser"
        };

        _store.SaveProfile(second);

        Assert.That(
            GetRevision(first.ID),
            Is.EqualTo(originalRevision));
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

    private Guid GetRevision(int profileId)
    {
        return _metadataStore.Load()
            .Profiles.Single(
                profile => profile.ID == profileId)
            .RevisionID;
    }
}