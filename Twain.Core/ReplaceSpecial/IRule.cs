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

namespace Twain.Core.ReplaceSpecial;

// TODO: Consider renaming IRule during a future compatibility-breaking cleanup.
// Despite the "I" prefix, this type is an abstract base class rather than an
// interface.
//
// TODO: Review public mutable fields such as enabled_ and Children. Prefer
// properties or encapsulated collections once XML serialization and existing
// callers have been verified.

/// <summary>
/// Defines the base behavior for a ReplaceSpecial rule, including rule
/// configuration, cloning, and text processing.
/// </summary>
/// <remarks>
/// Derived rule types provide their own UI-independent text-processing
/// behavior and execute applicable child rules through the rule hierarchy.
/// </remarks>
[System.Xml.Serialization.XmlInclude(typeof(Rule))]
[System.Xml.Serialization.XmlInclude(typeof(TemplateParamRule))]
[System.Xml.Serialization.XmlInclude(typeof(InTemplateRule))]
public abstract class IRule : ICloneable
{
    /// <summary>
    /// Indicates whether the rule is enabled.
    /// </summary>
    /// <remarks>
    /// This legacy public field is retained for compatibility with existing
    /// serialization and callers.
    /// </remarks>
    public bool enabled_ = true;

    /// <summary>
    /// Stores child rules associated with this rule.
    /// </summary>
    /// <remarks>
    /// This legacy mutable collection field is retained for compatibility.
    /// </remarks>
    public List<IRule>? Children;

    /// <summary>
    /// Gets or sets the display name of the rule.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Applies this rule and its applicable child rules to the
    /// supplied text independently of the user interface.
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
    public abstract string Apply(
        string text,
        string title);

    /// <summary>
    /// Creates a copy of the rule.
    /// </summary>
    /// <returns>
    /// A cloned rule instance.
    /// </returns>
    public abstract object Clone();
}