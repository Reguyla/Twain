using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class JsonProfileStoreConcurrencyTests
{
    private string _directory = null!;

    private string _filePath = null!;

    private JsonProfileMetadataStore _metadataStore = null!;

    private InMemoryCredentialStore _credentialStore = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "TwainProfileStoreConcurrencyTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        _filePath = Path.Combine(
            _directory,
            "profiles.json");

        _metadataStore = new JsonProfileMetadataStore(
            _filePath,
            _filePath + ".bak");

        _credentialStore = new InMemoryCredentialStore();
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
    public async Task SaveProfile_ConcurrentCreation_PreservesAllProfiles()
    {
        const int profileCount = 20;

        Task[] tasks = Enumerable.Range(1, profileCount)
            .Select(index => Task.Run(() =>
            {
                JsonProfileStore store = CreateStore();

                Profile profile = new()
                {
                    Username = $"User{index}"
                };

                store.SaveProfile(profile);
            }))
            .ToArray();

        await Task.WhenAll(tasks);

        ProfileStorageDocument document =
            _metadataStore.Load();

        Assert.Multiple(() =>
        {
            Assert.That(
                document.Profiles,
                Has.Count.EqualTo(profileCount));

            Assert.That(
                document.Profiles
                    .Select(profile => profile.ID)
                    .Distinct()
                    .Count(),
                Is.EqualTo(profileCount));

            Assert.That(
                document.HighestAllocatedProfileID,
                Is.EqualTo(profileCount));
        });
    }

    [Test]
    public async Task SaveProfile_ConcurrentCreation_PreservesCredentials()
    {
        const int profileCount = 20;

        Task[] tasks = Enumerable.Range(1, profileCount)
            .Select(index => Task.Run(() =>
            {
                JsonProfileStore store = CreateStore();

                Profile profile = new()
                {
                    Username = $"User{index}",
                    Password = $"Password{index}"
                };

                store.SaveProfile(profile);
            }))
            .ToArray();

        await Task.WhenAll(tasks);

        JsonProfileStore verificationStore =
            CreateStore();

        IReadOnlyList<Profile> profiles =
            verificationStore.GetProfiles();

        Assert.Multiple(() =>
        {
            Assert.That(
                profiles,
                Has.Count.EqualTo(profileCount));

            Assert.That(
                _credentialStore.CredentialCount,
                Is.EqualTo(profileCount));

            for (int index = 1;
                 index <= profileCount;
                 index++)
            {
                Profile? profile =
                    verificationStore.GetProfile(
                        $"User{index}");

                Assert.That(
                    profile?.Password,
                    Is.EqualTo($"Password{index}"));
            }
        });
    }

    [Test]
    public async Task SaveProfile_ConcurrentUpdates_RejectsStaleRevision()
    {
        JsonProfileStore firstStore = CreateStore();

        JsonProfileStore secondStore = CreateStore();

        Profile original = new()
        {
            Username = "ExampleUser",
            Notes = "Original notes"
        };

        firstStore.SaveProfile(original);

        Profile first =
            firstStore.GetProfile(original.ID)!;

        Profile second =
            secondStore.GetProfile(original.ID)!;

        first.Notes = "First update";
        second.Notes = "Second update";

        Task<bool> firstTask = Task.Run(
            () => TrySave(firstStore, first));

        Task<bool> secondTask = Task.Run(
            () => TrySave(secondStore, second));

        bool[] results = await Task.WhenAll(
            firstTask,
            secondTask);

        Profile? stored =
            firstStore.GetProfile(original.ID);

        string expectedNotes = results[0]
            ? "First update"
            : "Second update";

        Assert.Multiple(() =>
        {
            Assert.That(
                results.Count(result => result),
                Is.EqualTo(1));

            Assert.That(
                stored?.Notes,
                Is.EqualTo(expectedNotes));
        });
    }

    [Test]
    public async Task SaveProfile_ConcurrentUpdatesToDifferentProfiles_PreservesBoth()
    {
        JsonProfileStore firstStore = CreateStore();

        JsonProfileStore secondStore = CreateStore();

        Profile first = new()
        {
            Username = "FirstUser"
        };

        Profile second = new()
        {
            Username = "SecondUser"
        };

        firstStore.SaveProfile(first);
        secondStore.SaveProfile(second);

        first.Notes = "First updated notes";
        second.Notes = "Second updated notes";

        await Task.WhenAll(
            Task.Run(() => firstStore.SaveProfile(first)),
            Task.Run(() => secondStore.SaveProfile(second)));

        Assert.Multiple(() =>
        {
            Assert.That(
                firstStore.GetProfile(first.ID)?.Notes,
                Is.EqualTo("First updated notes"));

            Assert.That(
                secondStore.GetProfile(second.ID)?.Notes,
                Is.EqualTo("Second updated notes"));
        });
    }

    [Test]
    public async Task DeleteProfile_ConcurrentDeletion_PreservesRemainingProfile()
    {
        JsonProfileStore store = CreateStore();

        Profile first = new()
        {
            Username = "FirstUser",
            Password = "FirstPassword"
        };

        Profile second = new()
        {
            Username = "SecondUser",
            Password = "SecondPassword"
        };

        Profile remaining = new()
        {
            Username = "RemainingUser",
            Password = "RemainingPassword"
        };

        store.SaveProfile(first);
        store.SaveProfile(second);
        store.SaveProfile(remaining);

        JsonProfileStore firstStore = CreateStore();

        JsonProfileStore secondStore = CreateStore();

        await Task.WhenAll(
            Task.Run(
                () => firstStore.DeleteProfile(first.ID)),
            Task.Run(
                () => secondStore.DeleteProfile(second.ID)));

        Assert.Multiple(() =>
        {
            Assert.That(
                store.GetProfiles(),
                Has.Count.EqualTo(1));

            Assert.That(
                store.GetProfile(first.ID),
                Is.Null);

            Assert.That(
                store.GetProfile(second.ID),
                Is.Null);

            Assert.That(
                store.GetPassword(remaining.ID),
                Is.EqualTo("RemainingPassword"));

            Assert.That(
                _credentialStore.CredentialCount,
                Is.EqualTo(1));
        });
    }

    private JsonProfileStore CreateStore()
    {
        JsonProfileMetadataStore metadataStore = new(
            _filePath,
            _filePath + ".bak");

        return new JsonProfileStore(
            metadataStore,
            _credentialStore);
    }

    private static bool TrySave(
        JsonProfileStore store,
        Profile profile)
    {
        try
        {
            store.SaveProfile(profile);

            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}