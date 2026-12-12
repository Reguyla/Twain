using System;
using Avalonia.Controls;

namespace Twain.UI.Captcha;

/// <summary>
/// Displays the verification controls for a pending
/// CAPTCHA challenge.
/// </summary>
public partial class CaptchaWindow : Window
{
    private CaptchaViewModel? _viewModel;

    private bool _allowClose;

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
                _viewModel.CancelCommand.Execute(null);
            }

            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -=
                ViewModel_CloseRequested;
        }

        base.OnClosed(e);
    }
}