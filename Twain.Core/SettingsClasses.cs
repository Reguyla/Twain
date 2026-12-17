/*

Copyright (C) 2007 Martin Richards, Stephen Kennedy

This program is free software; you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation; either version 2 of the License, or
(at your option) any later version.public string TextBoxFont = "Courier New";

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program; if not, write to the Free Software
Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
*/

/*
How to enable a new setting:
 * Add a public serialisable field to the relevant settings class in this code file
 * Add a parameter to the public constructor, so that the UI-value can be stored in the object when saving settings
 * Add code to the object creation line in MakePrefs() in UserSettings.cs - this is where the UI passes it's
   settings state to new SettingsClass objects prior to saving to XML
 * Add code to read the deserialised value in UserSettings.cs:LoadPrefs
*/

using System.Windows.Forms;
using System.Xml.Serialization;
using Twain.Core.GeneralFixes;
using Twain.Core.Parse;
using Twain.Core.Versioning;

namespace Twain.Core.TwainSettings;

// mother class
[Serializable, XmlRoot("AutoWikiBrowserPreferences")]
public class UserPrefs
{
    // the internal constructors are used during deserialisation or when a blank object is required
    public UserPrefs()
    {
        FindAndReplace = new FaRPrefs();
        Editprefs = new EditPrefs();
        List = new ListPrefs();
        SkipOptions = new SkipPrefs();
        General = new GeneralPrefs();
        Disambiguation = new DabPrefs();
        Module = new ModulePrefs();
        Special = new SpecialFilterPrefs();
        Tool = new ToolsPrefs();
        ExternalProgram = new ExternalProgramPrefs();
    }

    // the public constructors are used to create an object with settings from the UI
    public UserPrefs(FaRPrefs mFaRPrefs, EditPrefs mEditprefs, ListPrefs mList, SkipPrefs mSkipOptions,
        GeneralPrefs mGeneral, DabPrefs mDisambiguation, ModulePrefs mModule, ExternalProgramPrefs mExternalProgram, SpecialFilterPrefs mSpecial, ToolsPrefs mTool,
        Dictionary<string, Plugin.IAWBPlugin> plugins)
    {
        LanguageCode = Variables.LangCode;
        Project = Variables.Project;
        CustomProject = Variables.CustomProject;
        Protocol = Variables.Protocol;

        FindAndReplace = mFaRPrefs;
        Editprefs = mEditprefs;
        List = mList;
        SkipOptions = mSkipOptions;
        General = mGeneral;
        Disambiguation = mDisambiguation;
        Module = mModule;
        ExternalProgram = mExternalProgram;
        Special = mSpecial;

        Tool = mTool;

        foreach (KeyValuePair<string, Plugin.IAWBPlugin> a in plugins)
        {
            Plugin.Add(new PluginPrefs(a.Key, a.Value.SaveSettings()));
        }
    }

    [XmlAttribute("xml:space")]
    public string SpacePreserve = "preserve";

    /// <summary>
    /// Identifies the Twain application release associated
    /// with these user preferences.
    /// </summary>
    [XmlAttribute]
    public string Version = ApplicationVersionInfo.ReleaseVersion;
    public ProjectEnum Project = ProjectEnum.wikipedia;
    public string LanguageCode = "en";
    public string CustomProject = string.Empty;
    public string Protocol = "https://";
    public string LoginDomain = string.Empty;

    public bool AutoSaveEnabled = false;

    public ListPrefs List;
    public FaRPrefs FindAndReplace;
    public EditPrefs Editprefs;
    public GeneralPrefs General;
    public SkipPrefs SkipOptions;
    public ModulePrefs Module;
    public ExternalProgramPrefs ExternalProgram;
    public DabPrefs Disambiguation;
    public SpecialFilterPrefs Special;
    public ToolsPrefs Tool;

    public List<PluginPrefs> Plugin = new();

    /// <summary>
    /// Loads user preferences from an Twain settings file.
    /// </summary>
    /// <param name="file">The path of the settings file to load.</param>
    /// <returns>
    /// The deserialized user preferences, or a new empty preferences object when
    /// the settings file is empty.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="file"/> is null, empty, or whitespace.
    /// </exception>
    /// <exception cref="InvalidDataException">
    /// Thrown when the settings file uses the unsupported legacy format.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the settings XML cannot be deserialized.
    /// </exception>
    public static UserPrefs LoadPrefs(string file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(file);

        string settings = File.ReadAllText(file, Encoding.UTF8);

        if (settings.Contains(
                "<projectlang proj=",
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "This file uses an old settings format unsupported by this version of Twain.");
        }

        if (string.IsNullOrWhiteSpace(settings))
        {
            throw new InvalidDataException(
                $"The settings file '{file}' is empty.");
        }

        settings = Regex.Replace(
            settings,
            @"<(/?)\s*SourceIndex>",
            "<$1SelectedProvider>");

        var serializer = new XmlSerializer(
            typeof(UserPrefs),
            new[] { typeof(PrefsKeyPair) });

        using var reader = new StringReader(settings);

        return serializer.Deserialize(reader) as UserPrefs
            ?? throw new InvalidDataException(
                $"The settings file '{file}' did not contain valid Twain user preferences.");
    }

    /// <summary>
    /// Saves user preferences to an XML settings file.
    /// </summary>
    /// <param name="prefs">The preferences to save.</param>
    /// <param name="file">The destination file path.</param>
    public static void SavePrefs(UserPrefs prefs, string file)
    {
        ArgumentNullException.ThrowIfNull(prefs);
        ArgumentException.ThrowIfNullOrWhiteSpace(file);

        prefs.Version = ApplicationVersionInfo.ReleaseVersion;

        List<Type> types = SavePluginSettings(prefs);

        var serializer = new XmlSerializer(
            typeof(UserPrefs),
            types.ToArray());

        using var writer = new StreamWriter(
            file,
            false,
            Encoding.UTF8);

        serializer.Serialize(writer, prefs);
    }

    /// <summary>
    /// Saves the plugin Settings
    /// </summary>
    /// <param name="prefs">UserPrefs object</param>
    /// <returns>A list of the plugin types</returns>
    public static List<Type> SavePluginSettings(UserPrefs prefs)
    {
        List<Type> types = new();
        /* Find out what types the plugins are using for their settings so we can
           add them to the Serializer. The plugin author must ensure s(he) is using
           serializable types.*/

        foreach (PluginPrefs pl in prefs.Plugin)
        {
            if ((pl.PluginSettings != null) && (pl.PluginSettings.Length >= 1))
            {
                foreach (object pl2 in pl.PluginSettings)
                {
                    types.Add(pl2.GetType());
                }
            }
        }
        return types;
    }
}

// find and replace prefs
[Serializable]
public class FaRPrefs
{
    internal FaRPrefs()
    {
    }

    /// <summary>
    /// Fill the object with settings from UI
    /// </summary>
    public FaRPrefs(Parse.FindandReplace findAndReplace,
        ReplaceSpecial.ReplaceSpecial replaceSpecial, TemplateSubstitutionProcessor substTemplates)
    {
        IgnoreSomeText = findAndReplace.IgnoreLinks;
        IgnoreMoreText = findAndReplace.IgnoreMore;
        Replacements = findAndReplace.GetList();
        AdvancedReps = replaceSpecial.GetRules();
        AppendSummary = findAndReplace.AppendToSummary;

        SubstTemplates = substTemplates.TemplateList;
        IncludeComments = substTemplates.IncludeComments;
        ExpandRecursively = substTemplates.ExpandRecursively;
        IgnoreUnformatted = substTemplates.IgnoreUnformatted;
    }

    public bool Enabled = false;
    public bool IgnoreSomeText = false;
    public bool IgnoreMoreText = false;
    public bool AppendSummary = true;
    public List<Parse.Replacement> Replacements = new();

    public List<ReplaceSpecial.IRule> AdvancedReps = new();

    public string[] SubstTemplates = new string[0];
    public bool IncludeComments = false;
    public bool ExpandRecursively = true;
    public bool IgnoreUnformatted = false;
}

/// <summary>
/// Stores the list-maker settings and optionally the current article list.
/// </summary>
[Serializable]
public sealed class ListPrefs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListPrefs"/> class.
    /// </summary>
    /// <remarks>
    /// This constructor is retained for serialization and internal settings
    /// restoration.
    /// </remarks>
    internal ListPrefs()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ListPrefs"/> class from
    /// the current list-maker settings.
    /// </summary>
    /// <param name="listMaker">
    /// The list-maker control whose settings are copied.
    /// </param>
    /// <param name="saveArticleList">
    /// Whether the current article list should be included.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="listMaker"/> is <see langword="null"/>.
    /// </exception>
    public ListPrefs(
        Controls.Lists.ListMaker listMaker,
        bool saveArticleList)
    {
        ArgumentNullException.ThrowIfNull(listMaker);

        ListSource = listMaker.SourceText;
        SelectedProvider = listMaker.SelectedProvider;
        ArticleList =
            saveArticleList
                ? listMaker.GetArticleList()
                : new List<Article>();
    }

    /// <summary>
    /// Gets or sets the source text used to create the article list.
    /// </summary>
    public string ListSource { get; set; } =
        string.Empty;

    /// <summary>
    /// Gets or sets the name of the selected list provider.
    /// </summary>
    public string SelectedProvider { get; set; } =
        "CategoryListProvider";

    /// <summary>
    /// Gets or sets the saved article list.
    /// </summary>
    public List<Article> ArticleList { get; set; } =
        new();
}

// the basic settings
[Serializable]
public class EditPrefs
{
    public bool GeneralFixes = true;
    public bool Tagger = true;
    public bool Unicodify = true;

    public int Recategorisation = 0;
    public string NewCategory = string.Empty;
    public string NewCategory2 = string.Empty;

    public int ReImage = 0;
    public string ImageFind = string.Empty;
    public string Replace = string.Empty;

    public bool SkipIfNoCatChange = false;
    public bool RemoveSortKey = false;
    public bool SkipIfNoImgChange = false;

    public bool AppendText = false;
    public bool AppendTextMetaDataSort = false;
    public bool Append = true;
    public string Text = string.Empty;
    public int Newlines = 2;

    public int AutoDelay = 10;
    public int BotMaxEdits = 0;
    public bool SupressTag = false;

    /// <summary>
    /// Enables automatic article saving in bot mode.
    /// Defaults to false for older Twain settings files.
    /// </summary>
    public bool AutoSaveEnabled = false;

    public bool RegexTypoFix = false;

    /// <summary>
    /// Enables the nudge timer when processing becomes stuck.
    /// </summary>
    public bool NudgeEnabled = false;

    /// <summary>
    /// Skips an article after repeated nudge failures.
    /// </summary>
    public bool SkipAfterRepeatedNudge = false;

    /// <summary>
    /// Enables a system action when processing completes.
    /// </summary>
    public bool AutomaticShutdownEnabled = false;

    /// <summary>
    /// Selected system action to perform after processing.
    /// </summary>
    public string ShutdownAction = "Shutdown";
}

// skip options
[Serializable]
public class SkipPrefs
{
    public bool SkipNonexistent = true;
    public bool Skipexistent = false;
    public bool SkipDontCare = false;
    public bool SkipWhenNoChanges = false;
    public bool SkipSpamFilterBlocked = false;
    public bool SkipInuse = false;
    public bool SkipWhenOnlyWhitespaceChanged = false;
    public bool SkipOnlyGeneralFixChanges = true;
    public bool SkipOnlyMinorGeneralFixChanges = false;
    public bool SkipOnlyCosmetic = false;
    public bool SkipOnlyCasingChanged = false;
    public bool SkipIfRedirect = false;
    public bool SkipIfNoAlerts = false;

    public bool SkipDoes = false;
    public string SkipDoesText = string.Empty;
    public bool SkipDoesRegex = false;
    public bool SkipDoesCaseSensitive = false;
    public bool SkipDoesAfterProcessing = false;

    public bool SkipDoesNot = false;
    public string SkipDoesNotText = string.Empty;
    public bool SkipDoesNotRegex = false;
    public bool SkipDoesNotCaseSensitive = false;
    public bool SkipDoesNotAfterProcessing = false;

    public bool SkipNoFindAndReplace = false;
    public bool SkipMinorFindAndReplace = false;
    public bool SkipNoRegexTypoFix = false;
    public bool SkipNoDisambiguation = false;
    public bool SkipNoLinksOnPage = false;

    public List<int> GeneralSkipList = new();
}

[Serializable]
public class GeneralPrefs
{
    internal GeneralPrefs()
    {
        AutoSaveEdit = new EditBoxAutoSavePrefs();
    }

    public GeneralPrefs(ComboBox.ObjectCollection mSummaries)
    {
        foreach (object s in mSummaries)
            Summaries.Add(s.ToString());
    }

    /// <summary>
    /// Indicates whether regex typo fixing uses the standard
    /// English Wikipedia typo list.
    /// </summary>
    public bool UseWikipediaTypoList { get; set; } = true;

    /// <summary>
    /// Indicates whether regex typo fixing uses a custom
    /// typo list supplied by the editor.
    /// </summary>
    public bool UseCustomTypoList { get; set; } = false;

    /// <summary>
    /// Gets or sets the URL of the custom regex typo list.
    /// </summary>
    public string CustomTypoListUrl { get; set; } = string.Empty;

    public EditBoxAutoSavePrefs AutoSaveEdit;
    public string SelectedSummary = "Clean up";
    public List<string> Summaries = new();

    public string[] PasteMore = { "", "", "", "", "", "", "", "", "", "" };

    public string FindText = string.Empty;
    public bool FindRegex = false;
    public bool FindCaseSensitive = false;

    public bool WordWrap = true;
    public bool ToolBarEnabled = false;
    /// <summary>
    /// Determines whether redirects are followed when opening
    /// articles from the article list.
    /// </summary>
    /// <remarks>
    /// Retains the legacy XML element name for compatibility
    /// with existing settings files.
    /// </remarks>
    [XmlElement("BypassRedirect")]
    public bool FollowRedirects = true;

    /// <summary>
    /// Determines whether redirects within article content
    /// are bypassed while preserving link display text.
    /// </summary>
    public bool BypassWikilinkRedirects = false;
    public bool AutoSaveSettings = false;
    public bool noSectionEditSummary = false;
    public bool restrictDefaultsortAddition = true;
    public bool restrictOrphanTagging = true;
    public bool noMOSComplianceFixes = false;
    public bool syntaxHighlightEditBox = false;
    public bool highlightAllFind = false;
    public bool PreParseMode = false;
    public bool NoAutoChanges = false;
    public int OnLoadAction = 0;
    public bool DiffInBotMode = false;
    public bool Minor = true;
    public int AddToWatchlist = 2; // No change
    public bool TimerEnabled = false;
    public bool SortListAlphabetically = false;
    public bool AddIgnoredToLog = false;
    public bool EditToolbarEnabled = true;
    public bool filterNonMainSpace = false;
    public bool AutoFilterDuplicates = false;
    public bool FocusAtEndOfEditBox = false;
    public bool scrollToUnbalancedBrackets = false;

    public int TextBoxSize = 15;
    public string TextBoxFont = "Courier New";
    public bool EditorLineNumbers = true;
    public bool LowThreadPriority = false;
    public bool Beep = false;
    public bool Flash = false;
    public bool Minimize = false;
    public bool LockSummary = false;
    public bool SaveArticleList = true;
    public bool SuppressUsingTwain = false;
    public bool AddUsingTwainToActionSummaries = false;
    public bool IgnoreNoBots = false;
    public bool ClearPageListOnProjectChange = false;

    public bool SortInterWikiOrder = true;
    public bool ReplaceReferenceTags = true;

    public bool LoggingEnabled = true;

    public List<int> AlertPreferences = new();

    /// <summary>
    /// Stores the editor's individual general-fix selections.
    /// </summary>
    public GeneralFixPreferences GeneralFixPreferences = new();

}

[Serializable]
public class EditBoxAutoSavePrefs
{
    public EditBoxAutoSavePrefs()
    {
        SavePeriod = 30;
    }

    public bool Enabled = false;
    public decimal SavePeriod;
    public string SaveFile = string.Empty;
}

[Serializable]
public class DabPrefs
{
    public bool Enabled = false;
    public string Link = string.Empty;
    public string[] Variants = new string[0];
    public int ContextChars = 20;
}

[Serializable]
public class ModulePrefs
{
    public bool Enabled = false;
    public string Language = string.Empty; // should correspond to C# by default
    public string Code = @"        public string ProcessArticle(string ArticleText, string ArticleTitle, int wikiNamespace, out string Summary, out bool Skip)
        {
            Skip = false;
            Summary = ""test"";

            ArticleText = ""test \r\n\r\n"" + ArticleText;

            return ArticleText;
        }";
}

[Serializable]
public class ExternalProgramPrefs
{
    public bool Enabled = false;
    public bool Skip = false;

    public string Program = string.Empty;
    public string Parameters = string.Empty;

    public bool PassAsFile = true;
    public string OutputFile = string.Empty;
}

[Serializable]
public class SpecialFilterPrefs
{
    public List<int> namespaceValues;

    public bool remDupes = true;
    public bool sortAZ = true;

    public bool filterTitlesThatContain = false;
    public string filterTitlesThatContainText = string.Empty;
    public bool filterTitlesThatDontContain = false;
    public string filterTitlesThatDontContainText = string.Empty;
    public bool areRegex = false;

    public int opType = -1;
    public List<string> remove = new();
}

[Serializable]
public class ToolsPrefs
{
    public int ListComparerUseCurrentArticleList;
    public int ListSplitterUseCurrentArticleList;
    public int DatabaseScannerUseCurrentArticleList;
}

[Serializable]
public class PluginPrefs
{
    internal PluginPrefs()
    {
    }

    public PluginPrefs(string aName, object[] aPluginSettings)
    {
        Name = aName;
        PluginSettings = aPluginSettings;
    }

    public string Name = string.Empty;
    public object[] PluginSettings = null;
}

/// <summary>
/// A generic serialisable settings object for plugins to use
/// </summary>
[Serializable]
public class PrefsKeyPair
{
    public string Name = string.Empty;
    public object Setting = null;

    internal PrefsKeyPair()
    {
    }

    public PrefsKeyPair(string aName, object aSetting)
    {
        Name = aName;
        Setting = aSetting;
    }
}