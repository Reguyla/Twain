using Twain.Core.Parse;

namespace Twain.Core.Settings;

/// <summary>
/// Provides UI-independent behavior used by the user-settings interface.
/// </summary>
public static class UserSettingsHelper
{
    private static readonly Regex CustomProjectRegex = new(
        @"^.*?://(?:([\w/\.-]+?)/(?:index|api)\.php|([\w/\.-]+)).*$",
        RegexOptions.Compiled |
        RegexOptions.IgnoreCase |
        RegexOptions.CultureInvariant);

    /// <summary>
    /// Describes the settings-interface capabilities of a wiki project.
    /// </summary>
    public sealed record ProjectSettingsState(
        bool SupportsLanguageSelection,
        IReadOnlyList<string> Languages,
        bool UsesCustomProjectControls,
        bool SupportsCustomConnectionSettings,
        bool RequiresHttps,
        bool RequiresCustomProject,
        string ProjectPostfix);

    /// <summary>
    /// Normalizes a wiki language code for selection.
    /// </summary>
    public static string NormalizeLanguageCode(
        string language)
    {
        ArgumentNullException.ThrowIfNull(language);

        return language.ToLowerInvariant();
    }


    /// <summary>
    /// Gets the protocol selector index for the supplied protocol.
    /// </summary>
    public static int GetProtocolSelectionIndex(
        string protocol)
    {
        ArgumentNullException.ThrowIfNull(protocol);

        return string.Equals(
            protocol,
            "http://",
            StringComparison.Ordinal)
            ? 1
            : 0;
    }

    /// <summary>
    /// Normalizes a custom wiki project value.
    /// </summary>
    public static string NormalizeCustomProject(
        string? customProject,
        ProjectEnum project)
    {
        string normalized =
            CustomProjectRegex.Replace(
                (customProject ?? string.Empty).Trim(),
                "$1$2");

        normalized =
            normalized.TrimEnd('/');

        if (normalized.Length > 0 &&
            project == ProjectEnum.custom)
        {
            normalized += "/";
        }

        return normalized;
    }

    /// <summary>
    /// Gets the settings-interface capabilities for the specified wiki project.
    /// </summary>
    /// <param name="project">
    /// The wiki project to evaluate.
    /// </param>
    /// <returns>
    /// The settings state associated with the selected project.
    /// </returns>
    public static ProjectSettingsState GetProjectSettingsState(
        ProjectEnum project)
    {
        ProjectDefinition definition =
            ProjectDefinition.Get(project);

        return new ProjectSettingsState(
            definition.SupportsLanguageSelection,
            GetLanguagesForProject(project),
            definition.UsesCustomProjectControls,
            definition.SupportsCustomConnectionSettings,
            definition.RequiresHttps,
            definition.RequiresCustomProject,
            definition.ProjectPostfix);
    }

    /// <summary>
    /// Gets the available wiki languages for the specified project.
    /// </summary>
    /// <param name="project">
    /// The wiki project whose language list should be returned.
    /// </param>
    /// <returns>
    /// The languages supported by the selected project.
    /// </returns>
    public static IReadOnlyList<string> GetLanguagesForProject(
        ProjectEnum project)
    {
        return project switch
        {
            ProjectEnum.wikipedia =>
                SiteMatrix.WikipediaLanguages,

            ProjectEnum.wiktionary =>
                SiteMatrix.WiktionaryLanguages,

            ProjectEnum.wikibooks =>
                SiteMatrix.WikibooksLanguages,

            ProjectEnum.wikinews =>
                SiteMatrix.WikinewsLanguages,

            ProjectEnum.wikiquote =>
                SiteMatrix.WikiquoteLanguages,

            ProjectEnum.wikisource =>
                SiteMatrix.WikisourceLanguages,

            ProjectEnum.wikiversity =>
                SiteMatrix.WikiversityLanguages,

            _ =>
                SiteMatrix.Languages
        };
    }

    /// <summary>
    /// Determines whether the specified project uses custom-project controls.
    /// </summary>
    public static bool UsesCustomProjectControls(
        ProjectEnum project)
    {
        return ProjectDefinition.Get(project)
            .UsesCustomProjectControls;
    }

    /// <summary>
    /// Normalizes the persisted article-load action selection.
    /// </summary>
    /// <remarks>
    /// Legacy selection index 2 represented showing the edit page and is no
    /// longer supported. It is mapped to the default action at index 0.
    /// </remarks>
    /// <param name="selectionIndex">
    /// The stored or selected article-load action index.
    /// </param>
    /// <returns>
    /// The supported article-load action index.
    /// </returns>
    public static int NormalizeOnLoadSelection(
        int selectionIndex)
    {
        return selectionIndex == 2
            ? 0
            : selectionIndex;
    }

    /// <summary>
    /// Determines whether edit-box autosave can remain enabled for the
    /// specified file path.
    /// </summary>
    /// <param name="isEnabled">
    /// Whether autosave is currently enabled.
    /// </param>
    /// <param name="filePath">
    /// The configured autosave file path.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when autosave should remain enabled;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool NormalizeAutoSaveEnabled(
        bool isEnabled,
        string? filePath)
    {
        return isEnabled &&
            !string.IsNullOrWhiteSpace(filePath);
    }

}