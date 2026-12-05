using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using System.Threading.Tasks;
using Twain.Core;
using Twain.Core.Lists.Providers;
using Twain.Core.Updates;
using Twain.Core.Versioning;
using Twain.UI.BotSettings;
using Twain.UI.ErrorHandling;
using Twain.UI.Lists.Providers;
using Twain.UI.Settings;
using Twain.UI.Shell;
using Twain.UI.Splash;
using Twain.UI.Templates;
using Twain.UI.Themes;
using Twain.UI.Views.Shell;

namespace Twain.UI;

/// <summary>
/// Represents the Twain Avalonia application and configures application-wide
/// startup behavior.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Gets or sets the factory used to create the application update service.
    /// </summary>
    /// <remarks>
    /// The desktop host supplies the platform-specific implementation so the UI
    /// depends only on the Twain update abstraction and not on Velopack.
    /// </remarks>
    public static Func<IUpdateService>? UpdateServiceFactory { get; set; }

    /// <summary>
    /// Gets or sets the host-supplied action used to perform a system
    /// power operation after article processing completes.
    /// </summary>
    /// <remarks>
    /// The desktop host supplies the platform-specific implementation so
    /// the UI does not depend on operating-system-specific APIs.
    /// </remarks>
    public static Action<BotShutdownAction>? SystemPowerAction { get; set; }

    /// <summary>
    /// Loads the application's XAML resources and initializes the Avalonia
    /// application infrastructure.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>
    /// Completes application startup by creating the main shell window and
    /// assigning its root view model.
    /// </summary>
    /// <remarks>
    /// For desktop application lifetimes, the application creates a single
    /// <see cref="ShellWindow"/> and assigns a corresponding
    /// <see cref="ShellViewModel"/> as its data context. Future platform-
    /// specific application lifetimes, such as mobile, may provide different
    /// startup behavior.
    /// </remarks>
    public override void OnFrameworkInitializationCompleted()
    {
        ApplicationAppearanceSettings appearanceSettings =
            ApplicationAppearanceSettingsStore.Load();

        // Only apply themes currently supported by Twain.
        // Retired or unknown theme values fall back to Modern Light.
        if (appearanceSettings.Theme is not
            (TwainTheme.ModernLight or TwainTheme.ModernDark))
        {
            appearanceSettings.Theme = TwainTheme.ModernLight;
        }

        ThemeManager.ApplyTheme(appearanceSettings.Theme);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            SplashWindow splash =
                new(ApplicationVersionInfo.ReleaseVersion);

            splash.SetProgress(0, "Starting Twain...");

            desktop.MainWindow = splash;

            splash.Opened += async (_, _) =>
            {
                try
                {
                    await Dispatcher.UIThread.InvokeAsync(
                        () => { },
                        DispatcherPriority.Background);

                    InitializeDesktopShell(
                        desktop,
                        appearanceSettings,
                        splash);
                }
                catch
                {
                    desktop.Shutdown();
                    throw;
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Initializes the desktop shell and application services while
    /// displaying startup progress.
    /// </summary>
    /// <param name="desktop">
    /// The active desktop application lifetime.
    /// </param>
    /// <param name="appearanceSettings">
    /// The application appearance settings loaded during startup.
    /// </param>
    /// <param name="splash">
    /// The splash window displaying startup progress.
    /// </param>
    private static void InitializeDesktopShell(
        IClassicDesktopStyleApplicationLifetime desktop,
        ApplicationAppearanceSettings appearanceSettings,
        SplashWindow splash)
    {
        splash.SetProgress(25, "Initializing workspace...");

        ShellWindow shell =
            new()
            {
                DataContext =
                    new ShellViewModel(
                        updateService: UpdateServiceFactory?.Invoke(),
                        appearanceSettings: appearanceSettings)
            };

        desktop.MainWindow = shell;

        splash.SetProgress(75, "Configuring application services...");

        ErrorHandler.ShowErrorDialog =
            content =>
                ShowErrorDialog(
                    desktop,
                    content);

        ErrorHandler.ShowErrorMessage =
            (message, title) =>
                ShowErrorMessage(
                    desktop,
                    message,
                    title);

        AdvancedRegexHtmlScraper.ShowDialogAsync =
            settings =>
                ShowAdvancedRegexHtmlScraperDialogAsync(
                    desktop,
                    settings);

        SubstTemplates.ShowDialogAsync =
            request =>
                ShowSubstTemplatesDialogAsync(
                    desktop,
                    request);

        splash.SetProgress(100, "Ready");

        shell.Show();

        splash.Close();

        desktop.ShutdownMode =
            ShutdownMode.OnLastWindowClose;
    }

    /// <summary>
    /// Displays unhandled exception information using the Avalonia error window.
    /// </summary>
    /// <param name="desktop">
    /// The active desktop application lifetime.
    /// </param>
    /// <param name="content">
    /// The error information to display.
    /// </param>
    private static void ShowErrorDialog(
        IClassicDesktopStyleApplicationLifetime desktop,
        ErrorHandler.ErrorDialogContent content)
    {
        void Show()
        {
            ErrorHandlerWindow window =
                new(content);

            if (desktop.MainWindow is { IsVisible: true })
            {
                _ = window.ShowDialog(
                    desktop.MainWindow);

                return;
            }

            window.Show();
        }

        if (Dispatcher.UIThread.CheckAccess())
        {
            Show();
            return;
        }

        Dispatcher.UIThread.Post(Show);
    }

    /// <summary>
    /// Displays a simple user-facing error message using Avalonia.
    /// </summary>
    /// <param name="desktop">
    /// The active desktop application lifetime.
    /// </param>
    /// <param name="message">
    /// The message to display.
    /// </param>
    /// <param name="title">
    /// The window title.
    /// </param>
    private static void ShowErrorMessage(
        IClassicDesktopStyleApplicationLifetime desktop,
        string message,
        string title)
    {
        void Show()
        {
            ErrorMessageWindow window =
                new(
                    title,
                    message);

            if (desktop.MainWindow is { IsVisible: true })
            {
                _ = window.ShowDialog(
                    desktop.MainWindow);

                return;
            }

            window.Show();
        }

        if (Dispatcher.UIThread.CheckAccess())
        {
            Show();
            return;
        }

        Dispatcher.UIThread.Post(Show);
    }

    /// <summary>
    /// Displays the Advanced Regex HTML Scraper dialog using Avalonia.
    /// </summary>
    /// <param name="desktop">
    /// The active desktop application lifetime.
    /// </param>
    /// <param name="settings">
    /// The current scraper settings, if any.
    /// </param>
    /// <returns>
    /// The selected scraper settings, or <see langword="null"/> when the dialog
    /// is cancelled or no visible owner window is available.
    /// </returns>
    private static Task<AdvancedRegexHtmlScraper.ScraperSettings?>
        ShowAdvancedRegexHtmlScraperDialogAsync(
            IClassicDesktopStyleApplicationLifetime desktop,
            AdvancedRegexHtmlScraper.ScraperSettings? settings)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            return ShowAdvancedRegexHtmlScraperDialogOnUiThreadAsync(
                desktop,
                settings);
        }

        TaskCompletionSource<
            AdvancedRegexHtmlScraper.ScraperSettings?> completion =
            new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        Dispatcher.UIThread.Post(
            async () =>
            {
                try
                {
                    AdvancedRegexHtmlScraper.ScraperSettings? result =
                        await ShowAdvancedRegexHtmlScraperDialogOnUiThreadAsync(
                            desktop,
                            settings);

                    completion.SetResult(
                        result);
                }
                catch (Exception exception)
                {
                    completion.SetException(
                        exception);
                }
            });

        return completion.Task;
    }

    /// <summary>
    /// Displays the Advanced Regex HTML Scraper dialog on the Avalonia UI thread.
    /// </summary>
    private static async Task<
        AdvancedRegexHtmlScraper.ScraperSettings?>
        ShowAdvancedRegexHtmlScraperDialogOnUiThreadAsync(
            IClassicDesktopStyleApplicationLifetime desktop,
            AdvancedRegexHtmlScraper.ScraperSettings? settings)
    {
        if (desktop.MainWindow is not { IsVisible: true } owner)
        {
            return null;
        }

        AdvancedRegexHtmlScraperWindow window =
            new(settings);

        bool accepted =
            await window.ShowDialog<bool>(
                owner);

        return accepted
            ? window.CreateSettings()
            : null;
    }

    /// <summary>
    /// Displays the template-substitution settings dialog using Avalonia.
    /// </summary>
    /// <param name="desktop">
    /// The active desktop application lifetime.
    /// </param>
    /// <param name="request">
    /// The current template-substitution settings.
    /// </param>
    /// <returns>
    /// The settings selected by the user, or <see langword="null"/> when the
    /// dialog is cancelled or no visible owner window is available.
    /// </returns>
    private static Task<SubstTemplates.DialogSelection?>
        ShowSubstTemplatesDialogAsync(
            IClassicDesktopStyleApplicationLifetime desktop,
            SubstTemplates.DialogRequest request)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            return ShowSubstTemplatesDialogOnUiThreadAsync(
                desktop,
                request);
        }

        TaskCompletionSource<
            SubstTemplates.DialogSelection?> completion =
            new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        Dispatcher.UIThread.Post(
            async () =>
            {
                try
                {
                    SubstTemplates.DialogSelection? selection =
                        await ShowSubstTemplatesDialogOnUiThreadAsync(
                            desktop,
                            request);

                    completion.SetResult(
                        selection);
                }
                catch (Exception exception)
                {
                    completion.SetException(
                        exception);
                }
            });

        return completion.Task;
    }

    /// <summary>
    /// Displays the template-substitution settings dialog on the Avalonia UI
    /// thread.
    /// </summary>
    private static async Task<SubstTemplates.DialogSelection?>
        ShowSubstTemplatesDialogOnUiThreadAsync(
            IClassicDesktopStyleApplicationLifetime desktop,
            SubstTemplates.DialogRequest request)
    {
        if (desktop.MainWindow is not { IsVisible: true } owner)
        {
            return null;
        }

        SubstTemplatesWindow window =
            new(
                request.TemplateList,
                request.ExpandRecursively,
                request.IgnoreUnformatted,
                request.IncludeComments);

        bool accepted =
            await window.ShowDialog<bool>(
                owner);

        if (!accepted)
        {
            return null;
        }

        return new SubstTemplates.DialogSelection(
            [.. window.TemplateList],
            window.ExpandRecursively,
            window.IgnoreUnformatted,
            window.IncludeComments);
    }
}