namespace Twain.Core.Parse;

/// <summary>
/// Represents a configured find and replace rule, including its
/// replacement text, processing options, and descriptive comment.
/// </summary>
public class Replacement
{
    /// <summary>
    /// Initializes an empty replacement rule.
    /// </summary>
    public Replacement()
    {
        RegularExpressionOptions = RegexOptions.None;
    }

    /// <summary>
    /// Initializes a replacement rule with the supplied configuration.
    /// </summary>
    public Replacement(
        string find,
        string replace,
        bool isRegex,
        bool enabled,
        bool minor,
        bool beforeOrAfter,
        RegexOptions regularExpressionOptions,
        string comment)
    {
        Find = find;
        Replace = replace;
        IsRegex = isRegex;
        Enabled = enabled;
        Minor = minor;
        BeforeOrAfter = beforeOrAfter;
        RegularExpressionOptions = regularExpressionOptions;
        Comment = comment;
    }

    /// <summary>
    /// Initializes a copy of an existing replacement rule.
    /// </summary>
    /// <param name="repl">
    /// The replacement rule to copy.
    /// </param>
    public Replacement(Replacement repl)
        : this(
            repl.Find,
            repl.Replace,
            repl.IsRegex,
            repl.Enabled,
            repl.Minor,
            repl.BeforeOrAfter,
            repl.RegularExpressionOptions,
            repl.Comment)
    {
    }

    public string Find,
        Replace, Comment;

    public bool IsRegex,
        Enabled, Minor, BeforeOrAfter;

    public RegexOptions RegularExpressionOptions;
}