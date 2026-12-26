using Avalonia.Controls;
using Avalonia.Threading;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core.API.Captcha;
using Twain.UI.Captcha.BrowserVerification;

namespace Twain.UI.Captcha;

/// <summary>
/// Displays the verification controls for a pending
/// CAPTCHA challenge.
/// </summary>
public partial class CaptchaWindow : Window
{
    private CaptchaViewModel? _viewModel;

    private bool _allowClose;

    private bool _webViewReady;

    private readonly CancellationTokenSource _imageLoadingCancellation = new();

    private bool _isBrowserVerificationRunning;
    private bool _isWindowClosed;

    private CancellationTokenSource? _browserVerificationCancellation;

    public CaptchaWindow()
    {
        InitializeComponent();
    }

    public CaptchaWindow(
        CaptchaViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;

        DataContext = viewModel;

        CaptchaWebView.AdapterCreated +=
            CaptchaWebView_AdapterCreated;

        CaptchaWebView.AdapterDestroyed +=
            CaptchaWebView_AdapterDestroyed;

        CaptchaWebView.NewWindowRequested +=
            CaptchaWebView_NewWindowRequested;

        CaptchaWebView.NavigationStarted +=
            CaptchaWebView_NavigationStarted;

        viewModel.CloseRequested +=
            ViewModel_CloseRequested;

        Opened += async (_, _) =>
        {
            if (viewModel.IsManualAnswerChallenge)
            {
                AnswerTextBox.Focus();
            }

            if (viewModel.IsImageChallenge)
            {
                await viewModel.LoadChallengeImageAsync(
                    _imageLoadingCancellation.Token);
            }
        };
    }

    /// <summary>
    /// Observes navigation within the CAPTCHA browser.
    /// </summary>
    private void CaptchaWebView_NavigationStarted(
        object? sender,
        WebViewNavigationStartingEventArgs e)
    {
        System.Diagnostics.Debug.WriteLine(
            $"CAPTCHA browser navigation scheme: {e.Request?.Scheme}");
    }

    /// <summary>
    /// Prevents CAPTCHA verification from opening
    /// unexpected browser windows.
    /// </summary>
    private void CaptchaWebView_NewWindowRequested(
        object? sender,
        WebViewNewWindowRequestedEventArgs e)
    {
        e.Handled = true;
    }

    private async void ReloadCaptchaImageButton_Click(
        object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_viewModel is null ||
            _viewModel.IsSubmitting ||
            _viewModel.IsImageLoading)
        {
            return;
        }

        await _viewModel.LoadChallengeImageAsync(
            _imageLoadingCancellation.Token);
    }

    /// <summary>
    /// Initializes the browser verification interface when
    /// the native browser adapter becomes available.
    /// </summary>
    private async void CaptchaWebView_AdapterCreated(
        object? sender,
        WebViewAdapterEventArgs e)
    {
        _webViewReady = true;

        try
        {
            await InitializeBrowserVerificationAsync();
        }
        catch (Exception)
        {
            if (_viewModel is not null)
            {
                _viewModel.StatusMessage =
                    "Unable to initialize browser verification.";
            }
        }
    }

    /// <summary>
    /// Handles destruction of the browser adapter and cancels
    /// any active browser verification operation.
    /// </summary>
    private void CaptchaWebView_AdapterDestroyed(
        object? sender,
        EventArgs e)
    {
        _webViewReady = false;

        if (_isWindowClosed)
            return;

        _browserVerificationCancellation?.Cancel();

        if (_viewModel is not null &&
            _viewModel.IsBrowserChallenge &&
            !_viewModel.IsSubmitting)
        {
            _viewModel.StatusMessage =
                "The CAPTCHA browser is no longer available.";
        }
    }

    /// <summary>
    /// Initializes browser-based verification for the current
    /// CAPTCHA provider and submits its response when completed.
    /// </summary>
    private async Task InitializeBrowserVerificationAsync()
    {
        if (!_webViewReady ||
            _isWindowClosed ||
            _isBrowserVerificationRunning ||
            _viewModel is null ||
            !_viewModel.IsBrowserChallenge ||
            _viewModel.IsSubmitting)
        {
            return;
        }

        CaptchaViewModel viewModel = _viewModel;
        CaptchaPendingEdit pendingEdit = viewModel.PendingEdit;

        if (viewModel.Provider != CaptchaProvider.HCaptcha)
        {
            viewModel.StatusMessage =
                $"{viewModel.Provider} verification is not yet supported " +
                "by Twain. Your edit has not been submitted.";

            return;
        }

        using CancellationTokenSource cancellation = new();

        _browserVerificationCancellation = cancellation;
        _isBrowserVerificationRunning = true;
        bool initializeReplacementChallenge = false;

        try
        {
            viewModel.StatusMessage =
                "Initializing hCaptcha verification...";

            ICaptchaBrowserProvider provider =
                new HCaptchaBrowserProvider();

            IReadOnlyDictionary<string, string> response =
                await provider.CollectResponseAsync(
                    CaptchaWebView,
                    pendingEdit,
                    cancellation.Token);

            cancellation.Token.ThrowIfCancellationRequested();

            if (_isWindowClosed ||
                !ReferenceEquals(_viewModel, viewModel) ||
                !ReferenceEquals(viewModel.PendingEdit, pendingEdit))
            {
                return;
            }

            await viewModel.SubmitBrowserResponseAsync(
                response,
                cancellation.Token);

            initializeReplacementChallenge =
                !_isWindowClosed &&
                !cancellation.IsCancellationRequested &&
                ReferenceEquals(_viewModel, viewModel) &&
                !ReferenceEquals(viewModel.PendingEdit, pendingEdit) &&
                viewModel.IsBrowserChallenge;
        }
        catch (OperationCanceledException)
        {
            // Verification was cancelled.
        }
        catch (NotSupportedException)
        {
            if (!_isWindowClosed &&
                ReferenceEquals(_viewModel, viewModel))
            {
                viewModel.StatusMessage =
                    "This wiki's hCaptcha configuration is not " +
                    "currently supported by Twain. Your edit has " +
                    "not been submitted.";
            }
        }
        catch (InvalidOperationException)
        {
            if (!_isWindowClosed &&
                ReferenceEquals(_viewModel, viewModel))
            {
                viewModel.StatusMessage =
                    "Unable to initialize or complete hCaptcha " +
                    "verification. Your edit remains pending.";
            }
        }
        catch (TimeoutException)
        {
            if (!_isWindowClosed &&
                ReferenceEquals(_viewModel, viewModel))
            {
                viewModel.StatusMessage =
                    "The CAPTCHA browser did not initialize in time. " +
                    "Your edit has not been submitted.";
            }
        }
        catch (Exception)
        {
            if (!_isWindowClosed &&
                ReferenceEquals(_viewModel, viewModel))
            {
                viewModel.StatusMessage =
                    "An unexpected browser verification error occurred. " +
                    "Check the editing status before retrying.";
            }
        }
        finally
        {
            _browserVerificationCancellation = null;
            _isBrowserVerificationRunning = false;
        }
        if (initializeReplacementChallenge)
        {
            Dispatcher.UIThread.Post(() =>
            {
                _ = InitializeBrowserVerificationAsync();
            });
        }
    }

    private void ViewModel_CloseRequested(
        bool saved)
    {
        _allowClose = true;

        Close(saved);
    }

    protected override void OnClosing(
        WindowClosingEventArgs e)
    {
        if (!_allowClose && _viewModel is not null)
        {
            e.Cancel = true;

            if (!_viewModel.IsSubmitting)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (!_allowClose &&
                        _viewModel.CancelCommand.CanExecute(null))
                    {
                        _viewModel.CancelCommand.Execute(null);
                    }
                });
            }

            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _isWindowClosed = true;
        _webViewReady = false;

        _browserVerificationCancellation?.Cancel();

        _imageLoadingCancellation.Cancel();
        _imageLoadingCancellation.Dispose();

        CaptchaWebView.AdapterCreated -=
            CaptchaWebView_AdapterCreated;

        CaptchaWebView.AdapterDestroyed -=
            CaptchaWebView_AdapterDestroyed;

        CaptchaWebView.NewWindowRequested -=
            CaptchaWebView_NewWindowRequested;

        CaptchaWebView.NavigationStarted -=
            CaptchaWebView_NavigationStarted;

        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -=
                ViewModel_CloseRequested;

            _viewModel.ReleaseChallengeImage();
        }

        base.OnClosed(e);
    }
}