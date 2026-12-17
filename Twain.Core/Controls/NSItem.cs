namespace Twain.Core.Controls;

/// <summary>
/// Represents a wiki namespace and its associated display name.
/// </summary>
/// <remarks>
/// Provides a lightweight wrapper around a namespace identifier
/// and display name for use in namespace selection controls.
/// </remarks>
public sealed class NSItem
{
    /// <summary>
    /// Stores the namespace identifier and its associated display name.
    /// </summary>
    private readonly KeyValuePair<int, string> kvp;

    /// <summary>
    /// Initializes a new instance of the <see cref="NSItem"/> class.
    /// </summary>
    /// <param name="item">
    /// The key-value pair containing the namespace identifier
    /// and its associated display name.
    /// </param>
    public NSItem(KeyValuePair<int, string> item)
    {
        kvp = item;
    }

    /// <summary>
    /// Gets the numeric identifier of the wiki namespace.
    /// </summary>
    public int Key
    {
        get { return kvp.Key; }
    }

    /// <summary>
    /// Gets the display name of the wiki namespace.
    /// </summary>
    public string Value
    {
        get { return kvp.Value; }
    }

    /// <summary>
    /// Returns the display name of the wiki namespace.
    /// </summary>
    /// <returns>
    /// A string containing the namespace display name.
    /// </returns>
    public override string ToString()
    {
        return kvp.Value;
    }
}