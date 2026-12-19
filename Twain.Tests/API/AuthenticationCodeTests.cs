using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Authentication;

namespace Twain.Tests.API;

[TestFixture]
public sealed class AuthenticationCodeTests
{
    private const string EmailAddress = "(user@example.com)";

    private static ApiEdit CreateEditor(
        IAuthenticationCodeProvider provider)
    {
        return new ApiEdit("https://example.com/w/")
        {
            AuthenticationCodeProvider = provider
        };
    }

    private sealed class FakeAuthenticationCodeProvider
        : IAuthenticationCodeProvider
    {
        public int CallCount { get; private set; }

        public AuthenticationCodeRequest? LastRequest
        {
            get;
            private set;
        }

        public CancellationToken LastCancellationToken
        {
            get;
            private set;
        }

        public Func<
            AuthenticationCodeRequest,
            CancellationToken,
            Task<string?>>? Handler
        { get; set; }

        public Task<string?> RequestCodeAsync(
            AuthenticationCodeRequest request,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastRequest = request;
            LastCancellationToken = cancellationToken;

            return Handler is not null
                ? Handler(request, cancellationToken)
                : Task.FromResult<string?>(null);
        }
    }

    [TestCase("123456")]
    [TestCase("000000")]
    [TestCase("012345")]
    public void RequestEmailAuthenticationCode_ValidCode_ReturnsCode(
        string code)
    {
        FakeAuthenticationCodeProvider provider = new()
        {
            Handler = (_, _) => Task.FromResult<string?>(code)
        };

        ApiEdit editor = CreateEditor(provider);

        string? result =
            editor.RequestEmailAuthenticationCode(EmailAddress);

        Assert.That(result, Is.EqualTo(code));
        Assert.That(provider.CallCount, Is.EqualTo(1));
    }

    [TestCase("")]
    [TestCase("12345")]
    [TestCase("1234567")]
    [TestCase("abcdef")]
    [TestCase("123abc")]
    [TestCase("123 456")]
    [TestCase(" 123456")]
    [TestCase("123456 ")]
    public void RequestEmailAuthenticationCode_InvalidCode_ThrowsLoginException(
        string code)
    {
        FakeAuthenticationCodeProvider provider = new()
        {
            Handler = (_, _) => Task.FromResult<string?>(code)
        };

        ApiEdit editor = CreateEditor(provider);

        Assert.Throws<LoginException>(() =>
            editor.RequestEmailAuthenticationCode(EmailAddress));

        Assert.That(provider.CallCount, Is.EqualTo(1));
    }

    [Test]
    public void RequestEmailAuthenticationCode_UserCancels_ReturnsNull()
    {
        FakeAuthenticationCodeProvider provider = new();

        ApiEdit editor = CreateEditor(provider);

        string? result =
            editor.RequestEmailAuthenticationCode(EmailAddress);

        Assert.That(result, Is.Null);
        Assert.That(provider.CallCount, Is.EqualTo(1));
    }

    [Test]
    public void RequestEmailAuthenticationCode_ProvidesRequestMetadata()
    {
        FakeAuthenticationCodeProvider provider = new();

        ApiEdit editor = CreateEditor(provider);

        editor.RequestEmailAuthenticationCode(EmailAddress);

        AuthenticationCodeRequest? request =
            provider.LastRequest;

        Assert.That(request, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                request!.Prompt,
                Is.EqualTo(
                    $"Enter the code sent to your email {EmailAddress}."));

            Assert.That(
                request.Title,
                Is.EqualTo("Enter One-Time-Code"));

            Assert.That(
                request.DefaultResponse,
                Is.Empty);

            Assert.That(
                request.ValidateCode,
                Is.Not.Null);
        });
    }

    [Test]
    public void RequestEmailAuthenticationCode_ProvidesWorkingValidator()
    {
        FakeAuthenticationCodeProvider provider = new();

        ApiEdit editor = CreateEditor(provider);

        editor.RequestEmailAuthenticationCode(EmailAddress);

        var validator = provider.LastRequest!.ValidateCode!;

        Assert.Multiple(() =>
        {
            Assert.That(validator("123456"), Is.Null);
            Assert.That(validator("012345"), Is.Null);

            Assert.That(
                validator("12345"),
                Is.EqualTo("Code must be six digits"));

            Assert.That(
                validator("abcdef"),
                Is.EqualTo("Code must be six digits"));

            Assert.That(
                validator(string.Empty),
                Is.EqualTo("Code must be six digits"));
        });
    }

    [Test]
    public void RequestEmailAuthenticationCode_AlreadyCancelled_DoesNotInvokeProvider()
    {
        FakeAuthenticationCodeProvider provider = new();

        ApiEdit editor = CreateEditor(provider);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        using (editor.BeginCancellationScope(cancellation.Token))
        {
            Assert.Catch<OperationCanceledException>(() =>
                editor.RequestEmailAuthenticationCode(EmailAddress));
        }

        Assert.That(provider.CallCount, Is.Zero);
    }

    [Test]
    public void RequestEmailAuthenticationCode_ForwardsCancellationToken()
    {
        FakeAuthenticationCodeProvider provider = new();

        ApiEdit editor = CreateEditor(provider);

        using CancellationTokenSource cancellation = new();

        using (editor.BeginCancellationScope(cancellation.Token))
        {
            editor.RequestEmailAuthenticationCode(EmailAddress);
        }

        Assert.That(
            provider.LastCancellationToken,
            Is.EqualTo(cancellation.Token));
    }

    [Test]
    public void RequestEmailAuthenticationCode_CancelledDuringRequest_Throws()
    {
        using CancellationTokenSource cancellation = new();

        FakeAuthenticationCodeProvider provider = new()
        {
            Handler = (_, _) =>
            {
                cancellation.Cancel();

                return Task.FromResult<string?>("123456");
            }
        };

        ApiEdit editor = CreateEditor(provider);

        using (editor.BeginCancellationScope(cancellation.Token))
        {
            Assert.Catch<OperationCanceledException>(() =>
                editor.RequestEmailAuthenticationCode(EmailAddress));
        }

        Assert.That(provider.CallCount, Is.EqualTo(1));
    }

    [Test]
    public void RequestEmailAuthenticationCode_ProviderFails_PropagatesException()
    {
        FakeAuthenticationCodeProvider provider = new()
        {
            Handler = (_, _) =>
                Task.FromException<string?>(
                    new InvalidOperationException("Provider failed"))
        };

        ApiEdit editor = CreateEditor(provider);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            editor.RequestEmailAuthenticationCode(EmailAddress));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Provider failed"));
    }

    [Test]
    public void RequestEmailAuthenticationCode_WithoutProvider_ThrowsLoginException()
    {
        ApiEdit editor = new("https://example.com/w/");

        Assert.Throws<LoginException>(() =>
            editor.RequestEmailAuthenticationCode(EmailAddress));
    }
}