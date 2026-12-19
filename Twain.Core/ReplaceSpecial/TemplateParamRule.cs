namespace Twain.Core.ReplaceSpecial;

public class TemplateParamRule : IRule
{
    public string ParamName = "", NewParamName = string.Empty;

    /// <summary>
    /// Creates a shallow copy of this template parameter rule.
    /// </summary>
    /// <remarks>
    /// Child rules are cloned separately by the rule hierarchy owner.
    /// </remarks>
    /// <returns>
    /// A shallow copy of the current rule.
    /// </returns>
    public override object Clone()
    {
        return MemberwiseClone();
    }

    public TemplateParamRule()
    {
        Name = "Template Parameter Rule";
    }

    /// <summary>
    /// Applies the template parameter replacement and executes
    /// child rules in their configured order.
    /// </summary>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the article being processed.
    /// </param>
    /// <returns>
    /// The processed text.
    /// </returns>
    public override string Apply(
        string text,
        string title)
    {
        if (string.IsNullOrEmpty(text) || !enabled_)
            return text;

        string pattern =
            "(\\|[\\s]*)" +
            ParamName +
            "([\\s]*=)";

        text = Regex.Replace(
            text,
            pattern,
            "$1" + NewParamName + "$2");

        if (Children != null)
        {
            foreach (IRule child in Children)
            {
                text = child.Apply(text, title);
            }
        }

        return text;
    }
}