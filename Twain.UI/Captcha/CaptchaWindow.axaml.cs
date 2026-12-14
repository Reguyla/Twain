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
    /// Initializes browser-based verification for the current
    /// CAPTCHA provider and submits its response when completed.
    /// </summary>
    private async Task InitializeBrowserVerificationAsync()
    {
        if (!_webViewReady ||
            _viewModel is null ||
            !_viewModel.IsBrowserChallenge ||
            _viewModel.IsSubmitting)
        {
            return;
        }

        if (_viewModel.Provider != CaptchaProvider.HCaptcha)
        {
            _viewModel.StatusMessage =
                $"Browser verification for {_viewModel.Provider} " +
                "is not yet implemented.";

            return;
        }

        try
        {
            _viewModel.StatusMessage =
                "Initializing hCaptcha verification...";

            HCaptchaBrowserProvider provider = new();

            IReadOnlyDictionary<string, string> response =
                await provider.CollectResponseAsync(
                    CaptchaWebView,
                    _viewModel.PendingEdit,
                    _imageLoadingCancellation.Token);

            if (_viewModel is null ||
                _imageLoadingCancellation.IsCancellationRequested)
            {
                return;
            }

            await _viewModel.SubmitBrowserResponseAsync(
                response,
                _imageLoadingCancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // Closing the window cancels browser verification.
        }
        catch (Exception)
        {
            if (_viewModel is not null)
            {
                _viewModel.StatusMessage =
                    "Unable to complete hCaptcha verification.";
            }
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
        _webViewReady = false;

        _imageLoadingCancellation.Cancel();
        _imageLoadingCancellation.Dispose();

        CaptchaWebView.AdapterCreated -=
            CaptchaWebView_AdapterCreated;

        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -=
                ViewModel_CloseRequested;

            _viewModel.ReleaseChallengeImage();
        }

        base.OnClosed(e);
    }
}