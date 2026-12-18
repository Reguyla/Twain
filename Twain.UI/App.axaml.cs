using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Twain.Core;
using Twain.Core.Updates;
using Twain.Core.Versioning;
using Twain.UI.BotSettings;
using Twain.UI.ErrorHandling;
using Twain.UI.Settings;
using Twain.UI.Shell;
using Twain.UI.Splash;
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
}