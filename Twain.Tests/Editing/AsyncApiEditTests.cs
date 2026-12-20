
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Captcha;
using Twain.Tests.Infrastructure;

namespace Twain.Tests.Editing;

/// <summary>
/// Tests the compatibility wrapper around AsyncApiEditModern
/// without contacting a live MediaWiki installation.
/// </summary>
/// <remarks>
/// These tests verify that task-based API operations reuse
/// the existing synchronous editor and modern operations
/// infrastructure without invoking legacy failure handling.
/// </remarks>
[TestFixture]
[Category("AsyncApiEdit")]
public sealed class AsyncApiEditTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    private const string QueryParameters =
        "titles=Sandbox";

    private static readonly TimeSpan TestTimeout =
        TimeSpan.FromSeconds(5);

    #region Constructor

    [Test]
    public void Constructor_PreservesSynchronousEditor()
    {
        ApiEdit synchronousEditor = new(WikiUrl);
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = new(
            synchronousEditor,
            operations);

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(synchronousEditor));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    [Test]
    public void Constructor_WhenEditorIsNull_Throws()
    {
        FakeApiEditModernOperations operations = new();

        Assert.That(
            () => new AsyncApiEdit(null, operations),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void Constructor_WhenOperationsAreNull_Throws()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        Assert.That(
            () => new AsyncApiEdit(
                synchronousEditor,
                null),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Authentication reset

    /// <summary>
    /// Verifies that authentication reset through the
    /// compatibility wrapper clears local authentication state
    /// without replacing the underlying editor.
    /// </summary>
    [Test]
    public void ResetAuthenticationState_ClearsUnderlyingAuthentication()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        Guid originalSessionId =
            originalEditor.AuthenticationSessionId;

        var originalUser = editor.User;
        var originalCookies = originalEditor.Cookies;

        editor.ResetAuthenticationState();

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            originalEditor.AuthenticationSessionId,
            Is.Not.EqualTo(originalSessionId));

        Assert.That(
            editor.User,
            Is.Not.SameAs(originalUser));

        Assert.That(
            originalEditor.Cookies,
            Is.Not.SameAs(originalCookies));

        Assert.That(editor.User.IsLoggedIn, Is.False);
        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that authentication reset does not prevent
    /// subsequent task-based API operations.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ResetAuthenticationState_AllowsSubsequentQuery(
        bool useJson)
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiResult = "<api><query /></api>",
            QueryApiJsonResult = "{\"query\":{}}"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        await ExecuteQueryAsync(editor, useJson);

        editor.ResetAuthenticationState();

        string result = await ExecuteQueryAsync(
            editor,
            useJson);

        Assert.That(
            result,
            Is.EqualTo(useJson
                ? operations.QueryApiJsonResult
                : operations.QueryApiResult));

        Assert.That(
            operations.QueryApiCallCount,
            Is.EqualTo(useJson ? 0 : 2));

        Assert.That(
            operations.QueryApiJsonCallCount,
            Is.EqualTo(useJson ? 2 : 0));

        Assert.That(editor.IsActive, Is.False);
    }

    #endregion

    #region Query execution

    [TestCase(false)]
    [TestCase(true)]
    public async Task QueryAsync_ReturnsConfiguredResponse(
        bool useJson)
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiResult = "<api><query /></api>",
            QueryApiJsonResult = "{\"query\":{}}"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        string result = await ExecuteQueryAsync(
            editor,
            useJson);

        Assert.That(
            result,
            Is.EqualTo(useJson
                ? operations.QueryApiJsonResult
                : operations.QueryApiResult));

        Assert.That(
            operations.QueryApiCallCount,
            Is.EqualTo(useJson ? 0 : 1));

        Assert.That(
            operations.QueryApiJsonCallCount,
            Is.EqualTo(useJson ? 1 : 0));

        Assert.That(
            useJson
                ? operations.QueryApiJsonEditor
                : operations.QueryApiEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            useJson
                ? operations.QueryApiJsonParameters
                : operations.QueryApiParameters,
            Is.EqualTo(QueryParameters));

        Assert.That(
            useJson
                ? operations.QueryApiJsonCancellationToken
                    .CanBeCanceled
                : operations.QueryApiCancellationToken
                    .CanBeCanceled,
            Is.True);

        Assert.That(editor.IsActive, Is.False);
    }

    #endregion

    #region Parameter validation

    [TestCase(false, null)]
    [TestCase(false, "")]
    [TestCase(false, "   ")]
    [TestCase(true, null)]
    [TestCase(true, "")]
    [TestCase(true, "   ")]
    public void QueryAsync_WhenParametersAreInvalid_Throws(
        bool useJson,
        string? parameters)
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        Action startQuery = () =>
        {
            if (useJson)
                editor.QueryApiJsonAsync(parameters);
            else
                editor.QueryApiAsync(parameters);
        };

        Assert.That(
            startQuery,
            Throws.InstanceOf<ArgumentException>());

        Assert.That(
            operations.QueryApiCallCount,
            Is.Zero);

        Assert.That(
            operations.QueryApiJsonCallCount,
            Is.Zero);

        Assert.That(editor.IsActive, Is.False);
    }

    #endregion

    #region Cancellation

    [TestCase(false)]
    [TestCase(true)]
    public async Task QueryAsync_WhenAlreadyCanceled_DoesNotExecute(
        bool useJson)
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Task<string> queryTask = ExecuteQueryAsync(
            editor,
            useJson,
            cancellation.Token);

        await Assert.ThatAsync(
            async () => await queryTask,
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(queryTask.IsCanceled, Is.True);

        Assert.That(
            operations.QueryApiCallCount,
            Is.Zero);

        Assert.That(
            operations.QueryApiJsonCallCount,
            Is.Zero);

        Assert.That(editor.IsActive, Is.False);
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task ActiveQuery_SupportsCancellation(
        bool useJson,
        bool cancelThroughAbort)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);
        using CancellationTokenSource cancellation = new();

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Unexpected successful response";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        Task<string> queryTask = ExecuteQueryAsync(
            editor,
            useJson,
            cancellation.Token);

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True,
                "The query did not start.");

            Assert.That(editor.IsActive, Is.True);

            if (cancelThroughAbort)
                editor.Abort();
            else
                cancellation.Cancel();

            CancellationToken operationToken = useJson
                ? operations.QueryApiJsonCancellationToken
                : operations.QueryApiCancellationToken;

            Assert.That(
                operationToken.IsCancellationRequested,
                Is.True);
        }
        finally
        {
            release.Set();
        }

        await Assert.ThatAsync(
            async () => await queryTask.WaitAsync(TestTimeout),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(queryTask.IsCanceled, Is.True);
        Assert.That(editor.IsActive, Is.False);
    }

    #endregion

    #region Concurrent operations

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task ActiveQuery_RejectsAnotherQuery(
        bool firstUsesJson,
        bool secondUsesJson)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            firstUsesJson);

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            Guid authenticationSessionId =
                editor.SynchronousEditor.AuthenticationSessionId;

            Assert.That(
                () => editor.ResetAuthenticationState(),
                Throws.TypeOf<InvocationException>());

            Assert.That(
                editor.SynchronousEditor.AuthenticationSessionId,
                Is.EqualTo(authenticationSessionId));

            Action startSecondQuery = () =>
            {
                ExecuteQueryAsync(
                    editor,
                    secondUsesJson);
            };

            Assert.That(
                startSecondQuery,
                Throws.TypeOf<InvocationException>());

            Assert.That(
                operations.QueryApiCallCount +
                operations.QueryApiJsonCallCount,
                Is.EqualTo(1));
        }
        finally
        {
            release.Set();
        }

        Assert.That(
            await runningQuery.WaitAsync(TestTimeout),
            Is.EqualTo("Completed query"));

        Assert.That(editor.IsActive, Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ActiveLegacyPreview_RejectsQuery(
    bool useJson)
    {
        FakeApiEditModernOperations operations = new()
        {
            BlockPreview = true,
            PreviewResult = "<p>Completed preview</p>"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        editor.Preview("Sandbox", "Example text");

        try
        {
            Assert.That(
                operations.PreviewStarted.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            Guid authenticationSessionId =
                editor.SynchronousEditor.AuthenticationSessionId;

            Assert.That(
                () => editor.ResetAuthenticationState(),
                Throws.TypeOf<InvocationException>());

            Assert.That(
                editor.SynchronousEditor.AuthenticationSessionId,
                Is.EqualTo(authenticationSessionId));

            Action startQuery = () =>
            {
                ExecuteQueryAsync(editor, useJson);
            };

            Assert.That(
                startQuery,
                Throws.TypeOf<InvocationException>());

            Assert.That(
                operations.QueryApiCallCount,
                Is.Zero);

            Assert.That(
                operations.QueryApiJsonCallCount,
                Is.Zero);
        }
        finally
        {
            operations.AllowPreviewToComplete.Set();

            await editor.WaitAsync().WaitAsync(TestTimeout);
        }

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ActiveQuery_RejectsLegacyPreview(
    bool useJson)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new()
        {
            PreviewResult = "<p>Unexpected preview</p>"
        };

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        int legacyFailureCount = 0;
        int legacyExceptionCount = 0;

        editor.OperationFailed +=
            (_, _, _) => legacyFailureCount++;

        editor.ExceptionCaught +=
            (_, _) => legacyExceptionCount++;

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            useJson);

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True,
                "The query did not start.");

            Assert.That(editor.IsActive, Is.True);

            var originalState = editor.State;

            Assert.That(
                () => editor.Preview(
                    "Sandbox",
                    "Example text"),
                Throws.TypeOf<InvocationException>());

            Assert.That(
                operations.PreviewCallCount,
                Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.State,
                Is.EqualTo(originalState));

            Assert.That(legacyFailureCount, Is.Zero);
            Assert.That(legacyExceptionCount, Is.Zero);

            Assert.That(editor.IsActive, Is.True);
            Assert.That(runningQuery.IsCompleted, Is.False);

            CancellationToken operationToken = useJson
                ? operations.QueryApiJsonCancellationToken
                : operations.QueryApiCancellationToken;

            Assert.That(
                operationToken.IsCancellationRequested,
                Is.False);
        }
        finally
        {
            release.Set();
        }

        Assert.That(
            await runningQuery.WaitAsync(TestTimeout),
            Is.EqualTo("Completed query"));

        Assert.That(editor.IsActive, Is.False);
        Assert.That(legacyFailureCount, Is.Zero);
        Assert.That(legacyExceptionCount, Is.Zero);
    }

    /// <summary>
    /// Verifies that direct task-based operations cannot
    /// interfere with an active XML or JSON API query.
    /// </summary>
    [TestCase(false, "Save")]
    [TestCase(false, "Watch")]
    [TestCase(false, "Unwatch")]
    [TestCase(true, "Save")]
    [TestCase(true, "Watch")]
    [TestCase(true, "Unwatch")]
    public async Task ActiveQuery_RejectsOtherDirectOperations(
        bool useJson,
        string operation)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            useJson);

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True,
                "The query did not start.");

            Assert.That(editor.IsActive, Is.True);

            var originalState = editor.State;

            Action startOperation = () =>
            {
                switch (operation)
                {
                    case "Save":
                        editor.SaveArticleAsync(
                            "Example text",
                            "Example summary",
                            false,
                            default);
                        break;

                    case "Watch":
                        editor.WatchArticleAsync("Sandbox");
                        break;

                    case "Unwatch":
                        editor.UnwatchArticleAsync("Sandbox");
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(
                            nameof(operation));
                }
            };

            Assert.That(
                startOperation,
                Throws.TypeOf<InvocationException>());

            Assert.That(
                operations.WatchCallCount,
                Is.Zero);

            Assert.That(
                operations.UnwatchCallCount,
                Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.State,
                Is.EqualTo(originalState));

            Assert.That(editor.IsActive, Is.True);

            Assert.That(runningQuery.IsCompleted, Is.False);

            CancellationToken operationToken = useJson
                ? operations.QueryApiJsonCancellationToken
                : operations.QueryApiCancellationToken;

            Assert.That(
                operationToken.IsCancellationRequested,
                Is.False);
        }
        finally
        {
            release.Set();
        }

        Assert.That(
            await runningQuery.WaitAsync(TestTimeout),
            Is.EqualTo("Completed query"));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that competing XML and JSON queries cannot
    /// both start against the same synchronous editor.
    /// </summary>
    [Test]
    public async Task SimultaneousQueries_OnlyOneOperationStarts()
    {
        using Barrier startupBarrier = new(2);
        using ManualResetEventSlim release = new(false);
        using CountdownEvent startupAttempts = new(2);

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        int acceptedCount = 0;
        int rejectedCount = 0;

        async Task AttemptQueryAsync(bool useJson)
        {
            Task<string> queryTask = null;

            try
            {
                if (!startupBarrier.SignalAndWait(TestTimeout))
                {
                    throw new TimeoutException(
                        "The competing query did not reach startup.");
                }

                queryTask = ExecuteQueryAsync(
                    editor,
                    useJson);

                Interlocked.Increment(ref acceptedCount);
            }
            catch (InvocationException)
            {
                Interlocked.Increment(ref rejectedCount);
            }
            finally
            {
                startupAttempts.Signal();
            }

            if (queryTask != null)
            {
                Assert.That(
                    await queryTask.WaitAsync(
                        TimeSpan.FromSeconds(10)),
                    Is.EqualTo("Completed query"));
            }
        }

        Task xmlAttempt = Task.Run(
            () => AttemptQueryAsync(false));

        Task jsonAttempt = Task.Run(
            () => AttemptQueryAsync(true));

        try
        {
            Assert.That(
                startupAttempts.Wait(TestTimeout),
                Is.True,
                "Both startup attempts did not finish.");

            Assert.That(
                Volatile.Read(ref acceptedCount),
                Is.EqualTo(1));

            Assert.That(
                Volatile.Read(ref rejectedCount),
                Is.EqualTo(1));

            Assert.That(editor.IsActive, Is.True);
        }
        finally
        {
            release.Set();

            await Task.WhenAll(
                xmlAttempt,
                jsonAttempt).WaitAsync(
                    TimeSpan.FromSeconds(15));
        }

        Assert.That(
            operations.QueryApiCallCount +
            operations.QueryApiJsonCallCount,
            Is.EqualTo(1));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that active watch and unwatch operations
    /// prevent competing XML and JSON API queries.
    /// </summary>
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task ActiveWatchOperation_RejectsQuery(
        bool unwatch,
        bool useJson)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        void HandleWatchOperation(
            ApiEdit apiEditor,
            string title,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked watch operation was not released.");
            }

            token.ThrowIfCancellationRequested();
        }

        operations.WatchHandler = HandleWatchOperation;
        operations.UnwatchHandler = HandleWatchOperation;

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        Task runningOperation = unwatch
            ? editor.UnwatchArticleAsync("Sandbox")
            : editor.WatchArticleAsync("Sandbox");

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True,
                "The watch operation did not start.");

            Assert.That(editor.IsActive, Is.True);

            var originalState = editor.State;

            Action startQuery = () =>
            {
                ExecuteQueryAsync(editor, useJson);
            };

            Assert.That(
                startQuery,
                Throws.TypeOf<InvocationException>());

            Assert.That(
                operations.QueryApiCallCount,
                Is.Zero);

            Assert.That(
                operations.QueryApiJsonCallCount,
                Is.Zero);

            Assert.That(
                operations.WatchCallCount,
                Is.EqualTo(unwatch ? 0 : 1));

            Assert.That(
                operations.UnwatchCallCount,
                Is.EqualTo(unwatch ? 1 : 0));

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.State,
                Is.EqualTo(originalState));

            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                runningOperation.IsCompleted,
                Is.False);

            CancellationToken operationToken = unwatch
                ? operations.UnwatchCancellationToken
                : operations.WatchCancellationToken;

            Assert.That(
                operationToken.IsCancellationRequested,
                Is.False);
        }
        finally
        {
            release.Set();

            await runningOperation.WaitAsync(TestTimeout);
        }

        Assert.That(
            runningOperation.IsCompletedSuccessfully,
            Is.True);

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that a legacy preview and a task-based API
    /// query cannot both start against the same editor.
    /// </summary>
    /// <remarks>
    /// Either operation may win the startup race. The test
    /// verifies that exactly one operation is accepted and
    /// that the rejected operation does not interfere with
    /// the accepted operation.
    /// </remarks>
    [TestCase(false)]
    [TestCase(true)]
    public async Task SimultaneousLegacyAndDirectStartup_OnlyOneStarts(
        bool useJson)
    {
        using Barrier startupBarrier = new(2);
        using ManualResetEventSlim release = new(false);
        using CountdownEvent startupAttempts = new(2);

        FakeApiEditModernOperations operations = new()
        {
            BlockPreview = true,
            PreviewResult = "<p>Completed preview</p>"
        };

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        int acceptedCount = 0;
        int rejectedCount = 0;
        int legacyFailureCount = 0;
        int legacyExceptionCount = 0;

        editor.OperationFailed +=
            (_, _, _) =>
                Interlocked.Increment(ref legacyFailureCount);

        editor.ExceptionCaught +=
            (_, _) =>
                Interlocked.Increment(ref legacyExceptionCount);

        async Task AttemptQueryAsync()
        {
            Task<string> queryTask = null;

            try
            {
                if (!startupBarrier.SignalAndWait(TestTimeout))
                {
                    throw new TimeoutException(
                        "The query did not reach startup.");
                }

                queryTask = ExecuteQueryAsync(
                    editor,
                    useJson);

                Interlocked.Increment(ref acceptedCount);
            }
            catch (InvocationException)
            {
                Interlocked.Increment(ref rejectedCount);
            }
            finally
            {
                startupAttempts.Signal();
            }

            if (queryTask != null)
            {
                Assert.That(
                    await queryTask.WaitAsync(
                        TimeSpan.FromSeconds(10)),
                    Is.EqualTo("Completed query"));
            }
        }

        async Task AttemptLegacyPreviewAsync()
        {
            bool accepted = false;

            try
            {
                if (!startupBarrier.SignalAndWait(TestTimeout))
                {
                    throw new TimeoutException(
                        "The preview did not reach startup.");
                }

                editor.Preview(
                    "Sandbox",
                    "Example text");

                accepted = true;

                Interlocked.Increment(ref acceptedCount);
            }
            catch (InvocationException)
            {
                Interlocked.Increment(ref rejectedCount);
            }
            finally
            {
                startupAttempts.Signal();
            }

            if (accepted)
            {
                await editor.WaitAsync().WaitAsync(TestTimeout);
            }
        }

        Task queryAttempt = Task.Run(AttemptQueryAsync);

        Task previewAttempt = Task.Run(AttemptLegacyPreviewAsync);

        try
        {
            Assert.That(
                startupAttempts.Wait(TestTimeout),
                Is.True,
                "Both startup attempts did not finish.");

            Assert.That(
                Volatile.Read(ref acceptedCount),
                Is.EqualTo(1));

            Assert.That(
                Volatile.Read(ref rejectedCount),
                Is.EqualTo(1));

            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                Volatile.Read(ref legacyFailureCount),
                Is.Zero);

            Assert.That(
                Volatile.Read(ref legacyExceptionCount),
                Is.Zero);
        }
        finally
        {
            release.Set();

            operations.AllowPreviewToComplete.Set();

            await Task.WhenAll(
                queryAttempt,
                previewAttempt).WaitAsync(
                    TimeSpan.FromSeconds(15));
        }

        Assert.That(
            operations.PreviewCallCount +
            operations.QueryApiCallCount +
            operations.QueryApiJsonCallCount,
            Is.EqualTo(1));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(legacyFailureCount, Is.Zero);
        Assert.That(legacyExceptionCount, Is.Zero);

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    /// <summary>
    /// Verifies that intentionally cancelling a legacy preview
    /// reports an aborted operation rather than an API failure.
    /// </summary>
    /// <remarks>
    /// The editor must remain usable after cancellation without
    /// requiring an explicit reset.
    /// </remarks>
    [Test]
    public async Task LegacyPreview_WhenCancellationRequested_AbortsAndAllowsRecovery()
    {
        FakeApiEditModernOperations operations = new()
        {
            BlockPreview = true,
            ThrowWhenCancellationRequested = true,
            PreviewResult = "<p>Recovered preview</p>"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        int abortedCount = 0;
        int failureCount = 0;
        int exceptionCount = 0;
        int completionCount = 0;

        string completedPreview = null;

        editor.Aborted += _ =>
            Interlocked.Increment(ref abortedCount);

        editor.OperationFailed += (_, _, _) =>
            Interlocked.Increment(ref failureCount);

        editor.ExceptionCaught += (_, _) =>
            Interlocked.Increment(ref exceptionCount);

        editor.PreviewComplete += (_, result) =>
        {
            completedPreview = result;

            Interlocked.Increment(ref completionCount);
        };

        editor.Preview(
            "Sandbox",
            "Text being previewed");

        Task completion = editor.WaitAsync();

        try
        {
            Assert.That(
                operations.PreviewStarted.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            editor.Abort();

            Assert.That(
                operations.PreviewCancellationToken
                    .IsCancellationRequested,
                Is.True);
        }
        finally
        {
            operations.AllowPreviewToComplete.Set();

            await completion.WaitAsync(TestTimeout);
        }

        Assert.That(
            completion.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Aborted));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(abortedCount, Is.EqualTo(1));
        Assert.That(failureCount, Is.Zero);
        Assert.That(exceptionCount, Is.Zero);
        Assert.That(completionCount, Is.Zero);

        Assert.That(
            operations.PreviewCallCount,
            Is.EqualTo(1));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        // Verify that cancellation does not affect the next
        // operation or require an explicit editor reset.
        operations.BlockPreview = false;

        editor.Preview(
            "Sandbox",
            "Text for recovery testing");

        await editor.WaitAsync().WaitAsync(TestTimeout);

        Assert.That(
            operations.PreviewCancellationToken
                .IsCancellationRequested,
            Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            operations.PreviewCallCount,
            Is.EqualTo(2));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            completedPreview,
            Is.EqualTo("<p>Recovered preview</p>"));

        Assert.That(abortedCount, Is.EqualTo(1));
        Assert.That(failureCount, Is.Zero);
        Assert.That(exceptionCount, Is.Zero);
        Assert.That(completionCount, Is.EqualTo(1));
    }
    #endregion

    #region Failure handling

    /// <summary>
    /// Verifies that unexpected cancellation exceptions are
    /// reported as operation failures rather than intentional
    /// cancellation of a legacy preview.
    /// </summary>
    /// <remarks>
    /// An HTTP timeout may produce a TaskCanceledException
    /// without cancellation having been requested by the user.
    /// The compatibility wrapper must preserve that failure.
    /// </remarks>
    [TestCase(false)]
    [TestCase(true)]
    public async Task LegacyPreview_WhenUnexpectedCancellationOccurs_ReportsFailure(
        bool useTaskCanceledException)
    {
        Exception expectedException = useTaskCanceledException
            ? new TaskCanceledException("Simulated HTTP timeout.")
            : new OperationCanceledException("Unexpected cancellation.");

        FakeApiEditModernOperations operations = new()
        {
            BlockPreview = true,
            PreviewException = expectedException
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        int abortedCount = 0;
        int failureCount = 0;
        int exceptionCount = 0;
        int completionCount = 0;

        string reportedOperation = null;
        Exception reportedFailure = null;
        Exception reportedException = null;

        editor.Aborted += _ =>
            Interlocked.Increment(ref abortedCount);

        editor.OperationFailed += (_, operation, exception) =>
        {
            reportedOperation = operation;
            reportedFailure = exception;

            Interlocked.Increment(ref failureCount);
        };

        editor.ExceptionCaught += (_, exception) =>
        {
            reportedException = exception;

            Interlocked.Increment(ref exceptionCount);
        };

        editor.PreviewComplete += (_, _) =>
            Interlocked.Increment(ref completionCount);

        editor.Preview(
            "Sandbox",
            "Text that triggers unexpected cancellation");

        Task completion = editor.WaitAsync();

        try
        {
            Assert.That(
                operations.PreviewStarted.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                operations.PreviewCancellationToken
                    .IsCancellationRequested,
                Is.False);
        }
        finally
        {
            operations.AllowPreviewToComplete.Set();

            await completion.WaitAsync(TestTimeout);
        }

        Assert.That(
            completion.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Failed));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(abortedCount, Is.Zero);
        Assert.That(failureCount, Is.EqualTo(1));
        Assert.That(exceptionCount, Is.EqualTo(1));
        Assert.That(completionCount, Is.Zero);

        Assert.That(
            reportedOperation,
            Is.EqualTo("Preview"));

        Assert.That(
            reportedFailure,
            Is.SameAs(expectedException));

        Assert.That(
            reportedException,
            Is.SameAs(expectedException));

        Assert.That(
            operations.PreviewCallCount,
            Is.EqualTo(1));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        // Remove the simulated failure and verify that another
        // operation can complete using the same editor.
        operations.PreviewException = null;
        operations.BlockPreview = false;
        operations.PreviewResult = "<p>Recovered preview</p>";

        editor.Preview(
            "Sandbox",
            "Text for recovery testing");

        await editor.WaitAsync().WaitAsync(TestTimeout);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            operations.PreviewCallCount,
            Is.EqualTo(2));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(abortedCount, Is.Zero);
        Assert.That(failureCount, Is.EqualTo(1));
        Assert.That(exceptionCount, Is.EqualTo(1));
        Assert.That(completionCount, Is.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task QueryAsync_WhenOperationFails_PropagatesException(
        bool useJson)
    {
        InvalidOperationException expectedException =
            new("Controlled query failure.");

        FakeApiEditModernOperations operations = new()
        {
            QueryApiHandler =
                (_, _, _) => throw expectedException,

            QueryApiJsonHandler =
                (_, _, _) => throw expectedException
        };

        AsyncApiEdit editor = CreateEditor(operations);

        int legacyFailureCount = 0;
        int legacyExceptionCount = 0;

        editor.OperationFailed +=
            (_, _, _) => legacyFailureCount++;

        editor.ExceptionCaught +=
            (_, _) => legacyExceptionCount++;

        await Assert.ThatAsync(
            async () => await ExecuteQueryAsync(
                editor,
                useJson),
            Throws.TypeOf<InvalidOperationException>()
                .And.SameAs(expectedException));

        Assert.That(legacyFailureCount, Is.Zero);
        Assert.That(legacyExceptionCount, Is.Zero);
        Assert.That(editor.IsActive, Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task FailedQuery_AllowsSubsequentQuery(
        bool useJson)
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiHandler =
                (_, _, _) => throw new InvalidOperationException(
                    "Controlled query failure."),

            QueryApiJsonHandler =
                (_, _, _) => throw new InvalidOperationException(
                    "Controlled query failure.")
        };

        AsyncApiEdit editor = CreateEditor(operations);

        await Assert.ThatAsync(
            async () => await ExecuteQueryAsync(
                editor,
                useJson),
            Throws.TypeOf<InvalidOperationException>());

        operations.QueryApiHandler = null;
        operations.QueryApiJsonHandler = null;

        operations.QueryApiResult = "<api />";
        operations.QueryApiJsonResult = "{}";

        string result = await ExecuteQueryAsync(
            editor,
            useJson);

        Assert.That(
            result,
            Is.EqualTo(useJson ? "{}" : "<api />"));

        Assert.That(
            operations.QueryApiCallCount +
            operations.QueryApiJsonCallCount,
            Is.EqualTo(2));

        Assert.That(editor.IsActive, Is.False);
    }

    #endregion

    #region Sequential operations

    [Test]
    public async Task RepeatedQueries_ReuseSynchronousEditor()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiResult = "<api />",
            QueryApiJsonResult = "{}"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        for (int index = 0; index < 3; index++)
        {
            Assert.That(
                await editor.QueryApiAsync(QueryParameters),
                Is.EqualTo("<api />"));

            Assert.That(
                await editor.QueryApiJsonAsync(QueryParameters),
                Is.EqualTo("{}"));

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                operations.QueryApiEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                operations.QueryApiJsonEditor,
                Is.SameAs(originalEditor));

            Assert.That(editor.IsActive, Is.False);
        }

        Assert.That(
            operations.QueryApiCallCount,
            Is.EqualTo(3));

        Assert.That(
            operations.QueryApiJsonCallCount,
            Is.EqualTo(3));
    }

    #endregion

    #region Test helpers

    /// <summary>
    /// Creates a compatibility editor using the supplied
    /// controlled operations adapter.
    /// </summary>
    private static AsyncApiEdit CreateEditor(
        FakeApiEditModernOperations operations)
    {
        return new AsyncApiEdit(
            new ApiEdit(WikiUrl),
            operations);
    }

    /// <summary>
    /// Executes either an XML or JSON query through
    /// the compatibility editor.
    /// </summary>
    private static Task<string> ExecuteQueryAsync(
        AsyncApiEdit editor,
        bool useJson,
        CancellationToken cancellationToken = default)
    {
        return useJson
            ? editor.QueryApiJsonAsync(
                QueryParameters,
                cancellationToken)
            : editor.QueryApiAsync(
                QueryParameters,
                cancellationToken);
    }

    #endregion

    #region Operation waiting

    /// <summary>
    /// Verifies that asynchronous waiting completes immediately
    /// when no API operation is active.
    /// </summary>
    [Test]
    public async Task WaitAsync_WhenIdle_CompletesImmediately()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        Task waitingTask = editor.WaitAsync();

        Assert.That(
            waitingTask.IsCompletedSuccessfully,
            Is.True);

        await waitingTask;

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    /// <summary>
    /// Verifies that asynchronous waiting observes an active
    /// task-based XML or JSON API query.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task WaitAsync_WhenQueryIsActive_WaitsForCompletion(
        bool useJson)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            useJson);

        Task waitingTask;

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            waitingTask = editor.WaitAsync();

            Assert.That(
                waitingTask.IsCompleted,
                Is.False);

            Assert.That(
                runningQuery.IsCompleted,
                Is.False);
        }
        finally
        {
            release.Set();

            await runningQuery.WaitAsync(TestTimeout);
        }

        await waitingTask.WaitAsync(TestTimeout);

        Assert.That(
            waitingTask.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            await runningQuery,
            Is.EqualTo("Completed query"));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that asynchronous waiting observes an active
    /// legacy preview and its completion callback.
    /// </summary>
    [Test]
    public async Task WaitAsync_WhenLegacyPreviewIsActive_WaitsForCompletion()
    {
        FakeApiEditModernOperations operations = new()
        {
            BlockPreview = true,
            PreviewResult = "<p>Completed preview</p>"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        int completionCount = 0;
        string completedPreview = string.Empty;

        editor.PreviewComplete += (_, result) =>
        {
            completedPreview = result;

            Interlocked.Increment(ref completionCount);
        };

        editor.Preview(
            "Sandbox",
            "Example text");

        Task waitingTask = editor.WaitAsync();

        try
        {
            Assert.That(
                operations.PreviewStarted.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                waitingTask.IsCompleted,
                Is.False);

            Assert.That(
                Volatile.Read(ref completionCount),
                Is.Zero);
        }
        finally
        {
            operations.AllowPreviewToComplete.Set();

            await waitingTask.WaitAsync(TestTimeout);
        }

        Assert.That(
            waitingTask.IsCompletedSuccessfully,
            Is.True);

        Assert.That(completionCount, Is.EqualTo(1));

        Assert.That(
            completedPreview,
            Is.EqualTo("<p>Completed preview</p>"));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    /// <summary>
    /// Verifies that waiting for a failed API query does not
    /// propagate the operation exception through the wait.
    /// </summary>
    /// <remarks>
    /// The original operation task must retain the exception
    /// so that callers can handle the actual API failure.
    /// </remarks>
    [TestCase(false)]
    [TestCase(true)]
    public async Task WaitAsync_WhenQueryFails_DoesNotPropagateException(
        bool useJson)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        InvalidOperationException expectedException = new(
            "Simulated API query failure.");

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            throw expectedException;
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            useJson);

        Task waitingTask = editor.WaitAsync();

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            Assert.That(waitingTask.IsCompleted, Is.False);
        }
        finally
        {
            release.Set();

            await waitingTask.WaitAsync(TestTimeout);

            await ((Task)runningQuery.WaitAsync(TestTimeout))
                .ConfigureAwait(
                    ConfigureAwaitOptions.SuppressThrowing);
        }

        Assert.That(
            waitingTask.IsCompletedSuccessfully,
            Is.True);

        Assert.That(runningQuery.IsFaulted, Is.True);

        Assert.That(
            runningQuery.Exception.InnerException,
            Is.SameAs(expectedException));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that waiting for a cancelled API query
    /// completes without propagating cancellation.
    /// </summary>
    /// <remarks>
    /// The original operation task must remain cancelled.
    /// </remarks>
    [TestCase(false)]
    [TestCase(true)]
    public async Task WaitAsync_WhenQueryIsCancelled_CompletesSuccessfully(
        bool useJson)
    {
        using CancellationTokenSource cancellation = new();

        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            useJson,
            cancellation.Token);

        Task waitingTask = editor.WaitAsync();

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            Assert.That(waitingTask.IsCompleted, Is.False);

            cancellation.Cancel();
        }
        finally
        {
            release.Set();

            await waitingTask.WaitAsync(TestTimeout);

            await ((Task)runningQuery.WaitAsync(TestTimeout))
                .ConfigureAwait(
                    ConfigureAwaitOptions.SuppressThrowing);
        }

        Assert.That(
            waitingTask.IsCompletedSuccessfully,
            Is.True);

        Assert.That(runningQuery.IsCanceled, Is.True);

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that multiple asynchronous callers can wait
    /// for the same API operation without interfering with
    /// each other or the underlying operation.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task WaitAsync_MultipleWaiters_AllComplete(
        bool useJson)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            useJson);

        Task firstWaiter = editor.WaitAsync();
        Task secondWaiter = editor.WaitAsync();
        Task thirdWaiter = editor.WaitAsync();

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(firstWaiter.IsCompleted, Is.False);
            Assert.That(secondWaiter.IsCompleted, Is.False);
            Assert.That(thirdWaiter.IsCompleted, Is.False);

            Assert.That(editor.IsActive, Is.True);
        }
        finally
        {
            release.Set();

            await Task.WhenAll(
                runningQuery,
                firstWaiter,
                secondWaiter,
                thirdWaiter).WaitAsync(TestTimeout);
        }

        Assert.That(
            firstWaiter.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            secondWaiter.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            thirdWaiter.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            await runningQuery,
            Is.EqualTo("Completed query"));

        Assert.That(
            operations.QueryApiCallCount +
            operations.QueryApiJsonCallCount,
            Is.EqualTo(1));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that each asynchronous wait observes the
    /// current operation rather than retaining a previously
    /// completed operation task.
    /// </summary>
    [Test]
    public async Task WaitAsync_SequentialOperations_TracksCurrentOperation()
    {
        FakeApiEditModernOperations operations = new()
        {
            QueryApiResult = "<api />"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        Task<string> firstQuery = ExecuteQueryAsync(
            editor,
            false);

        await editor.WaitAsync().WaitAsync(TestTimeout);

        Assert.That(
            await firstQuery,
            Is.EqualTo("<api />"));

        Assert.That(editor.IsActive, Is.False);

        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        operations.QueryApiJsonHandler =
            (apiEditor, parameters, token) =>
            {
                started.Set();

                if (!release.Wait(TimeSpan.FromSeconds(10)))
                {
                    throw new TimeoutException(
                        "The second query was not released.");
                }

                token.ThrowIfCancellationRequested();

                return "{\"query\":{}}";
            };

        Task<string> secondQuery = ExecuteQueryAsync(
            editor,
            true);

        Task waitingTask = editor.WaitAsync();

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(
                firstQuery.IsCompletedSuccessfully,
                Is.True);

            Assert.That(secondQuery.IsCompleted, Is.False);

            Assert.That(waitingTask.IsCompleted, Is.False);

            Assert.That(editor.IsActive, Is.True);
        }
        finally
        {
            release.Set();

            await Task.WhenAll(
                secondQuery,
                waitingTask).WaitAsync(TestTimeout);
        }

        Assert.That(
            await secondQuery,
            Is.EqualTo("{\"query\":{}}"));

        Assert.That(
            waitingTask.IsCompletedSuccessfully,
            Is.True);

        Assert.That(operations.QueryApiCallCount, Is.EqualTo(1));

        Assert.That(operations.QueryApiJsonCallCount, Is.EqualTo(1));

        Assert.That(editor.IsActive, Is.False);
    }
    #endregion

    #region Editor reset
    /// <summary>
    /// Verifies that an idle editor can be reset without
    /// replacing the underlying synchronous editor.
    /// </summary>
    [Test]
    public void Reset_WhenIdle_ResetsUnderlyingEditor()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        int stateChangedCount = 0;
        int abortedCount = 0;

        editor.StateChanged += _ => stateChangedCount++;
        editor.Aborted += _ => abortedCount++;

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            () => editor.Reset(),
            Throws.Nothing);

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(
            operations.ResetEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));

        Assert.That(stateChangedCount, Is.EqualTo(1));
        Assert.That(abortedCount, Is.Zero);

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that resetting an aborted editor restores
    /// its state without raising another aborted event.
    /// </summary>
    [Test]
    public void Reset_WhenAborted_RestoresReadyState()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        int abortedCount = 0;
        int stateChangedCount = 0;

        editor.Aborted += _ => abortedCount++;
        editor.StateChanged += _ => stateChangedCount++;

        editor.Abort();

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Aborted));

        Assert.That(abortedCount, Is.EqualTo(1));
        Assert.That(stateChangedCount, Is.EqualTo(1));

        editor.Reset();

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(abortedCount, Is.EqualTo(1));
        Assert.That(stateChangedCount, Is.EqualTo(2));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that resetting an editor during an active
    /// task-based API query is safely rejected.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Reset_WhenQueryIsActive_RejectsReset(
        bool useJson)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        int abortedCount = 0;
        int stateChangedCount = 0;

        editor.Aborted += _ => abortedCount++;
        editor.StateChanged += _ => stateChangedCount++;

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            useJson);

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            var originalState = editor.State;

            Assert.That(
                () => editor.Reset(),
                Throws.TypeOf<InvocationException>());

            Assert.That(operations.ResetCallCount, Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.State,
                Is.EqualTo(originalState));

            Assert.That(abortedCount, Is.Zero);
            Assert.That(stateChangedCount, Is.Zero);

            Assert.That(editor.IsActive, Is.True);
            Assert.That(runningQuery.IsCompleted, Is.False);

            CancellationToken operationToken = useJson
                ? operations.QueryApiJsonCancellationToken
                : operations.QueryApiCancellationToken;

            Assert.That(
                operationToken.IsCancellationRequested,
                Is.False);
        }
        finally
        {
            release.Set();

            await runningQuery.WaitAsync(TestTimeout);
        }

        Assert.That(
            await runningQuery,
            Is.EqualTo("Completed query"));

        Assert.That(editor.IsActive, Is.False);

        // Resetting must now succeed because the query
        // has completed.
        editor.Reset();

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    /// <summary>
    /// Verifies that a reset failure is propagated without
    /// preventing subsequent API operations.
    /// </summary>
    [Test]
    public async Task Reset_WhenResetFails_PropagatesException()
    {
        InvalidOperationException expectedException = new(
            "Simulated editor reset failure.");

        FakeApiEditModernOperations operations = new()
        {
            QueryApiResult = "<api />",
            ResetHandler = _ => throw expectedException
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        editor.Abort();

        int stateChangedCount = 0;
        int abortedCount = 0;

        editor.StateChanged += _ => stateChangedCount++;
        editor.Aborted += _ => abortedCount++;

        var actualException =
            Assert.Throws<InvalidOperationException>(
                () => editor.Reset());

        Assert.That(
            actualException,
            Is.SameAs(expectedException));

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(
            operations.ResetEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Aborted));

        Assert.That(stateChangedCount, Is.Zero);
        Assert.That(abortedCount, Is.Zero);

        Assert.That(editor.IsActive, Is.False);

        // Remove the simulated failure and verify that
        // another reset can complete successfully.
        operations.ResetHandler = null;

        editor.Reset();

        Assert.That(operations.ResetCallCount, Is.EqualTo(2));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));

        // Verify that the operation gate was released.
        string result = await ExecuteQueryAsync(
            editor,
            false).WaitAsync(TestTimeout);

        Assert.That(result, Is.EqualTo("<api />"));

        Assert.That(operations.QueryApiCallCount, Is.EqualTo(1));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that resetting during an active legacy
    /// preview operation is safely rejected.
    /// </summary>
    [Test]
    public async Task Reset_WhenLegacyPreviewIsActive_RejectsReset()
    {
        FakeApiEditModernOperations operations = new()
        {
            BlockPreview = true,
            PreviewResult = "<p>Completed preview</p>"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        int abortedCount = 0;
        int completionCount = 0;

        editor.Aborted += _ =>
            Interlocked.Increment(ref abortedCount);

        editor.PreviewComplete += (_, _) =>
            Interlocked.Increment(ref completionCount);

        editor.Preview(
            "Sandbox",
            "Example text");

        Task completion = editor.WaitAsync();

        try
        {
            Assert.That(
                operations.PreviewStarted.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEdit.EditState.Working));

            Assert.That(
                () => editor.Reset(),
                Throws.TypeOf<InvocationException>());

            Assert.That(operations.ResetCallCount, Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEdit.EditState.Working));

            Assert.That(
                operations.PreviewCancellationToken
                    .IsCancellationRequested,
                Is.False);

            Assert.That(abortedCount, Is.Zero);
            Assert.That(completionCount, Is.Zero);
            Assert.That(completion.IsCompleted, Is.False);
            Assert.That(editor.IsActive, Is.True);
        }
        finally
        {
            operations.AllowPreviewToComplete.Set();

            await completion.WaitAsync(TestTimeout);
        }

        Assert.That(completionCount, Is.EqualTo(1));
        Assert.That(abortedCount, Is.Zero);
        Assert.That(editor.IsActive, Is.False);

        editor.Reset();

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    /// <summary>
    /// Verifies that resetting during an active Watch or
    /// Unwatch operation is safely rejected.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Reset_WhenWatchOperationIsActive_RejectsReset(
        bool unwatch)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        void HandleWatchOperation(
            ApiEdit apiEditor,
            string title,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked watch operation was not released.");
            }

            token.ThrowIfCancellationRequested();
        }

        operations.WatchHandler = HandleWatchOperation;
        operations.UnwatchHandler = HandleWatchOperation;

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        int abortedCount = 0;
        int stateChangedCount = 0;

        editor.Aborted += _ => abortedCount++;
        editor.StateChanged += _ => stateChangedCount++;

        Task runningOperation = unwatch
            ? editor.UnwatchArticleAsync("Sandbox")
            : editor.WatchArticleAsync("Sandbox");

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            var originalState = editor.State;

            Assert.That(
                () => editor.Reset(),
                Throws.TypeOf<InvocationException>());

            Assert.That(operations.ResetCallCount, Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.State,
                Is.EqualTo(originalState));

            CancellationToken operationToken = unwatch
                ? operations.UnwatchCancellationToken
                : operations.WatchCancellationToken;

            Assert.That(
                operationToken.IsCancellationRequested,
                Is.False);

            Assert.That(abortedCount, Is.Zero);
            Assert.That(stateChangedCount, Is.Zero);

            Assert.That(editor.IsActive, Is.True);
            Assert.That(runningOperation.IsCompleted, Is.False);
        }
        finally
        {
            release.Set();

            await runningOperation.WaitAsync(TestTimeout);
        }

        Assert.That(
            runningOperation.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            operations.WatchCallCount,
            Is.EqualTo(unwatch ? 0 : 1));

        Assert.That(
            operations.UnwatchCallCount,
            Is.EqualTo(unwatch ? 1 : 0));

        Assert.That(editor.IsActive, Is.False);

        editor.Reset();

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    /// <summary>
    /// Verifies that an editor can be safely reset after
    /// a task-based API query has been cancelled.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Reset_AfterQueryCancellation_Succeeds(
        bool useJson)
    {
        using ManualResetEventSlim started = new(false);
        using ManualResetEventSlim release = new(false);

        FakeApiEditModernOperations operations = new();

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            started.Set();

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked query was not released.");
            }

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        Task<string> runningQuery = ExecuteQueryAsync(
            editor,
            useJson);

        Task completion = editor.WaitAsync();

        try
        {
            Assert.That(
                started.Wait(TestTimeout),
                Is.True);

            Assert.That(editor.IsActive, Is.True);

            editor.Abort();

            // Cancellation has been requested, but the
            // underlying operation has not yet completed.
            Assert.That(
                () => editor.Reset(),
                Throws.TypeOf<InvocationException>());

            Assert.That(operations.ResetCallCount, Is.Zero);
        }
        finally
        {
            release.Set();

            await completion.WaitAsync(TestTimeout);
        }

        Assert.That(runningQuery.IsCanceled, Is.True);
        Assert.That(editor.IsActive, Is.False);

        editor.Reset();

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(
            operations.ResetEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));

        // Verify that another operation can start after
        // cancellation and resetting.
        operations.QueryApiHandler = null;
        operations.QueryApiJsonHandler = null;

        operations.QueryApiResult = "<api />";
        operations.QueryApiJsonResult = "{\"query\":{}}";

        string result = await ExecuteQueryAsync(
            editor,
            useJson).WaitAsync(TestTimeout);

        Assert.That(
            result,
            Is.EqualTo(
                useJson ? "{\"query\":{}}" : "<api />"));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that an editor can be safely reset after
    /// a task-based API query has failed.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Reset_AfterQueryFailure_Succeeds(
        bool useJson)
    {
        InvalidOperationException expectedException = new(
            "Simulated API query failure.");

        FakeApiEditModernOperations operations = new()
        {
            QueryApiHandler = (_, _, _) =>
                throw expectedException,

            QueryApiJsonHandler = (_, _, _) =>
                throw expectedException
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        Task<string> failedQuery = ExecuteQueryAsync(
            editor,
            useJson);

        await Assert.ThatAsync(
            async () => await failedQuery.WaitAsync(TestTimeout),
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(failedQuery.IsFaulted, Is.True);

        Assert.That(
            failedQuery.Exception.InnerException,
            Is.SameAs(expectedException));

        await editor.WaitAsync().WaitAsync(TestTimeout);

        Assert.That(editor.IsActive, Is.False);

        Assert.That(operations.ResetCallCount, Is.Zero);

        editor.Reset();

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(
            operations.ResetEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));

        // Remove the simulated failure and verify that
        // subsequent operations remain usable.
        operations.QueryApiHandler = null;
        operations.QueryApiJsonHandler = null;

        operations.QueryApiResult = "<api />";
        operations.QueryApiJsonResult = "{\"query\":{}}";

        string result = await ExecuteQueryAsync(
            editor,
            useJson).WaitAsync(TestTimeout);

        Assert.That(
            result,
            Is.EqualTo(
                useJson ? "{\"query\":{}}" : "<api />"));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that a task-based API query cannot begin
    /// executing while the underlying editor is being reset.
    /// </summary>
    /// <remarks>
    /// Reset and operation startup must be synchronized
    /// so that the underlying editor is never accessed by
    /// both operations simultaneously.
    /// </remarks>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Reset_WhenQueryStartsConcurrently_PreventsOverlap(
        bool useJson)
    {
        using ManualResetEventSlim resetStarted = new(false);
        using ManualResetEventSlim releaseReset = new(false);
        using ManualResetEventSlim queryAttempted = new(false);
        using ManualResetEventSlim queryStarted = new(false);

        int resetFinished = 0;
        int overlapCount = 0;

        FakeApiEditModernOperations operations = new();

        operations.ResetHandler = _ =>
        {
            resetStarted.Set();

            if (!releaseReset.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException(
                    "The blocked reset was not released.");
            }

            Volatile.Write(ref resetFinished, 1);
        };

        string HandleQuery(
            ApiEdit apiEditor,
            string parameters,
            CancellationToken token)
        {
            if (Volatile.Read(ref resetFinished) == 0)
            {
                Interlocked.Increment(ref overlapCount);
            }

            queryStarted.Set();

            token.ThrowIfCancellationRequested();

            return "Completed query";
        }

        operations.QueryApiHandler = HandleQuery;
        operations.QueryApiJsonHandler = HandleQuery;

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        Task resetTask = Task.Run(() => editor.Reset());

        Task<string> queryTask = null;

        try
        {
            Assert.That(
                resetStarted.Wait(TestTimeout),
                Is.True,
                "The reset operation did not start.");

            queryTask = Task.Run(async () =>
            {
                queryAttempted.Set();

                return await ExecuteQueryAsync(
                    editor,
                    useJson);
            });

            Assert.That(
                queryAttempted.Wait(TestTimeout),
                Is.True,
                "The query startup attempt did not begin.");

            Assert.That(
                resetTask.IsCompleted,
                Is.False);

            Assert.That(
                queryTask.IsCompleted,
                Is.False);

            Assert.That(
                queryStarted.IsSet,
                Is.False);

            Assert.That(
                Volatile.Read(ref overlapCount),
                Is.Zero);
        }
        finally
        {
            releaseReset.Set();

            if (queryTask != null)
            {
                await Task.WhenAll(
                    resetTask,
                    queryTask).WaitAsync(TestTimeout);
            }
            else
            {
                await resetTask.WaitAsync(TestTimeout);
            }
        }

        Assert.That(
            resetTask.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            queryTask.IsCompletedSuccessfully,
            Is.True);

        Assert.That(
            await queryTask,
            Is.EqualTo("Completed query"));

        Assert.That(
            queryStarted.IsSet,
            Is.True);

        Assert.That(
            Volatile.Read(ref resetFinished),
            Is.EqualTo(1));

        Assert.That(overlapCount, Is.Zero);

        Assert.That(operations.ResetCallCount, Is.EqualTo(1));

        Assert.That(
            operations.QueryApiCallCount +
            operations.QueryApiJsonCallCount,
            Is.EqualTo(1));

        Assert.That(
            operations.ResetEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }
    #endregion

    #region CAPTCHA handling


    /// <summary>
    /// Creates a representative CAPTCHA challenge without
    /// contacting a live MediaWiki installation.
    /// </summary>
    private static CaptchaChallenge CreateCaptchaChallenge()
    {
        return new CaptchaChallenge(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["mime"] = "application/javascript",
                ["key"] = "example-site-key",
                ["error"] = "missing-token"
            });
    }

    /// <summary>
    /// Creates a representative CAPTCHA verification response
    /// without contacting a live MediaWiki installation.
    /// </summary>
    private static CaptchaResponse CreateCaptchaResponse()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "example-challenge-id"
            });

        return new CaptchaResponse(
            challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = "example-challenge-id",
                ["captchaword"] = "Example answer"
            });
    }

    /// <summary>
    /// Verifies that a CAPTCHA rejection preserves the original
    /// exception and structured challenge for the awaiting caller.
    /// </summary>
    [Test]
    public async Task SaveArticleAsync_WhenCaptchaRequired_PreservesExceptionAndChallenge()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        CaptchaChallenge challenge = CreateCaptchaChallenge();

        CaptchaException expectedException = new(
            editor.SynchronousEditor,
            challenge);

        operations.SaveExceptionFactory =
            _ => expectedException;

        var saveTask = editor.SaveArticleAsync(
            "Example article text",
            "Example edit summary",
            false,
            default);

        await Assert.ThatAsync(
            async () => await saveTask.WaitAsync(TestTimeout),
            Throws.TypeOf<CaptchaException>()
                .And.SameAs(expectedException));

        Assert.That(saveTask.IsFaulted, Is.True);
        Assert.That(saveTask.IsCanceled, Is.False);

        Assert.That(
            expectedException.Challenge,
            Is.SameAs(challenge));

        Assert.That(
            operations.SaveCallCount,
            Is.EqualTo(1));

        Assert.That(
            operations.SaveCaptchaResponse,
            Is.Null);

        Assert.That(
            operations.SaveContentModel,
            Is.EqualTo("wikitext"));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that a task-based CAPTCHA rejection does not
    /// invoke legacy failure or cancellation event handlers.
    /// </summary>
    [Test]
    public async Task SaveArticleAsync_WhenCaptchaRequired_DoesNotRaiseLegacyExceptionCaught()
    {
        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = apiEditor =>
                new CaptchaException(
                    apiEditor,
                    CreateCaptchaChallenge())
        };

        AsyncApiEdit editor = CreateEditor(operations);

        int failureCount = 0;
        int exceptionCount = 0;
        int abortedCount = 0;

        editor.OperationFailed += (_, _, _) =>
            Interlocked.Increment(ref failureCount);

        editor.ExceptionCaught += (_, _) =>
            Interlocked.Increment(ref exceptionCount);

        editor.Aborted += _ =>
            Interlocked.Increment(ref abortedCount);

        await Assert.ThatAsync(
            async () => await editor.SaveArticleAsync(
                "Example article text",
                "Example edit summary",
                false,
                default).WaitAsync(TestTimeout),
            Throws.TypeOf<CaptchaException>());

        Assert.That(failureCount, Is.Zero);
        Assert.That(exceptionCount, Is.Zero);
        Assert.That(abortedCount, Is.Zero);

        Assert.That(
            operations.SaveCallCount,
            Is.EqualTo(1));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that a CAPTCHA-rejected edit is not reported
    /// as a successfully completed save.
    /// </summary>
    [Test]
    public async Task SaveArticleAsync_WhenCaptchaRequired_DoesNotRaiseSaveComplete()
    {
        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = apiEditor =>
                new CaptchaException(
                    apiEditor,
                    CreateCaptchaChallenge())
        };

        AsyncApiEdit editor = CreateEditor(operations);

        int completionCount = 0;

        editor.SaveComplete += (_, _) =>
            Interlocked.Increment(ref completionCount);

        await Assert.ThatAsync(
            async () => await editor.SaveArticleAsync(
                "Example article text",
                "Example edit summary",
                false,
                default).WaitAsync(TestTimeout),
            Throws.TypeOf<CaptchaException>());

        Assert.That(completionCount, Is.Zero);

        Assert.That(
            operations.SaveCallCount,
            Is.EqualTo(1));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that CAPTCHA rejection does not replace the
    /// existing synchronous editor or invoke the adapter reset.
    /// </summary>
    [Test]
    public async Task SaveArticleAsync_WhenCaptchaRequired_PreservesExistingEditor()
    {
        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = apiEditor =>
                new CaptchaException(
                    apiEditor,
                    CreateCaptchaChallenge())
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        var originalState = editor.State;

        await Assert.ThatAsync(
            async () => await editor.SaveArticleAsync(
                "Example article text",
                "Example edit summary",
                false,
                default).WaitAsync(TestTimeout),
            Throws.TypeOf<CaptchaException>());

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            operations.SaveEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            operations.ResetCallCount,
            Is.Zero);

        Assert.That(
            editor.State,
            Is.EqualTo(originalState));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that a CAPTCHA rejection does not prevent
    /// subsequent API operations using the same editor.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task SaveArticleAsync_AfterCaptchaRequired_AllowsAnotherOperation(
        bool useJson)
    {
        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = apiEditor =>
                new CaptchaException(
                    apiEditor,
                    CreateCaptchaChallenge()),

            QueryApiResult = "<api />",
            QueryApiJsonResult = "{}"
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        await Assert.ThatAsync(
            async () => await editor.SaveArticleAsync(
                "Example article text",
                "Example edit summary",
                false,
                default).WaitAsync(TestTimeout),
            Throws.TypeOf<CaptchaException>());

        Assert.That(editor.IsActive, Is.False);

        // Verify that another API operation can complete
        // without resetting or replacing the editor.
        string result = await ExecuteQueryAsync(
            editor,
            useJson).WaitAsync(TestTimeout);

        Assert.That(
            result,
            Is.EqualTo(useJson ? "{}" : "<api />"));

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            useJson
                ? operations.QueryApiJsonEditor
                : operations.QueryApiEditor,
            Is.SameAs(originalEditor));

        Assert.That(
            operations.SaveCallCount,
            Is.EqualTo(1));

        Assert.That(
            operations.QueryApiCallCount,
            Is.EqualTo(useJson ? 0 : 1));

        Assert.That(
            operations.QueryApiJsonCallCount,
            Is.EqualTo(useJson ? 1 : 0));

        Assert.That(
            operations.ResetCallCount,
            Is.Zero);

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that the public asynchronous save method forwards
    /// CAPTCHA verification and the original edit parameters.
    /// </summary>
    [Test]
    public async Task SaveArticleAsync_WithCaptchaResponse_ForwardsResponseAndEditParameters()
    {
        CaptchaResponse response = CreateCaptchaResponse();

        InvalidOperationException expectedException =
            new("Controlled save failure.");

        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = _ => expectedException
        };

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        var originalState = editor.State;

        const string pageText = "Controlled article text";
        const string summary = "Controlled edit summary";
        const string contentModel = "wikitext";

        WatchOptions watch = WatchOptions.NoChange;

        var saveTask = editor.SaveArticleAsync(
            pageText,
            summary,
            true,
            watch,
            contentModel,
            response,
            CancellationToken.None);

        await Assert.ThatAsync(
            async () => await saveTask.WaitAsync(TestTimeout),
            Throws.TypeOf<InvalidOperationException>()
                .And.SameAs(expectedException));

        Assert.Multiple(() =>
        {
            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.SaveCaptchaResponse,
                Is.SameAs(response));

            Assert.That(
                operations.SavePageText,
                Is.EqualTo(pageText));

            Assert.That(
                operations.SaveSummary,
                Is.EqualTo(summary));

            Assert.That(
                operations.SaveMinor,
                Is.True);

            Assert.That(
                operations.SaveWatch,
                Is.EqualTo(watch));

            Assert.That(
                operations.SaveContentModel,
                Is.EqualTo(contentModel));

            Assert.That(
                operations.SaveCancellationToken.CanBeCanceled,
                Is.True);

            Assert.That(
                operations.SaveEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                operations.ResetCallCount,
                Is.Zero);

            Assert.That(
                editor.State,
                Is.EqualTo(originalState));

            Assert.That(saveTask.IsFaulted, Is.True);
            Assert.That(editor.IsActive, Is.False);
        });
    }

    /// <summary>
    /// Verifies that an already-cancelled CAPTCHA verification
    /// request does not invoke the underlying save operation.
    /// </summary>
    [Test]
    public async Task SaveArticleAsync_WithCaptchaResponse_WhenAlreadyCanceled_DoesNotExecute()
    {
        CaptchaResponse response = CreateCaptchaResponse();

        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        var originalState = editor.State;

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        var saveTask = editor.SaveArticleAsync(
            "Controlled article text",
            "Controlled edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            response,
            cancellation.Token);

        await Assert.ThatAsync(
            async () => await saveTask.WaitAsync(TestTimeout),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.Multiple(() =>
        {
            Assert.That(saveTask.IsCanceled, Is.True);
            Assert.That(saveTask.IsFaulted, Is.False);

            Assert.That(
                operations.SaveCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveCaptchaResponse,
                Is.Null);

            Assert.That(
                operations.ResetCallCount,
                Is.Zero);

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.State,
                Is.EqualTo(originalState));

            Assert.That(editor.IsActive, Is.False);
        });
    }

    /// <summary>
    /// Verifies that rejected CAPTCHA verification preserves
    /// the replacement challenge without invoking legacy
    /// failure, cancellation or completion handlers.
    /// </summary>
    [Test]
    public async Task SaveArticleAsync_WhenCaptchaResponseIsRejected_PreservesReplacementChallenge()
    {
        CaptchaResponse response = CreateCaptchaResponse();

        CaptchaChallenge replacementChallenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "replacement-challenge-id"
            });

        FakeApiEditModernOperations operations = new();

        AsyncApiEdit editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        var originalState = editor.State;

        CaptchaException expectedException = new(
            originalEditor,
            replacementChallenge);

        operations.SaveExceptionFactory =
            _ => expectedException;

        int failureCount = 0;
        int exceptionCount = 0;
        int abortedCount = 0;
        int completionCount = 0;

        editor.OperationFailed += (_, _, _) =>
            Interlocked.Increment(ref failureCount);

        editor.ExceptionCaught += (_, _) =>
            Interlocked.Increment(ref exceptionCount);

        editor.Aborted += _ =>
            Interlocked.Increment(ref abortedCount);

        editor.SaveComplete += (_, _) =>
            Interlocked.Increment(ref completionCount);

        var saveTask = editor.SaveArticleAsync(
            "Controlled article text",
            "Controlled edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            response,
            CancellationToken.None);

        await Assert.ThatAsync(
            async () => await saveTask.WaitAsync(TestTimeout),
            Throws.TypeOf<CaptchaException>()
                .And.SameAs(expectedException));

        Assert.Multiple(() =>
        {
            Assert.That(
                expectedException.Challenge,
                Is.SameAs(replacementChallenge));

            Assert.That(
                expectedException.Challenge.Id,
                Is.EqualTo("replacement-challenge-id"));

            Assert.That(
                expectedException.Challenge,
                Is.Not.SameAs(response.Challenge));

            Assert.That(
                response.Challenge.Id,
                Is.EqualTo("example-challenge-id"));

            Assert.That(
                operations.SaveCaptchaResponse,
                Is.SameAs(response));

            Assert.That(
                operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(
                operations.ResetCallCount,
                Is.Zero);

            Assert.That(
                operations.SaveEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.SynchronousEditor,
                Is.SameAs(originalEditor));

            Assert.That(
                editor.State,
                Is.EqualTo(originalState));

            Assert.That(failureCount, Is.Zero);
            Assert.That(exceptionCount, Is.Zero);
            Assert.That(abortedCount, Is.Zero);
            Assert.That(completionCount, Is.Zero);

            Assert.That(saveTask.IsFaulted, Is.True);
            Assert.That(saveTask.IsCanceled, Is.False);
            Assert.That(editor.IsActive, Is.False);
        });
    }
    #endregion
}
