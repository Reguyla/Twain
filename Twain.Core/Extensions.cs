namespace Twain.Core;

/// <summary>
/// Provides extension methods for commonly used collection operations.
/// </summary>
public static class Extensions
{
    /// <summary>
    /// Adds the specified key and value to the dictionary when the supplied
    /// condition is <see langword="true"/>.
    /// </summary>
    /// <param name="dict">
    /// The dictionary to update.
    /// </param>
    /// <param name="input">
    /// The condition that determines whether the value is added.
    /// </param>
    /// <param name="key">
    /// The key to add.
    /// </param>
    /// <param name="value">
    /// The value associated with the key.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="input"/> is <see langword="true"/> and
    /// <paramref name="key"/> already exists in the dictionary.
    /// </exception>
    public static void AddIfTrue(
        this Dictionary<string, string> dict,
        bool input,
        string key,
        string value)
    {
        if (input)
        {
            dict.Add(key, value);
        }
    }

    /// <summary>
    /// Returns a sorted dictionary whose key order follows the specified key
    /// sequence.
    /// </summary>
    /// <typeparam name="TKey">
    /// The type of keys in the dictionary.
    /// </typeparam>
    /// <typeparam name="TValue">
    /// The type of values in the dictionary.
    /// </typeparam>
    /// <param name="dictionary">
    /// The dictionary to copy and sort.
    /// </param>
    /// <param name="keys">
    /// The sequence that defines the preferred key order.
    /// </param>
    /// <returns>
    /// A new sorted dictionary containing the original key-value pairs in the
    /// order defined by <paramref name="keys"/>.
    /// </returns>
    public static IDictionary<TKey, TValue> SortBy<TKey, TValue>(
        this IDictionary<TKey, TValue> dictionary,
        IEnumerable<TKey> keys)
    {
        KeyComparer<TKey> sorter = new(keys);

        return new SortedDictionary<TKey, TValue>(
            dictionary,
            sorter);
    }
}