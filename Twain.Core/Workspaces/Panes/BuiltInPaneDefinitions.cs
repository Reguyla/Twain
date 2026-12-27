namespace Twain.Core.Workspaces.Panes;

/// <summary>
/// Provides definitions for panes included with Twain.
/// </summary>
public static class BuiltInPaneDefinitions
{
    /// <summary>
    /// Gets the built-in page editor pane definition.
    /// </summary>
    public static PaneDefinition ArticleEditor { get; } = new(
        BuiltInPaneIds.ArticleEditor,
        "Page Editor",
        PaneKind.Document,
        WorkspaceRegion.Bottom,
        PaneCapabilities.Closable |
        PaneCapabilities.Movable |
        PaneCapabilities.Resizable |
        PaneCapabilities.Floatable,
        true);

    /// <summary>
    /// Gets the built-in Make list pane definition.
    /// </summary>
    public static PaneDefinition ArticleList { get; } = new(
        BuiltInPaneIds.ArticleList,
        "Make List",
        PaneKind.Navigation,
        WorkspaceRegion.Left,
        PaneCapabilities.Closable |
        PaneCapabilities.Movable |
        PaneCapabilities.Resizable |
        PaneCapabilities.Floatable,
        true);

    /// <summary>
    /// Gets the built-in diff pane definition.
    /// </summary>
    public static PaneDefinition Diff { get; } = new(
        BuiltInPaneIds.Diff,
        "Diff",
        PaneKind.Tool,
        WorkspaceRegion.Document,
        PaneCapabilities.Closable |
        PaneCapabilities.Movable |
        PaneCapabilities.Resizable |
        PaneCapabilities.Floatable,
        true);

    /// <summary>
    /// Gets the built-in options pane definition.
    /// </summary>
    public static PaneDefinition Options { get; } = new(
        BuiltInPaneIds.Options,
        "Options",
        PaneKind.Tool,
        WorkspaceRegion.Center,
        PaneCapabilities.Closable |
        PaneCapabilities.Movable |
        PaneCapabilities.Resizable |
        PaneCapabilities.Floatable,
        true);

    /// <summary>
    /// Gets the built-in wikilink management pane definition.
    /// </summary>
    public static PaneDefinition WikilinkManagement { get; } = new(
        BuiltInPaneIds.WikilinkManagement,
        "Wikilink Management",
        PaneKind.Tool,
        WorkspaceRegion.Center,
        PaneCapabilities.Closable |
        PaneCapabilities.Movable |
        PaneCapabilities.Resizable |
        PaneCapabilities.Floatable,
        true);
}