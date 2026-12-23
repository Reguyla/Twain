namespace Twain.Core.Profiles;

/// <summary>
/// Allocates persistent profile identifiers without reusing
/// previously allocated identifiers within a storage document.
/// </summary>
public static class ProfileIdAllocator
{
    /// <summary>
    /// Allocates the next available profile identifier.
    /// </summary>
    /// <param name="document">
    /// The profile storage document.
    /// </param>
    /// <returns>The newly allocated profile identifier.</returns>
    public static int Allocate(ProfileStorageDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.HighestAllocatedProfileID < 0)
        {
            throw new InvalidOperationException(
                "The highest allocated profile identifier is invalid.");
        }

        int highestProfileId =
            document.HighestAllocatedProfileID;

        foreach (ProfileMetadata profile in document.Profiles)
        {
            highestProfileId = Math.Max(
                highestProfileId,
                profile.ID);
        }

        if (highestProfileId == int.MaxValue)
        {
            throw new InvalidOperationException(
                "No additional profile identifiers can be allocated.");
        }

        int nextProfileId = highestProfileId + 1;

        document.HighestAllocatedProfileID =
            nextProfileId;

        return nextProfileId;
    }
}