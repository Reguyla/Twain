/*
Derived from Autowikibrowser
Copyright (C) 2007 Martin Richards

This program is free software; you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation; either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program; if not, write to the Free Software
Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA 02110-1301 USA
*/

using System.Windows.Forms;
using Twain.Core.Parse;

namespace Twain.Core.ReplaceSpecial;

/// <summary>
/// Defines a replacement rule that can operate on the entire page or within
/// individual template invocations.
/// </summary>
public class Rule : IRule
{
    /// <summary>
    /// Specifies where the rule should be applied.
    /// </summary>
    public enum T
    {
        /// <summary>
        /// Applies the rule to the entire page.
        /// </summary>
        OnWholePage = 0,

        /// <summary>
        /// Applies the rule separately within template invocations.
        /// </summary>
        InsideTemplate
    }

    public T ruletype_ = T.OnWholePage;

    public string replace_ = string.Empty;
    public string with_ = string.Empty;
    public string ifContains_ = string.Empty;
    public string ifNotContains_ = string.Empty;

    public bool regex_;
    public bool ifIsRegex_;

    public int numoftimes_ = 1;

    public RegexOptions ifRegexOptions_ = RegexOptions.None;
    public RegexOptions regexOptions_ = RegexOptions.None;

    private RuleControl? ruleControl_;

    /// <summary>
    /// Initializes a new instance of the <see cref="Rule"/> class.
    /// </summary>
    public Rule()
    {
        Name = "Rule";
    }

    /// <summary>
    /// Creates a shallow copy of this rule without retaining its associated
    /// user interface control.
    /// </summary>
    /// <returns>
    /// A shallow copy of the current rule.
    /// </returns>
    public override object Clone()
    {
        Rule clone = (Rule)MemberwiseClone();
        clone.ruleControl_ = null;

        return clone;
    }

    /// <summary>
    /// Gets the user interface control currently associated with this rule.
    /// </summary>
    /// <returns>
    /// The associated rule control, or <see langword="null"/> if no control is
    /// currently associated with the rule.
    /// </returns>
    public override Control GetControl()
    {
        return ruleControl_;
    }

    /// <summary>
    /// Removes the association between this rule and its current user
    /// interface control.
    /// </summary>
    public override void ForgetControl()
    {
        ruleControl_ = null;
    }

    /// <summary>
    /// Creates and initializes the user interface control for this rule.
    /// </summary>
    /// <param name="owner">
    /// The owner responsible for hosting the rule control.
    /// </param>
    /// <param name="collection">
    /// The control collection that will contain the created control.
    /// </param>
    /// <param name="pos">
    /// The initial location of the control.
    /// </param>
    /// <returns>
    /// The newly created rule control.
    /// </returns>
    public override Control CreateControl(
        IRuleControlOwner owner,
        Control.ControlCollection collection,
        System.Drawing.Point pos)
    {
        RuleControl control = new(owner)
        {
            Location = pos
        };

        control.RestoreFromRule(this);

        DisposeControl();

        ruleControl_ = control;
        collection.Add(control);

        return control;
    }

    /// <summary>
    /// Saves the current rule-control values to this rule.
    /// </summary>
    public override void Save()
    {
        if (ruleControl_ is null)
        {
            return;
        }

        ruleControl_.SaveToRule(this);
    }

    /// <summary>
    /// Restores this rule's values to the associated rule control.
    /// </summary>
    public override void Restore()
    {
        if (ruleControl_ is null)
        {
            return;
        }

        ruleControl_.RestoreFromRule(this);
    }

    /// <summary>
    /// Selects the rule name in the associated rule control.
    /// </summary>
    public override void SelectName()
    {
        if (ruleControl_ is null)
        {
            return;
        }

        ruleControl_.SelectName();
    }

    /// <summary>
    /// Applies this rule to the supplied text the configured number of times.
    /// </summary>
    /// <param name="tn">
    /// The tree node associated with the rule being applied.
    /// </param>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text, or the original text when the rule is disabled,
    /// the input is empty, or the configured application count is not
    /// positive.
    /// </returns>
    public override string Apply(
        TreeNode tn,
        string text,
        string title)
    {
        if (string.IsNullOrEmpty(text) || !enabled_)
        {
            return text;
        }

        int applyCount = Math.Min(numoftimes_, 100);

        if (applyCount <= 0)
        {
            return text;
        }

        for (int index = 0; index < applyCount; index++)
        {
            text = ApplyOnce(tn, text, title);
        }

        return text;
    }

    /// <summary>
    /// Applies this rule to the supplied text the configured number
    /// of times independently of the user interface.
    /// </summary>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text, or the original text when the rule is
    /// disabled, the input is empty, or the configured application
    /// count is not positive.
    /// </returns>
    public override string Apply(
        string text,
        string title)
    {
        if (string.IsNullOrEmpty(text) || !enabled_)
        {
            return text;
        }

        int applyCount = Math.Min(numoftimes_, 100);

        if (applyCount <= 0)
        {
            return text;
        }

        for (int index = 0; index < applyCount; index++)
        {
            text = ApplyOnce(text, title);
        }

        return text;
    }

    /// <summary>
    /// Applies this rule once using the configured rule type.
    /// </summary>
    /// <param name="tn">
    /// The tree node associated with the rule being applied.
    /// </param>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text.
    /// </returns>
    private static string ApplyOnce(
        TreeNode tn,
        string text,
        string title)
    {
        Rule rule = (Rule)tn.Tag;

        if (rule.ruletype_ == T.OnWholePage)
        {
            return ApplyOn(tn, text, title);
        }

        return rule.ruletype_ == T.InsideTemplate
            ? ApplyInsideTemplate(tn, text, title)
            : text;
    }

    /// <summary>
    /// Applies this rule once using the configured rule type
    /// independently of the user interface.
    /// </summary>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text.
    /// </returns>
    private string ApplyOnce(
        string text,
        string title)
    {
        if (ruletype_ == T.OnWholePage)
        {
            return ApplyOn(text, title);
        }

        return ruletype_ == T.InsideTemplate
            ? ApplyInsideTemplate(text, title)
            : text;
    }

    /// <summary>
    /// Applies the legacy rule tree independently to each
    /// applicable template invocation.
    /// </summary>
    /// <param name="tn">
    /// The tree node associated with the rule being applied.
    /// </param>
    /// <param name="text">
    /// The text containing the template invocations to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text.
    /// </returns>
    private static string ApplyInsideTemplate(
        TreeNode tn,
        string text,
        string title)
    {
        return ApplyInsideTemplate(
            text,
            template => CheckIf(tn, template),
            template => ApplyOn(tn, template, title));
    }

    /// <summary>
    /// Applies this rule independently to each applicable
    /// template invocation without requiring a user-interface tree.
    /// </summary>
    /// <param name="text">
    /// The text containing the template invocations to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text.
    /// </returns>
    private string ApplyInsideTemplate(
        string text,
        string title)
    {
        return ApplyInsideTemplate(
            text,
            CheckIf,
            template => ApplyOn(template, title));
    }

    /// <summary>
    /// Processes applicable template invocations, including nested
    /// template calls, using the supplied condition and replacement
    /// operations.
    /// </summary>
    /// <param name="text">
    /// The text containing the template invocations to process.
    /// </param>
    /// <param name="check">
    /// The operation used to evaluate template conditions.
    /// </param>
    /// <param name="apply">
    /// The operation used to process matching templates.
    /// </param>
    /// <returns>
    /// The text after applicable template invocations have
    /// been processed.
    /// </returns>
    private static string ApplyInsideTemplate(
        string text,
        Func<string, bool> check,
        Func<string, string> apply)
    {
        string result = text;

        foreach (string template in Parsers.GetAllTemplateDetail(text))
        {
            if (check(template))
            {
                result = result.Replace(
                    template,
                    apply(template));
            }
        }

        return result;
    }

    /// <summary>
    /// Determines whether the supplied text satisfies the
    /// conditions of the rule associated with the legacy tree node.
    /// </summary>
    /// <param name="tn">
    /// The tree node associated with the rule being evaluated.
    /// </param>
    /// <param name="text">
    /// The text to evaluate.
    /// </param>
    /// <returns>
    /// Whether all configured conditions are satisfied.
    /// </returns>
    private static bool CheckIf(
        TreeNode tn,
        string text)
    {
        Rule rule = (Rule)tn.Tag;

        return rule.CheckIf(text);
    }

    /// <summary>
    /// Determines whether the supplied text satisfies this
    /// rule's optional contains and does-not-contain conditions.
    /// </summary>
    /// <param name="text">
    /// The text to evaluate.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if all configured conditions
    /// are satisfied; otherwise, <see langword="false"/>.
    /// </returns>
    private bool CheckIf(string text)
    {
        StringComparison comparison =
            (ifRegexOptions_ & RegexOptions.IgnoreCase) != 0
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

        if (!string.IsNullOrEmpty(ifContains_))
        {
            bool contains =
                ifIsRegex_
                    ? Regex.IsMatch(
                        text,
                        ifContains_,
                        ifRegexOptions_)
                    : text.IndexOf(
                        ifContains_,
                        comparison) >= 0;

            if (!contains)
            {
                return false;
            }
        }

        if (!string.IsNullOrEmpty(ifNotContains_))
        {
            bool containsExcludedText =
                ifIsRegex_
                    ? Regex.IsMatch(
                        text,
                        ifNotContains_,
                        ifRegexOptions_)
                    : text.IndexOf(
                        ifNotContains_,
                        comparison) >= 0;

            if (containsExcludedText)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Applies the configured replacement and then executes
    /// child rules from the legacy rule tree.
    /// </summary>
    /// <param name="tn">
    /// The tree node associated with the rule being applied.
    /// </param>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text.
    /// </returns>
    private static string ReplaceOn(
        TreeNode tn,
        string text,
        string title)
    {
        Rule rule = (Rule)tn.Tag;

        text = rule.ApplyReplacement(text, title);

        foreach (TreeNode childNode in tn.Nodes)
        {
            IRule childRule = (IRule)childNode.Tag;

            text = childRule.Apply(
                childNode,
                text,
                title);
        }

        return text;
    }

    /// <summary>
    /// Applies the configured replacement and then executes
    /// child rules from the rule model.
    /// </summary>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text.
    /// </returns>
    private string ReplaceOn(
        string text,
        string title)
    {
        text = ApplyReplacement(text, title);

        if (Children != null)
        {
            foreach (IRule childRule in Children)
            {
                text = childRule.Apply(text, title);
            }
        }

        return text;
    }

    /// <summary>
    /// Applies the configured text replacement without
    /// executing child rules.
    /// </summary>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The text after the configured replacement has been
    /// applied, or the original text when no replacement
    /// expression is configured.
    /// </returns>
    private string ApplyReplacement(
        string text,
        string title)
    {
        if (string.IsNullOrEmpty(replace_))
        {
            return text;
        }

        string pattern =
            Tools.ApplyKeyWords(
                title,
                replace_,
                true);

        string replacement =
            Tools.ApplyKeyWords(
                title,
                with_);

        if (!regex_)
        {
            pattern = Regex.Escape(pattern);
        }

        // Convert escaped newline sequences into actual newline
        // characters before applying the replacement.
        replacement = replacement
            .Replace(@"\r", "\r")
            .Replace(@"\n", "\n");

        return Regex.Replace(
            text,
            pattern,
            replacement,
            regexOptions_);
    }

    /// <summary>
    /// Applies this rule when the supplied text satisfies its configured
    /// conditions.
    /// </summary>
    /// <param name="tn">
    /// The tree node associated with the rule being applied.
    /// </param>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text when the conditions are satisfied; otherwise, the
    /// original text.
    /// </returns>
    private static string ApplyOn(
        TreeNode tn,
        string text,
        string title)
    {
        return CheckIf(tn, text)
            ? ReplaceOn(tn, text, title)
            : text;
    }

    /// <summary>
    /// Applies this rule independently of the user interface
    /// when the supplied text satisfies its configured conditions.
    /// </summary>
    /// <param name="text">
    /// The text to process.
    /// </param>
    /// <param name="title">
    /// The title of the page being processed.
    /// </param>
    /// <returns>
    /// The processed text when the conditions are satisfied;
    /// otherwise, the original text.
    /// </returns>
    private string ApplyOn(
        string text,
        string title)
    {
        return CheckIf(text)
            ? ReplaceOn(text, title)
            : text;
    }
}