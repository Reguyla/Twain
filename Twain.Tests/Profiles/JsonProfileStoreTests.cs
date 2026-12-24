using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileStoreTests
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
            "TwainProfileStoreTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _metadataStore = new JsonProfileMetadataStore(
            _filePath,
            _filePath + ".bak");

        _credentialStore =
            new InMemoryCredentialStore();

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
    public void Constructor_NullMetadataStore_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new JsonProfileStore(
                null!,
                _credentialStore));
    }

    [Test]
    public void Constructor_NullCredentialStore_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new JsonProfileStore(
                _metadataStore,
                null!));
    }

    [Test]
    public void GetProfiles_NoProfiles_ReturnsEmptyCollection()
    {
        Assert.That(
            _store.GetProfiles(),
            Is.Empty);
    }

    [Test]
    public void GetProfiles_PreservesProfileMetadata()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser",
                "ExampleSettings.xml",
                "Example notes");

        SaveMetadata(metadata);

        Profile profile =
            _store.GetProfiles().Single();

        Assert.Multiple(() =>
        {
            Assert.That(
                profile.ID,
                Is.EqualTo(metadata.ID));

            Assert.That(
                profile.Username,
                Is.EqualTo(metadata.Username));

            Assert.That(
                profile.DefaultSettings,
                Is.EqualTo(metadata.DefaultSettings));

            Assert.That(
                profile.Notes,
                Is.EqualTo(metadata.Notes));

            Assert.That(
                profile.Password,
                Is.Empty);

            Assert.That(
                profile.HasSavedPassword,
                Is.False);
        });
    }

    [Test]
    public void GetProfiles_LoadsAssociatedCredentials()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "FirstUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "SecondUser");

        SaveMetadata(first, second);

        _credentialStore.SetPassword(
            first.CredentialID,
            "FirstPassword");

        _credentialStore.SetPassword(
            second.CredentialID,
            "SecondPassword");

        IReadOnlyList<Profile> profiles =
            _store.GetProfiles();

        Assert.Multiple(() =>
        {
            Assert.That(
                profiles,
                Has.Count.EqualTo(2));

            Assert.That(
                profiles.Single(p => p.ID == 1).Password,
                Is.EqualTo("FirstPassword"));

            Assert.That(
                profiles.Single(p => p.ID == 2).Password,
                Is.EqualTo("SecondPassword"));

            Assert.That(
                profiles.All(p => p.HasSavedPassword),
                Is.True);
        });
    }

    [Test]
    public void GetProfile_ByID_ReturnsMatchingProfile()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "FirstUser"),

            ProfileMetadataFactory.Create(
                2,
                "SecondUser"));

        Profile? profile =
            _store.GetProfile(2);

        Assert.That(
            profile?.Username,
            Is.EqualTo("SecondUser"));
    }

    [Test]
    public void GetProfile_UnknownID_ReturnsNull()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.That(
            _store.GetProfile(99),
            Is.Null);
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void GetProfile_InvalidID_ReturnsNull(
        int id)
    {
        Assert.That(
            _store.GetProfile(id),
            Is.Null);
    }

    [Test]
    public void GetProfile_ByUsername_ReturnsMatchingProfile()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "FirstUser"),

            ProfileMetadataFactory.Create(
                2,
                "SecondUser"));

        Profile? profile =
            _store.GetProfile("SecondUser");

        Assert.That(
            profile?.ID,
            Is.EqualTo(2));
    }

    [Test]
    public void GetProfile_UsernameMatching_IsCaseSensitive()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile("ExampleUser"),
                Is.Not.Null);

            Assert.That(
                _store.GetProfile("exampleuser"),
                Is.Null);
        });
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("UnknownUser")]
    public void GetProfile_UnmatchedUsername_ReturnsNull(
        string username)
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.That(
            _store.GetProfile(username),
            Is.Null);
    }

    [Test]
    public void GetProfiles_DuplicateUsernames_KeepCredentialsSeparate()
    {
        ProfileMetadata first =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        ProfileMetadata second =
            ProfileMetadataFactory.Create(
                2,
                "ExampleUser");

        SaveMetadata(first, second);

        _credentialStore.SetPassword(
            first.CredentialID,
            "FirstPassword");

        _credentialStore.SetPassword(
            second.CredentialID,
            "SecondPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetProfile(1)?.Password,
                Is.EqualTo("FirstPassword"));

            Assert.That(
                _store.GetProfile(2)?.Password,
                Is.EqualTo("SecondPassword"));
        });
    }

    [Test]
    public void GetProfile_DuplicateUsername_ReturnsFirstMatch()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"),

            ProfileMetadataFactory.Create(
                2,
                "ExampleUser"));

        Assert.That(
            _store.GetProfile("ExampleUser")?.ID,
            Is.EqualTo(1));
    }

    [Test]
    public void GetUsername_ExistingProfile_ReturnsUsername()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.That(
            _store.GetUsername(1),
            Is.EqualTo("ExampleUser"));
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(99)]
    public void GetUsername_MissingProfile_ReturnsEmptyString(
        int id)
    {
        Assert.That(
            _store.GetUsername(id),
            Is.Empty);
    }

    [Test]
    public void GetPassword_ExistingCredential_ReturnsPassword()
    {
        ProfileMetadata metadata =
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser");

        SaveMetadata(metadata);

        _credentialStore.SetPassword(
            metadata.CredentialID,
            "ExamplePassword");

        Assert.That(
            _store.GetPassword(1),
            Is.EqualTo("ExamplePassword"));
    }

    [Test]
    public void GetPassword_ProfileWithoutCredential_ReturnsEmptyString()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        Assert.That(
            _store.GetPassword(1),
            Is.Empty);
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(99)]
    public void GetPassword_MissingProfile_ReturnsEmptyString(
        int id)
    {
        Assert.That(
            _store.GetPassword(id),
            Is.Empty);
    }

    [Test]
    public void GetProfile_UnavailableCredentialStore_LoadsMetadata()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "ExampleUser"));

        JsonProfileStore store = new(
            _metadataStore,
            new UnavailableCredentialStore());

        Profile? profile =
            store.GetProfile(1);

        Assert.Multiple(() =>
        {
            Assert.That(
                profile?.Username,
                Is.EqualTo("ExampleUser"));

            Assert.That(
                profile?.Password,
                Is.Empty);

            Assert.That(
                profile?.HasSavedPassword,
                Is.False);
        });
    }

    [Test]
    public void GetProfile_ModifiedReturnedProfile_DoesNotModifyStorage()
    {
        SaveMetadata(
            ProfileMetadataFactory.Create(
                1,
                "OriginalUser"));

        Profile profile =
            _store.GetProfile(1)!;

        profile.Username = "ModifiedUser";
        profile.Password = "ModifiedPassword";
        profile.Notes = "Modified notes";

        Profile reloaded =
            _store.GetProfile(1)!;

        Assert.Multiple(() =>
        {
            Assert.That(
                reloaded.Username,
                Is.EqualTo("OriginalUser"));

            Assert.That(
                reloaded.Password,
                Is.Empty);

            Assert.That(
                reloaded.Notes,
                Is.Empty);
        });
    }

    [Test]
    public void GetProfiles_InvalidMetadata_PropagatesFailure()
    {
        File.WriteAllText(
            _filePath,
            """
            {
              "SchemaVersion": 999,
              "Profiles": []
            }
            """);

        Assert.Throws<InvalidDataException>(
            () => _store.GetProfiles());
    }

    [Test]
    public void GetProfiles_DoesNotCreateMetadataFile()
    {
        _store.GetProfiles();

        Assert.That(
            File.Exists(_filePath),
            Is.False);
    }

    private void SaveMetadata(
        params ProfileMetadata[] profiles)
    {
        ProfileStorageDocument document = new()
        {
            SchemaVersion =
                ProfileStorageDocument.CurrentSchemaVersion,

            HighestAllocatedProfileID =
                profiles.Length == 0
                    ? 0
                    : profiles.Max(profile => profile.ID),

            Profiles = profiles.ToList()
        };

        _metadataStore.Save(document);
    }
}