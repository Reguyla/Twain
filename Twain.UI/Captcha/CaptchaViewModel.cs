using Avalonia.Media.Imaging;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Twain.Core.API.Captcha;
using Twain.UI.Captcha.Imaging;
using Twain.UI.ViewModels.Workspaces;

namespace Twain.UI.Captcha;

/// <summary>
/// Presents a pending CAPTCHA challenge and coordinates
/// human verification of the preserved article edit.
/// </summary>
public sealed partial class CaptchaViewModel : ObservableObject
{
    private readonly WorkspaceViewModel _workspace;

    /// <summary>
    /// Requests closure of the verification dialog.
    /// </summary>
    public event Action<bool>? CloseRequested;

    private readonly ICaptchaImageDecoder _imageDecoder;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyPropertyChangedFor(nameof(ChallengeType))]
    [NotifyPropertyChangedFor(nameof(Question))]
    [NotifyPropertyChangedFor(nameof(IsQuestionChallenge))]
    [NotifyPropertyChangedFor(nameof(IsImageChallenge))]
    [NotifyPropertyChangedFor(nameof(IsManualAnswerChallenge))]
    [NotifyPropertyChangedFor(nameof(IsBrowserChallenge))]
    [NotifyPropertyChangedFor(nameof(IsUnsupportedChallenge))]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    [NotifyPropertyChangedFor(nameof(Provider))]
    [NotifyPropertyChangedFor(nameof(BrowserSiteKey))]
    private CaptchaPendingEdit _pendingEdit;

    /// <summary>
    /// Indicates whether the CAPTCHA requires a browser-based
    /// verification interface.
    /// </summary>
    /// <summary>
    /// Identifies the provider associated with the current challenge.
    /// </summary>
    public CaptchaProvider Provider =>
        CaptchaProviderResolver.Resolve(PendingEdit.Challenge);

    public string BrowserSiteKey =>
        PendingEdit.Challenge.GetParameter("key");

    /// <summary>
    /// Indicates whether the challenge requires browser-based verification.
    /// </summary>
    public bool IsBrowserChallenge =>
        Provider is
            CaptchaProvider.HCaptcha or
            CaptchaProvider.ReCaptcha or
            CaptchaProvider.Turnstile;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private string _answer = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    [NotifyPropertyChangedFor(nameof(CanReloadImage))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    private bool _isSubmitting;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private Bitmap? _challengeImage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    [NotifyPropertyChangedFor(nameof(CanReloadImage))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    private bool _isImageLoading;

    public CaptchaViewModel(
        WorkspaceViewModel workspace,
        CaptchaPendingEdit pendingEdit,
        ICaptchaImageDecoder? imageDecoder = null)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(pendingEdit);

        _workspace = workspace;
        _pendingEdit = pendingEdit;
        _imageDecoder =
            imageDecoder ?? new AvaloniaCaptchaImageDecoder();
    }

    public bool CanReloadImage =>
    !IsImageLoading && !IsSubmitting;

    public bool IsBusy =>
        IsImageLoading || IsSubmitting;

    /// <summary>
    /// Title of the article awaiting verification.
    /// </summary>
    public string PageTitle => PendingEdit.PageTitle;

    /// <summary>
    /// CAPTCHA type reported by the wiki.
    /// </summary>
    public string ChallengeType =>
        string.IsNullOrWhiteSpace(PendingEdit.Challenge.Type)
            ? "Unknown"
            : PendingEdit.Challenge.Type;

    /// <summary>
    /// Human-readable question supplied by the wiki.
    /// </summary>
    public string Question =>
        PendingEdit.Challenge.GetParameter("question");

    /// <summary>
    /// Indicates whether the current challenge can be
    /// presented using a question and answer control.
    /// </summary>
    public bool IsQuestionChallenge =>
        PendingEdit.Challenge.Type is "simple" or "question"
        && !string.IsNullOrWhiteSpace(Question)
        && !string.IsNullOrWhiteSpace(PendingEdit.Challenge.Id);

    /// <summary>
    /// Indicates whether the challenge requires manual
    /// transcription of a CAPTCHA image.
    /// </summary>
    public bool IsImageChallenge =>
        PendingEdit.Challenge.Type == "image" &&
        !string.IsNullOrWhiteSpace(
            PendingEdit.Challenge.Id) &&
        !string.IsNullOrWhiteSpace(
            PendingEdit.Challenge.GetParameter("url"));

    /// <summary>
    /// Indicates whether the challenge requires
    /// a manually entered answer.
    /// </summary>
    public bool IsManualAnswerChallenge =>
        IsQuestionChallenge || IsImageChallenge;

    /// <summary>
    /// Indicates that the current challenge cannot be presented
    /// using the available verification interfaces.
    /// </summary>
    public bool IsUnsupportedChallenge =>
        !IsManualAnswerChallenge &&
        !IsBrowserChallenge;

    /// <summary>
    /// Loads the image associated with the current CAPTCHA challenge.
    /// </summary>
    public async Task LoadChallengeImageAsync(
        CancellationToken cancellationToken = default)
    {
        if (IsImageLoading)
        {
            return;
        }

        Bitmap? previousImage = ChallengeImage;

        ChallengeImage = null;

        previousImage?.Dispose();

        if (!IsImageChallenge)
        {
            return;
        }

        CaptchaPendingEdit pendingEdit = PendingEdit;

        IsImageLoading = true;

        StatusMessage = "Loading CAPTCHA image...";

        try
        {
            byte[] imageBytes =
                await _workspace.GetCaptchaImageAsync(
                    pendingEdit,
                    cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if (!ReferenceEquals(PendingEdit, pendingEdit) ||
                !ReferenceEquals(
                    _workspace.PendingCaptchaEdit,
                    pendingEdit))
            {
                return;
            }

            ChallengeImage = _imageDecoder.Decode(imageBytes);

            StatusMessage = "Enter the characters shown in the image.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "CAPTCHA image loading cancelled.";
        }
        catch (Exception)
        {
            StatusMessage =
                "Unable to load the CAPTCHA image.";
        }
        finally
        {
            IsImageLoading = false;
        }
    }

    private bool CanSubmit()
    {
        return !IsSubmitting &&
               !IsImageLoading &&
               IsManualAnswerChallenge &&
               (!IsImageChallenge || ChallengeImage is not null) &&
               !string.IsNullOrWhiteSpace(Answer);
    }

    /// <summary>
    /// Releases the currently displayed CAPTCHA image.
    /// </summary>
    public void ReleaseChallengeImage()
    {
        Bitmap? image = ChallengeImage;

        ChallengeImage = null;

        image?.Dispose();
    }

    /// <summary>
    /// Submits the human-provided answer with the
    /// original pending article edit.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync(
        CancellationToken cancellationToken)
    {
        CaptchaResponse response = new(
            PendingEdit.Challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = PendingEdit.Challenge.Id,
                ["captchaword"] = Answer
            });

        await SubmitResponseAsync(
            response,
            cancellationToken);
    }

    private async Task SubmitResponseAsync(
    CaptchaResponse response,
    CancellationToken cancellationToken)
    {
        IsSubmitting = true;
        StatusMessage = "Submitting verification...";

        try
        {
            CaptchaRetryResult result =
                await _workspace.RetryCaptchaAsync(
                    response,
                    cancellationToken);

            Answer = string.Empty;

            switch (result.Status)
            {
                case CaptchaRetryStatus.Saved:
                    StatusMessage =
                        "Verification successful. Edit saved.";

                    CloseRequested?.Invoke(true);
                    break;

                case CaptchaRetryStatus.VerificationRequired:
                    if (_workspace.PendingCaptchaEdit
                        is CaptchaPendingEdit replacement)
                    {
                        ReleaseChallengeImage();

                        PendingEdit = replacement;

                        StatusMessage =
                            "Verification was rejected. " +
                            "Please complete the new challenge.";

                        if (IsImageChallenge)
                        {
                            await LoadChallengeImageAsync(
                                cancellationToken);
                        }
                    }
                    else
                    {
                        StatusMessage =
                            _workspace.ProcessingStatusMessage;
                    }
                    break;

                case CaptchaRetryStatus.InvalidContext:
                    StatusMessage =
                        "The original editing context has changed. " +
                        "This edit cannot be safely retried.";
                    break;

                case CaptchaRetryStatus.ChallengeMismatch:
                    StatusMessage =
                        "The CAPTCHA challenge is no longer current.";
                    break;

                case CaptchaRetryStatus.NoPendingEdit:
                    StatusMessage =
                        "There is no pending edit to verify.";
                    break;

                case CaptchaRetryStatus.AlreadyInProgress:
                    StatusMessage =
                        "Verification is already in progress.";
                    break;

                case CaptchaRetryStatus.Cancelled:
                case CaptchaRetryStatus.Failed:
                    StatusMessage =
                        _workspace.ProcessingStatusMessage;
                    break;
            }
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    /// <summary>
    /// Submits verification parameters collected by a browser-based
    /// CAPTCHA provider.
    /// </summary>
    public async Task SubmitBrowserResponseAsync(
        IReadOnlyDictionary<string, string> parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        if (!IsBrowserChallenge || IsSubmitting)
        {
            return;
        }

        CaptchaResponse response = new(
            PendingEdit.Challenge,
            parameters);

        await SubmitResponseAsync(
            response,
            cancellationToken);
    }

    private bool CanCancel()
    {
        return !IsSubmitting;
    }

    /// <summary>
    /// Cancels verification and stops article processing
    /// without discarding the article text.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel()
    {
        _workspace.StopProcessingCommand.Execute(null);

        Answer = string.Empty;

        CloseRequested?.Invoke(false);
    }
}