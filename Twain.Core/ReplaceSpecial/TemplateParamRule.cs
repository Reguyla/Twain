/*
    Copyright (C) 2007 Martin Richards

    This program is free software; you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation; either version 2 of the License, or
    (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program; if not, write to the Free Software
    Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
*/

using System.Windows.Forms;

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

    public override string Apply(TreeNode tn, string text, string title)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        if (!enabled_)
            return text;

        string pattern = "(\\|[\\s]*)" + ParamName + "([\\s]*=)";

        text = Regex.Replace(text, pattern, "$1" + NewParamName + "$2");

        foreach (TreeNode t in tn.Nodes)
        {
            IRule sr = (IRule)t.Tag;
            text = sr.Apply(t, text, title);
        }

        return text;
    }

    /// <summary>
    /// Applies the template parameter replacement and executes
    /// child rules in their configured order without requiring
    /// a user-interface tree.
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