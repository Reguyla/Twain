namespace Twain.Core.ReplaceSpecial;

/// <summary>
/// Defines a replacement rule that operates within one or more specified
/// templates.
/// </summary>
public class InTemplateRule : IRule
{
    /// <summary>
    /// The XML element name used when serializing this rule.
    /// </summary>
    public const string XmlName = "InTemplateRule";

    /// <summary>
    /// Gets or sets the template names to which this rule applies.
    /// </summary>
    public List<string> TemplateNames_ = new();

    /// <summary>
    /// Gets or sets the replacement text applied by this rule.
    /// </summary>
    public string ReplaceWith_ = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether template replacement is
    /// enabled for this rule.
    /// </summary>
    public bool DoReplace_;

    /// <summary>
    /// Creates a copy of this rule with an independent
    /// template-name collection.
    /// </summary>
    /// <remarks>
    /// The template-name collection is copied so that modifications to
    /// the cloned rule do not affect the original rule. Child rules are
    /// cloned separately by the rule hierarchy owner.
    /// </remarks>
    /// <returns>
    /// A copy of the current rule with an independent template-name
    /// collection.
    /// </returns>
    public override object Clone()
    {
        InTemplateRule clone =
            (InTemplateRule)MemberwiseClone();

        clone.TemplateNames_ =
            new List<string>(TemplateNames_);

        return clone;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="InTemplateRule"/> class.
    /// </summary>
    public InTemplateRule()
    {
        Name = "In Template Rule";
    }

    /// <summary>
    /// Applies this rule to the supplied text for each configured
    /// template name.
    /// </summary>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text, or the original text when the rule
    /// is disabled or the input text is empty.
    /// </returns>
    public override string Apply(
        string text,
        string title)
    {
        if (!enabled_ || string.IsNullOrEmpty(text))
        {
            return text;
        }

        foreach (string template in TemplateNames_)
        {
            ParseTemplate parser = new(template, text, title);

            parser.Parse(
                (templateName, templateText, pageTitle) =>
                    ReplaceOn(
                        templateName,
                        templateText,
                        pageTitle));

            text = parser.Result;
        }

        return text;
    }

    /// <summary>
    /// Parses and processes matching template invocations within article text.
    /// </summary>
    private sealed class ParseTemplate
    {
        private readonly string template_;
        private string text_;
        private readonly string title_;
        private string result_ = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="ParseTemplate"/> class.
        /// </summary>
        /// <param name="template">
        /// The template name to locate and process.
        /// </param>
        /// <param name="text">
        /// The text containing the template invocations.
        /// </param>
        /// <param name="title">
        /// The title of the page being processed.
        /// </param>
        public ParseTemplate(
            string template,
            string text,
            string title)
        {
            template_ = template;
            text_ = text;
            title_ = title;
        }

        /// <summary>
        /// Gets the processed text.
        /// </summary>
        public string Result =>
            result_;

        /// <summary>
        /// Processes each matching template invocation using the
        /// supplied replacement operation.
        /// </summary>
        /// <param name="replace">
        /// The operation used to process matching template invocations.
        /// </param>
        public void Parse(
            Func<string, string, string, string> replace)
        {
            List<string> templateCalls =
                Twain.Core.Parse.Parsers.GetAllTemplateDetail(text_);

            templateCalls.RemoveAll(
                templateCall =>
                    Tools.TurnFirstToUpperNoProjectCheck(
                        Tools.GetTemplateName(templateCall)) !=
                    Tools.TurnFirstToUpperNoProjectCheck(template_));

            foreach (string templateCall in templateCalls)
            {
                string replacement =
                    replace(
                        template_,
                        templateCall,
                        title_);

                text_ = text_.Replace(
                    templateCall,
                    replacement);
            }

            result_ = text_;
        }
    }

    /// <summary>
    /// Checks the input text for the input template
    /// </summary>
    /// <param name="template">The template name</param>
    /// <param name="text">The template text</param>
    /// <returns>whether the input template name is used in the input text</returns>
    public static bool TemplateUsedInText(string template, string text)
    {
        if (string.IsNullOrEmpty(template))
            return true;

        // allow match on spaces or underscores
        string pattern = @"^\s*" + Tools.FirstLetterCaseInsensitive(template).Replace(" ", "[ _]+") + @"\s*(?:}}|\|)";

        // don't match on comments
        text = WikiRegexes.Comments.Replace(text, "");

        return Regex.IsMatch(text, pattern);
    }

    /// <summary>
    /// Applies child rules and optionally replaces the matched
    /// template name.
    /// </summary>
    /// <param name="template">
    /// The template name to replace.
    /// </param>
    /// <param name="text">
    /// The text being processed.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed template text.
    /// </returns>
    private string ReplaceOn(
        string template,
        string text,
        string title)
    {
        if (Children != null)
        {
            foreach (IRule childRule in Children)
            {
                text = childRule.Apply(
                    text,
                    title);
            }
        }

        return ReplaceTemplateName(
            template,
            text,
            title);
    }

    /// <summary>
    /// Replaces the matched template name when template
    /// replacement is enabled.
    /// </summary>
    /// <param name="template">
    /// The existing template name.
    /// </param>
    /// <param name="text">
    /// The template invocation being processed.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The template invocation with its name replaced,
    /// or the original text when replacement is disabled.
    /// </returns>
    private string ReplaceTemplateName(
            string template,
            string text,
            string title)
    {
        if (!DoReplace_ ||
            string.IsNullOrEmpty(ReplaceWith_) ||
            string.IsNullOrEmpty(template))
        {
            return text;
        }

        // TODO: Review the template replacement regex with focused tests, including
        // comments, whitespace, underscores, pipes, and closing braces.
        // Match the template name after the opening braces while
        // preserving the braces, whitespace and parameter separator.
        string pattern =
            @"^(\{\{\s*)" +
            Tools.FirstLetterCaseInsensitive(template) +
            @"([\s]*(?:<!--.*-->)?[\s]*(\}\}|\|))";

        pattern = pattern.Replace(" ", "[ _]+");

        string replacement =
            Tools.ApplyKeyWords(
                title,
                ReplaceWith_,
                false);

        return Regex.Replace(
            text,
            pattern,
            "$1" + replacement + "$2");
    }
}