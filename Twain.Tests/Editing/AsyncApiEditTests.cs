
using NUnit.Framework;
using Twain.Core.API;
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
            null,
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
            () => new AsyncApiEdit(null, null, operations),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void Constructor_WhenOperationsAreNull_Throws()
    {
        ApiEdit synchronousEditor = new(WikiUrl);

        Assert.That(
            () => new AsyncApiEdit(
                synchronousEditor,
                null,
                null),
            Throws.TypeOf<ArgumentNullException>());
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
        string parameters)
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
    public void ActiveLegacyPreview_RejectsQuery(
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
            editor.Wait();
        }

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEdit.EditState.Ready));
    }

    #endregion

    #region Failure handling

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
            null,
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
}
