using Avalonia.Controls;
using Avalonia.Threading;
using System.Threading.Tasks;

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

    public CaptchaWindow()
    {
        InitializeComponent();

        CaptchaWebView.AdapterCreated +=
            CaptchaWebView_AdapterCreated;
    }

    public CaptchaWindow(
        CaptchaViewModel viewModel)
        : this()
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;

        DataContext = viewModel;

        viewModel.CloseRequested +=
            ViewModel_CloseRequested;

        Opened += (_, _) =>
        {
            if (viewModel.IsQuestionChallenge)
            {
                AnswerTextBox.Focus();
            }
        };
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
    /// Initializes the browser content for the current
    /// CAPTCHA challenge.
    /// </summary>
    private async Task InitializeBrowserVerificationAsync()
    {
        if (!_webViewReady ||
            _viewModel is null ||
            !_viewModel.IsBrowserChallenge)
        {
            return;
        }

        await CaptchaWebView.InvokeScript(
            "window.location.href = 'https://test.wikipedia.org/';");

        _viewModel.StatusMessage =
            "Testing browser initialization.";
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

        CaptchaWebView.AdapterCreated -=
            CaptchaWebView_AdapterCreated;

        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -=
                ViewModel_CloseRequested;
        }

        base.OnClosed(e);
    }
}