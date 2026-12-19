using Avalonia.Controls;
using Avalonia.Threading;
using System;
using System.Threading;
using System.Threading.Tasks;
using Twain.Core.API.Authentication;
using Twain.Core.Controls;
using Twain.UI.Controls;

namespace Twain.UI.Authentication;

/// <summary>
/// Provides authentication verification codes through
/// the Avalonia user interface.
/// </summary>
public sealed class AvaloniaAuthenticationCodeProvider
    : IAuthenticationCodeProvider
{
    private readonly Func<Window?> _ownerProvider;

    /// <summary>
    /// Initializes an authentication-code provider.
    /// </summary>
    /// <param name="ownerProvider">
    /// A function that retrieves the window responsible
    /// for hosting authentication dialogs.
    /// </param>
    public AvaloniaAuthenticationCodeProvider(
        Func<Window?> ownerProvider)
    {
        ArgumentNullException.ThrowIfNull(ownerProvider);

        _ownerProvider = ownerProvider;
    }

    /// <inheritdoc />
    public async Task<string?> RequestCodeAsync(
        AuthenticationCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (Dispatcher.UIThread.CheckAccess())
        {
            return await ShowDialogAsync(
                request,
                cancellationToken);
        }

        return await Dispatcher.UIThread.InvokeAsync(
            () => ShowDialogAsync(
                request,
                cancellationToken));
    }

    /// <summary>
    /// Displays the authentication-code dialog on the UI thread.
    /// </summary>
    private async Task<string?> ShowDialogAsync(
        AuthenticationCodeRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Window? owner = _ownerProvider();

        if (owner is null)
            return null;

        InputBoxValidatingHandler? validator = null;

        if (request.ValidateCode is not null)
        {
            validator = (_, args) =>
            {
                string? validationError =
                    request.ValidateCode(args.Text);

                if (validationError is not null)
                {
                    args.Cancel = true;
                    args.Message = validationError;
                }
            };
        }

        InputBoxWindow dialog = new(
            request.Prompt,
            request.Title,
            request.DefaultResponse,
            validator);

        using CancellationTokenRegistration registration =
            cancellationToken.Register(() =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (dialog.IsVisible)
                        dialog.Close(false);
                });
            });

        cancellationToken.ThrowIfCancellationRequested();

        bool accepted =
            await dialog.ShowDialog<bool>(owner);

        cancellationToken.ThrowIfCancellationRequested();

        return accepted
            ? dialog.Text
            : null;
    }
}