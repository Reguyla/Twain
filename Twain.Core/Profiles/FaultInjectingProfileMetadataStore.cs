using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

/// <summary>
/// Provides controlled metadata persistence failures
/// for profile storage unit tests.
/// </summary>
internal sealed class FaultInjectingProfileMetadataStore
    : IProfileMetadataStore
{
    private readonly IProfileMetadataStore _innerStore;

    public FaultInjectingProfileMetadataStore(
        IProfileMetadataStore innerStore)
    {
        ArgumentNullException.ThrowIfNull(innerStore);

        _innerStore = innerStore;
    }

    public Exception? LoadException { get; set; }

    public Exception? SaveException { get; set; }

    public int LoadAttempts { get; private set; }

    public int SaveAttempts { get; private set; }

    public ProfileStorageDocument Load()
    {
        LoadAttempts++;

        if (LoadException is not null)
            throw LoadException;

        return _innerStore.Load();
    }

    public void Save(ProfileStorageDocument document)
    {
        SaveAttempts++;

        if (SaveException is not null)
            throw SaveException;

        _innerStore.Save(document);
    }
}