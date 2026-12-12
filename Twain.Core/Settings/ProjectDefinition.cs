namespace Twain.Core.Settings;

/// <summary>
/// Defines and provides centralized configuration capabilities
/// for supported wiki projects.
/// </summary>
internal sealed record ProjectDefinition(
    bool SupportsLanguageSelection = false,
    bool UsesCustomProjectControls = false,
    bool SupportsCustomConnectionSettings = false,
    bool RequiresHttps = false,
    bool RequiresCustomProject = false,
    string ProjectPostfix = "")
{
    private static readonly ProjectDefinition Multilingual = new(
        SupportsLanguageSelection: true);

    private static readonly ProjectDefinition Monolingual = new();

    private static readonly ProjectDefinition Custom = new(
        UsesCustomProjectControls: true,
        SupportsCustomConnectionSettings: true,
        RequiresCustomProject: true);

    private static readonly ProjectDefinition Wikia =
        CreateHostedProject(".wikia.com");

    private static readonly ProjectDefinition Fandom =
        CreateHostedProject(".fandom.com");

    private static readonly ProjectDefinition Miraheze =
        CreateHostedProject(".miraheze.org");

    /// <summary>
    /// Creates a definition for a hosted wiki provider.
    /// </summary>
    private static ProjectDefinition CreateHostedProject(
        string postfix)
    {
        return new ProjectDefinition(
            UsesCustomProjectControls: true,
            RequiresHttps: true,
            RequiresCustomProject: true,
            ProjectPostfix: postfix);
    }

    /// <summary>
    /// Gets the configuration definition for the specified wiki project.
    /// </summary>
    public static ProjectDefinition Get(
        ProjectEnum project)
    {
        return project switch
        {
            ProjectEnum.wikia => Wikia,
            ProjectEnum.fandom => Fandom,
            ProjectEnum.miraheze => Miraheze,
            ProjectEnum.custom => Custom,

            _ => project < ProjectEnum.species
                ? Multilingual
                : Monolingual
        };
    }
}