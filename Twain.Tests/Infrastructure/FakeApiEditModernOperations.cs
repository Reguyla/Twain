using Twain.Core.API;
using Twain.Core.API.Capabilities;
using Twain.Core.API.Captcha;

namespace Twain.Tests.Infrastructure;

/// <summary>
/// Minimal fake adapter for no-network AsyncApiEditModern tests.
///
/// Individual tests configure only the operation they need. All other
/// operations throw so a test fails clearly if it calls something
/// unexpected.
/// </summary>
internal sealed class FakeApiEditModernOperations
    : IAsyncApiEditModernOperations
{
    public string PreviewResult { get; set; }

    // Allows an individual test to make Preview(...) throw a controlled
    // exception using the same ApiEdit instance passed into the operation.
    public Func<ApiEdit, Exception> PreviewExceptionFactory { get; set; }

    // When set, Preview(...) throws this exception instead of returning a result.
    public Exception PreviewException { get; set; }

    // When true, Preview(...) pauses until the test releases it.
    public bool BlockPreview { get; set; }

    // The fake sets this signal after Preview(...) begins executing.
    public ManualResetEventSlim PreviewStarted
    {
        get { return PreviewStartedSignal; }
    }

    // When true, Preview(...) checks the supplied cancellation token
    // before returning and throws if cancellation has been requested.
    public bool ThrowWhenCancellationRequested { get; set; }

    // The test sets this signal to allow the blocked preview to finish.
    public ManualResetEventSlim AllowPreviewToComplete
    {
        get { return AllowPreviewToCompleteSignal; }
    }

    private readonly ManualResetEventSlim PreviewStartedSignal =
        new ManualResetEventSlim(false);

    public int RetryCaptchaSaveCallCount { get; private set; }

    public ApiEdit? RetryCaptchaSaveEditor { get; private set; }

    public CaptchaPendingEdit? RetryCaptchaSavePendingEdit
    {
        get;
        private set;
    }

    public CaptchaResponse? RetryCaptchaSaveResponse
    {
        get;
        private set;
    }

    public ApiCapabilitiesSnapshot? RetryCaptchaSaveCapabilities
    {
        get;
        private set;
    }

    public CancellationToken RetryCaptchaSaveCancellationToken
    {
        get;
        private set;
    }

    public Func<ApiEdit, Exception>? RetryCaptchaSaveExceptionFactory
    {
        get;
        set;
    }

    public SaveInfo? RetryCaptchaSaveResult { get; set; }

    private readonly ManualResetEventSlim AllowPreviewToCompleteSignal =
        new ManualResetEventSlim(false);

    public int PreviewCallCount { get; private set; }

    public ApiEdit PreviewEditor { get; private set; }

    public string PreviewTitle { get; private set; }

    public string PreviewText { get; private set; }

    // Stored now so the next test can verify that AsyncApiEditModern passes
    // its operation token through the adapter boundary.
    public CancellationToken PreviewCancellationToken { get; private set; }

    /// <summary>
    /// Optional factory for controlled save exceptions.
    /// </summary>
    public Func<ApiEdit, Exception> SaveExceptionFactory { get; set; }

    public int SaveCallCount { get; private set; }

    public ApiEdit SaveEditor { get; private set; }

    public string SavePageText { get; private set; }

    public string SaveSummary { get; private set; }

    public bool SaveMinor { get; private set; }

    public WatchOptions SaveWatch { get; private set; }

    public string SaveContentModel { get; private set; }

    /// <summary>
    /// Gets the CAPTCHA verification response supplied to the save operation.
    /// </summary>
    public CaptchaResponse SaveCaptchaResponse { get; private set; }

    public CancellationToken SaveCancellationToken { get; private set; }

    public int LoginCallCount { get; private set; }

    public ApiEdit LoginEditor { get; private set; }

    public string LoginUsername { get; private set; }

    public string LoginPassword { get; private set; }

    public string LoginDomain { get; private set; }

    public CancellationToken LoginCancellationToken { get; private set; }

    /// <summary>
    /// Optional controlled implementation of a login operation.
    /// </summary>
    public Action<ApiEdit, string, string, string, CancellationToken>?
        LoginHandler
    { get; set; }

    /// <summary>
    /// Gets the number of times logout was invoked.
    /// </summary>
    public int LogoutCallCount { get; private set; }

    /// <summary>
    /// Gets the API editor supplied to the logout operation.
    /// </summary>
    public ApiEdit? LogoutEditor { get; private set; }

    /// <summary>
    /// Gets the cancellation token supplied to logout.
    /// </summary>
    public CancellationToken LogoutCancellationToken
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets or sets the controlled implementation of a
    /// logout operation.
    /// </summary>
    public Action<ApiEdit, CancellationToken>? LogoutHandler
    {
        get;
        set;
    }
    public int WatchCallCount { get; private set; }

    public ApiEdit WatchEditor { get; private set; }

    public string WatchTitle { get; private set; }

    public CancellationToken WatchCancellationToken { get; private set; }

    public int UnwatchCallCount { get; private set; }

    public ApiEdit UnwatchEditor { get; private set; }

    public string UnwatchTitle { get; private set; }

    public CancellationToken UnwatchCancellationToken { get; private set; }

    /// <summary>
    /// Optional controlled implementation of a watch operation.
    /// </summary>
    public Action<ApiEdit, string, CancellationToken>
        WatchHandler
    { get; set; }

    /// <summary>
    /// Optional controlled implementation of an unwatch operation.
    /// </summary>
    public Action<ApiEdit, string, CancellationToken>
        UnwatchHandler
    { get; set; }

    public string HttpGetResult { get; set; }

    /// <summary>
    /// Optional controlled implementation of an HTTP GET request.
    /// </summary>
    public Func<ApiEdit, string, CancellationToken, string>?
        HttpGetHandler
    { get; set; }

    public int HttpGetCallCount { get; private set; }

    public ApiEdit HttpGetEditor { get; private set; }

    public string HttpGetUrl { get; private set; }

    public CancellationToken HttpGetCancellationToken { get; private set; }

    public string QueryApiResult { get; set; }

    public int QueryApiCallCount { get; private set; }

    public ApiEdit QueryApiEditor { get; private set; }

    public string QueryApiParameters { get; private set; }

    public CancellationToken QueryApiCancellationToken { get; private set; }

    public string QueryApiJsonResult { get; set; }

    public int QueryApiJsonCallCount { get; private set; }

    public ApiEdit QueryApiJsonEditor { get; private set; }

    public string QueryApiJsonParameters { get; private set; }

    public CancellationToken QueryApiJsonCancellationToken { get; private set; }

    /// <summary>
    /// Optional controlled implementation of an XML API query.
    /// </summary>
    public Func<ApiEdit, string, CancellationToken, string>
        QueryApiHandler
    { get; set; }

    /// <summary>
    /// Optional controlled implementation of a JSON API query.
    /// </summary>
    public Func<ApiEdit, string, CancellationToken, string>
        QueryApiJsonHandler
    { get; set; }

    public string ExpandTemplatesResult { get; set; }

    public int ExpandTemplatesCallCount { get; private set; }

    public ApiEdit ExpandTemplatesEditor { get; private set; }

    public string ExpandTemplatesTitle { get; private set; }

    public string ExpandTemplatesText { get; private set; }

    public CancellationToken ExpandTemplatesCancellationToken { get; private set; }

    public int RollbackCallCount { get; private set; }

    public ApiEdit RollbackEditor { get; private set; }

    public string RollbackTitle { get; private set; }

    public string RollbackUser { get; private set; }

    public CancellationToken RollbackCancellationToken { get; private set; }

    public int MoveCallCount { get; private set; }

    public ApiEdit MoveEditor { get; private set; }

    public string MoveTitle { get; private set; }

    public string MoveNewTitle { get; private set; }

    public string MoveReason { get; private set; }

    public bool MoveTalk { get; private set; }

    public bool MoveNoRedirect { get; private set; }

    public bool MoveWatch { get; private set; }

    public CancellationToken MoveCancellationToken { get; private set; }

    public int DeleteCallCount { get; private set; }

    public ApiEdit DeleteEditor { get; private set; }

    public string DeleteTitle { get; private set; }

    public string DeleteReason { get; private set; }

    public bool DeleteWatch { get; private set; }

    public CancellationToken DeleteCancellationToken { get; private set; }

    public int ProtectCallCount { get; private set; }

    public ApiEdit ProtectEditor { get; private set; }

    public string ProtectTitle { get; private set; }

    public string ProtectReason { get; private set; }

    public string ProtectExpiry { get; private set; }

    public string ProtectEdit { get; private set; }

    public string ProtectMove { get; private set; }

    public bool ProtectCascade { get; private set; }

    public bool ProtectWatch { get; private set; }

    public CancellationToken ProtectCancellationToken { get; private set; }

    public PageInfo Open(
        ApiEdit editor,
        string title,
        bool resolveRedirects,
        CancellationToken cancellationToken)
    {
        throw new NotSupportedException(
            "Open was not configured for this test.");
    }

    public string Preview(
        ApiEdit editor,
        string title,
        string text,
        CancellationToken cancellationToken)
    {
        PreviewCallCount++;
        PreviewEditor = editor;
        PreviewTitle = title;
        PreviewText = text;
        PreviewCancellationToken = cancellationToken;

        if (PreviewExceptionFactory != null)
        {
            Exception exception = PreviewExceptionFactory(editor);

            if (exception != null)
                throw exception;
        }

        if (BlockPreview)
        {
            // Tell the test the asynchronous worker reached the fake
            // Preview operation and is now holding the operation gate.
            PreviewStartedSignal.Set();

            // Hold the fake operation open until the test performs its
            // concurrent-operation, Reset, and Clone checks.
            if (!AllowPreviewToCompleteSignal.Wait(
                TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The test did not release the blocked preview operation.");
            }
        }

        if (PreviewException != null)
            throw PreviewException;

        if (ThrowWhenCancellationRequested)
            cancellationToken.ThrowIfCancellationRequested();

        return PreviewResult;
    }

    /// <summary>
    /// Records an authentication request and invokes the
    /// configured login behavior.
    /// </summary>
    public void Login(
        ApiEdit editor,
        string username,
        string password,
        string loginDomain,
        CancellationToken cancellationToken)
    {
        LoginCallCount++;
        LoginEditor = editor;
        LoginUsername = username;
        LoginPassword = password;
        LoginDomain = loginDomain;
        LoginCancellationToken = cancellationToken;

        if (LoginHandler is null)
        {
            throw new NotSupportedException(
                "Login was not configured for this test.");
        }

        LoginHandler(
            editor,
            username,
            password,
            loginDomain,
            cancellationToken);
    }

    public SaveInfo Save(
        ApiEdit editor,
        string pageText,
        string summary,
        bool minor,
        WatchOptions watch,
        string contentModel,
        CaptchaResponse captchaResponse,
        CancellationToken cancellationToken)
    {
        SaveCallCount++;
        SaveEditor = editor;
        SavePageText = pageText;
        SaveSummary = summary;
        SaveMinor = minor;
        SaveWatch = watch;
        SaveContentModel = contentModel;
        SaveCaptchaResponse = captchaResponse;
        SaveCancellationToken = cancellationToken;

        if (SaveExceptionFactory != null)
        {
            Exception exception = SaveExceptionFactory(editor);

            if (exception != null)
                throw exception;
        }

        throw new NotSupportedException(
            "Save was not configured for this test.");
    }

    public SaveInfo RetryCaptchaSave(
        ApiEdit editor,
        CaptchaPendingEdit pendingEdit,
        CaptchaResponse captchaResponse,
        ApiCapabilitiesSnapshot capabilities,
        CancellationToken cancellationToken)
    {
        RetryCaptchaSaveCallCount++;

        RetryCaptchaSaveEditor = editor;

        RetryCaptchaSavePendingEdit = pendingEdit;

        RetryCaptchaSaveResponse = captchaResponse;

        RetryCaptchaSaveCapabilities = capabilities;

        RetryCaptchaSaveCancellationToken =
            cancellationToken;

        if (RetryCaptchaSaveExceptionFactory is not null)
        {
            throw RetryCaptchaSaveExceptionFactory(editor);
        }

        if (RetryCaptchaSaveResult is not null)
        {
            return RetryCaptchaSaveResult;
        }

        throw new NotSupportedException(
            "No CAPTCHA retry result has been configured.");
    }

    public int GetCaptchaImageCallCount { get; private set; }

    public ApiEdit GetCaptchaImageEditor { get; private set; }

    public CaptchaPendingEdit GetCaptchaImagePendingEdit
    {
        get;
        private set;
    }

    public CancellationToken GetCaptchaImageCancellationToken
    {
        get;
        private set;
    }

    public byte[]? GetCaptchaImageResult { get; set; }

    public Func<ApiEdit, Exception>? GetCaptchaImageExceptionFactory
    {
        get;
        set;
    }

    public Func<
        ApiEdit,
        CaptchaPendingEdit,
        CancellationToken,
        byte[]>? GetCaptchaImageHandler
    {
        get;
        set;
    }

    public byte[] GetCaptchaImage(
        ApiEdit editor,
        CaptchaPendingEdit pendingEdit,
        CancellationToken cancellationToken)
    {
        GetCaptchaImageCallCount++;

        GetCaptchaImageEditor = editor;
        GetCaptchaImagePendingEdit = pendingEdit;
        GetCaptchaImageCancellationToken = cancellationToken;

        if (GetCaptchaImageExceptionFactory is not null)
        {
            throw GetCaptchaImageExceptionFactory(editor);
        }

        if (GetCaptchaImageHandler is not null)
        {
            return GetCaptchaImageHandler(
                editor,
                pendingEdit,
                cancellationToken);
        }

        return GetCaptchaImageResult ??
            throw new NotSupportedException(
                "GetCaptchaImage was not configured for this test.");
    }

    /// <summary>
    /// Records a logout request and invokes the configured
    /// logout behavior.
    /// </summary>
    /// <param name="editor">
    /// The API editor used for the request.
    /// </param>
    /// <param name="cancellationToken">
    /// The token used to cancel the operation.
    /// </param>
    /// <exception cref="NotSupportedException">
    /// Logout behavior has not been configured for this test.
    /// </exception>
    public void Logout(
        ApiEdit editor,
        CancellationToken cancellationToken)
    {
        LogoutCallCount++;
        LogoutEditor = editor;
        LogoutCancellationToken = cancellationToken;

        if (LogoutHandler is null)
        {
            throw new NotSupportedException(
                "Logout was not configured for this test.");
        }

        LogoutHandler(
            editor,
            cancellationToken);
    }

    /// <summary>
    /// Records a request to watch the specified page.
    /// </summary>
    /// <param name="editor">The API editor used for the request.</param>
    /// <param name="title">The title of the page to watch.</param>
    /// <param name="cancellationToken">
    /// The token used to cancel the operation.
    /// </param>
    public void Watch(
        ApiEdit editor,
        string title,
        CancellationToken cancellationToken)
    {
        WatchCallCount++;
        WatchEditor = editor;
        WatchTitle = title;
        WatchCancellationToken = cancellationToken;

        WatchHandler?.Invoke(
            editor,
            title,
            cancellationToken);
    }

    /// <summary>
    /// Records a request to stop watching the specified page.
    /// </summary>
    /// <param name="editor">The API editor used for the request.</param>
    /// <param name="title">The title of the page to stop watching.</param>
    /// <param name="cancellationToken">
    /// The token used to cancel the operation.
    /// </param>
    public void Unwatch(
        ApiEdit editor,
        string title,
        CancellationToken cancellationToken)
    {
        UnwatchCallCount++;
        UnwatchEditor = editor;
        UnwatchTitle = title;
        UnwatchCancellationToken = cancellationToken;

        UnwatchHandler?.Invoke(
            editor,
            title,
            cancellationToken);
    }

    /// <summary>
    /// Records an HTTP GET request and returns the configured result.
    /// </summary>
    /// <param name="editor">The API editor used for the request.</param>
    /// <param name="url">The URL to request.</param>
    /// <param name="cancellationToken">
    /// The token used to cancel the operation.
    /// </param>
    /// <returns>
    /// The value configured in <see cref="HttpGetResult"/>.
    /// </returns>
    public string HttpGet(
        ApiEdit editor,
        string url,
        CancellationToken cancellationToken)
    {
        HttpGetCallCount++;
        HttpGetEditor = editor;
        HttpGetUrl = url;
        HttpGetCancellationToken = cancellationToken;

        if (HttpGetHandler is not null)
        {
            return HttpGetHandler(
                editor,
                url,
                cancellationToken);
        }

        return HttpGetResult;
    }

    /// <summary>
    /// Records a rollback request for the specified page and user.
    /// </summary>
    /// <param name="editor">The API editor used for the request.</param>
    /// <param name="title">The title of the page to roll back.</param>
    /// <param name="user">The user whose edits should be rolled back.</param>
    /// <param name="cancellationToken">
    /// The token used to cancel the operation.
    /// </param>
    public void Rollback(
        ApiEdit editor,
        string title,
        string user,
        CancellationToken cancellationToken)
    {
        RollbackCallCount++;
        RollbackEditor = editor;
        RollbackTitle = title;
        RollbackUser = user;
        RollbackCancellationToken = cancellationToken;
    }

    public void Move(
        ApiEdit editor,
        string title,
        string newTitle,
        string reason,
        bool moveTalk,
        bool noRedirect,
        bool watch,
        CancellationToken cancellationToken)
    {
        MoveCallCount++;
        MoveEditor = editor;
        MoveTitle = title;
        MoveNewTitle = newTitle;
        MoveReason = reason;
        MoveTalk = moveTalk;
        MoveNoRedirect = noRedirect;
        MoveWatch = watch;
        MoveCancellationToken = cancellationToken;
    }

    public void Delete(
        ApiEdit editor,
        string title,
        string reason,
        bool watch,
        CancellationToken cancellationToken)
    {
        DeleteCallCount++;
        DeleteEditor = editor;
        DeleteTitle = title;
        DeleteReason = reason;
        DeleteWatch = watch;
        DeleteCancellationToken = cancellationToken;
    }

    public void Protect(
        ApiEdit editor,
        string title,
        string reason,
        string expiry,
        string edit,
        string move,
        bool cascade,
        bool watch,
        CancellationToken cancellationToken)
    {
        ProtectCallCount++;
        ProtectEditor = editor;
        ProtectTitle = title;
        ProtectReason = reason;
        ProtectExpiry = expiry;
        ProtectEdit = edit;
        ProtectMove = move;
        ProtectCascade = cascade;
        ProtectWatch = watch;
        ProtectCancellationToken = cancellationToken;
    }

    /// <summary>
    /// Records an XML API query and returns the configured result.
    /// </summary>
    public string QueryApi(
        ApiEdit editor,
        string queryParameters,
        CancellationToken cancellationToken)
    {
        QueryApiCallCount++;
        QueryApiEditor = editor;
        QueryApiParameters = queryParameters;
        QueryApiCancellationToken = cancellationToken;

        if (QueryApiHandler != null)
        {
            return QueryApiHandler(
                editor,
                queryParameters,
                cancellationToken);
        }

        return QueryApiResult ??
            throw new NotSupportedException(
                "QueryApi was not configured for this test.");
    }

    /// <summary>
    /// Records a JSON API query and returns the configured result.
    /// </summary>
    public string QueryApiJson(
        ApiEdit editor,
        string queryParameters,
        CancellationToken cancellationToken)
    {
        QueryApiJsonCallCount++;
        QueryApiJsonEditor = editor;
        QueryApiJsonParameters = queryParameters;
        QueryApiJsonCancellationToken = cancellationToken;

        if (QueryApiJsonHandler != null)
        {
            return QueryApiJsonHandler(
                editor,
                queryParameters,
                cancellationToken);
        }

        return QueryApiJsonResult ??
            throw new NotSupportedException(
                "QueryApiJson was not configured for this test.");
    }

    /// <summary>
    /// Executes a parse API request using a query string.
    /// </summary>
    /// <param name="editor">The API editor used for the request.</param>
    /// <param name="queryParameters">The query parameters to submit.</param>
    /// <param name="cancellationToken">
    /// The token used to cancel the operation.
    /// </param>
    /// <returns>
    /// The configured parse result.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// Always thrown because this test implementation has not been configured
    /// to handle string-based parse API requests.
    /// </exception>
    public string ParseApi(
        ApiEdit editor,
        string queryParameters,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException(
            "String-based ParseApi was not configured for this test.");

    /// <summary>
    /// Executes a parse API request using a parameter dictionary.
    /// </summary>
    /// <param name="editor">The API editor used for the request.</param>
    /// <param name="queryParameters">The query parameters to submit.</param>
    /// <param name="cancellationToken">
    /// The token used to cancel the operation.
    /// </param>
    /// <returns>
    /// The configured parse result.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// Always thrown because this test implementation has not been configured
    /// to handle dictionary-based parse API requests.
    /// </exception>
    public string ParseApi(
        ApiEdit editor,
        Dictionary<string, string> queryParameters,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException(
            "Dictionary-based ParseApi was not configured for this test.");

    /// <summary>
    /// Records an expand-templates request and returns the configured result.
    /// </summary>
    /// <param name="editor">The API editor used for the request.</param>
    /// <param name="title">The title associated with the text being expanded.</param>
    /// <param name="text">The text containing templates to expand.</param>
    /// <param name="cancellationToken">
    /// The token used to cancel the operation.
    /// </param>
    /// <returns>
    /// The value configured in <see cref="ExpandTemplatesResult"/>.
    /// </returns>
    public string ExpandTemplates(
        ApiEdit editor,
        string title,
        string text,
        CancellationToken cancellationToken)
    {
        ExpandTemplatesCallCount++;
        ExpandTemplatesEditor = editor;
        ExpandTemplatesTitle = title;
        ExpandTemplatesText = text;
        ExpandTemplatesCancellationToken = cancellationToken;

        return ExpandTemplatesResult;
    }

    public void RefreshUserInfo(
        ApiEdit editor,
        CancellationToken cancellationToken)
    {
        throw new NotSupportedException(
            "RefreshUserInfo was not configured for this test.");
    }

    /// <summary>
    /// Gets the number of times the reset operation was invoked.
    /// </summary>
    public int ResetCallCount { get; private set; }

    /// <summary>
    /// Gets the underlying editor supplied to the reset operation.
    /// </summary>
    public ApiEdit ResetEditor { get; private set; }

    /// <summary>
    /// Gets or sets optional behavior for the reset operation.
    /// </summary>
    /// <remarks>
    /// Allows tests to simulate reset failures and control
    /// reset completion during concurrency testing.
    /// </remarks>
    public Action<ApiEdit> ResetHandler { get; set; }

    /// <summary>
    /// Records a reset operation and invokes any configured
    /// reset behavior.
    /// </summary>
    /// <param name="editor">
    /// The underlying API editor being reset.
    /// </param>
    public void Reset(ApiEdit editor)
    {
        ResetCallCount++;
        ResetEditor = editor;

        ResetHandler?.Invoke(editor);
    }

    public ApiEdit Clone(ApiEdit editor)
    {
        throw new NotSupportedException(
            "Clone was not configured for this test.");
    }
}
