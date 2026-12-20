using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Captcha;
using Twain.Tests.Infrastructure;

namespace Twain.Tests.Editing;

/// <summary>
/// Tests the task-based AsyncApiEditModern wrapper without network access.
///
/// Each test supplies a fake IAsyncApiEditModernOperations implementation.
/// The fake controls the result returned to AsyncApiEditModern and never
/// calls the real ApiEdit instance.
/// </summary>
[TestFixture]
[Category("AsyncApiEditModern")]
public class AsyncApiEditModernTests
{
    [Test]
    public void PreviewAsync_ReturnsResultFromInjectedOperations()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            PreviewResult = "<p>Controlled preview result</p>"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        string result = editor.PreviewAsync(
            "Sandbox",
            "Controlled test text").GetAwaiter().GetResult();

        Assert.That(
            result,
            Is.EqualTo("<p>Controlled preview result</p>"));

        Assert.That(operations.PreviewCallCount, Is.EqualTo(1));
        Assert.That(operations.PreviewTitle, Is.EqualTo("Sandbox"));

        Assert.That(
            operations.PreviewText,
            Is.EqualTo("Controlled test text"));

        Assert.That(
            operations.PreviewEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void PreviewAsync_PassesLinkedCancellationTokenToOperationsAdapter()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            BlockPreview = true,
            PreviewResult = "<p>Token propagation preview</p>"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        CancellationTokenSource cancellation = new();

        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text for token propagation",
            cancellation.Token);

        try
        {
            Assert.That(
                operations.PreviewStarted.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The preview operation did not start within the test timeout.");

            Assert.That(operations.PreviewCallCount, Is.EqualTo(1));

            Assert.That(
                operations.PreviewCancellationToken.CanBeCanceled,
                Is.True);

            Assert.That(
                operations.PreviewCancellationToken.IsCancellationRequested,
                Is.False);

            cancellation.Cancel();

            Assert.That(
                operations.PreviewCancellationToken.IsCancellationRequested,
                Is.True);
        }
        finally
        {
            operations.AllowPreviewToComplete.Set();
        }

        Assert.That(
            previewTask.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "The preview operation did not complete within the test timeout.");

        string result = previewTask.GetAwaiter().GetResult();

        Assert.That(
            result,
            Is.EqualTo("<p>Token propagation preview</p>"));
    }

    [Test]
    public void ActivePreview_RejectsConcurrentOperationsResetAndClone()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            BlockPreview = true,
            PreviewResult = "<p>Completed preview</p>"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        var runningPreview = editor.PreviewAsync(
            "Sandbox",
            "Text being previewed");

        try
        {
            // Wait until the fake confirms that the worker operation has
            // started and is holding AsyncApiEditModern's operation gate.
            Assert.That(
                operations.PreviewStarted.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The preview operation did not start within the test timeout.");

            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Working));

            // A second operation must be rejected while the first one owns
            // the shared-operation gate.
            Action startSecondOperation = delegate
            {
                editor.PreviewAsync("Other page", "Other text");
            };

            Assert.That(
                startSecondOperation,
                Throws.TypeOf<InvocationException>());

            // Reset must not touch the shared ApiEdit while preview is active.
            Action resetWhileActive = () => editor.Reset();

            Assert.That(
                resetWhileActive,
                Throws.TypeOf<InvocationException>());

            // Authentication reset must also respect the operation gate.
            Guid authenticationSessionId =
                editor.SynchronousEditor.AuthenticationSessionId;

            Assert.That(
                () => editor.ResetAuthenticationState(),
                Throws.TypeOf<InvocationException>());

            Assert.That(
                editor.SynchronousEditor.AuthenticationSessionId,
                Is.EqualTo(authenticationSessionId));

            // Clone must not clone the shared ApiEdit while preview is active.
            Action cloneWhileActive = () => editor.Clone();

            Assert.That(
                cloneWhileActive,
                Throws.TypeOf<InvocationException>());
        }
        finally
        {
            // Always release the blocked preview, including when an assertion
            // above fails. This prevents a worker task being left running.
            operations.AllowPreviewToComplete.Set();
        }

        // The fake should now be allowed to return normally.
        Assert.That(
            runningPreview.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "The preview operation did not complete within the test timeout.");

        string result = runningPreview.GetAwaiter().GetResult();

        Assert.That(result, Is.EqualTo("<p>Completed preview</p>"));
        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    #region Authentication reset

    /// <summary>
    /// Verifies that resetting authentication invalidates the
    /// previous local authentication context.
    /// </summary>
    [Test]
    public void ResetAuthenticationState_InvalidatesAuthenticationContext()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = CreateEditor(operations);

        Guid originalSessionId =
            editor.SynchronousEditor.AuthenticationSessionId;

        var originalUser = editor.User;

        var originalCookies =
            editor.SynchronousEditor.Cookies;

        editor.ResetAuthenticationState();

        Assert.That(
            editor.SynchronousEditor.AuthenticationSessionId,
            Is.Not.EqualTo(originalSessionId));

        Assert.That(
            editor.User,
            Is.Not.SameAs(originalUser));

        Assert.That(
            editor.SynchronousEditor.Cookies,
            Is.Not.SameAs(originalCookies));

        Assert.That(editor.User.IsLoggedIn, Is.False);
        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that authentication can be reset repeatedly.
    /// </summary>
    [Test]
    public void ResetAuthenticationState_WhenRepeated_RemainsUsable()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = CreateEditor(operations);

        Guid originalSessionId =
            editor.SynchronousEditor.AuthenticationSessionId;

        editor.ResetAuthenticationState();

        Guid firstResetSessionId =
            editor.SynchronousEditor.AuthenticationSessionId;

        editor.ResetAuthenticationState();

        Assert.That(
            firstResetSessionId,
            Is.Not.EqualTo(originalSessionId));

        Assert.That(
            editor.SynchronousEditor.AuthenticationSessionId,
            Is.Not.EqualTo(firstResetSessionId));

        Assert.That(editor.User.IsLoggedIn, Is.False);
        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that authentication reset releases the operation
    /// gate and permits subsequent API operations.
    /// </summary>
    [Test]
    public async Task ResetAuthenticationState_AllowsSubsequentOperations()
    {
        FakeApiEditModernOperations operations = new()
        {
            PreviewResult = "<p>Completed preview</p>"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        await editor.PreviewAsync(
            "Sandbox",
            "Before authentication reset");

        editor.ResetAuthenticationState();

        string result = await editor.PreviewAsync(
            "Sandbox",
            "After authentication reset");

        Assert.That(
            result,
            Is.EqualTo("<p>Completed preview</p>"));

        Assert.That(
            operations.PreviewCallCount,
            Is.EqualTo(2));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    #endregion

    [Test]
    public void ActivePreview_WhenCancellationRequested_CompletesWithActualResult()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            BlockPreview = true,
            PreviewResult = "<p>Preview completed after cancellation request</p>"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ManualResetEventSlim abortedRaised =
            new ManualResetEventSlim(false);

        editor.Aborted +=
            delegate (object sender, EventArgs e)
            {
                abortedRaised.Set();
            };

        var runningPreview = editor.PreviewAsync(
            "Sandbox",
            "Text being previewed");

        try
        {
            // Wait until the fake Preview(...) method has started. At this point,
            // the synchronous operation is already in progress and owns the gate.
            Assert.That(
                operations.PreviewStarted.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The preview operation did not start within the test timeout.");

            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Working));

            // This is a cooperative cancellation request. It cannot interrupt the
            // already-running synchronous fake Preview(...) call.
            Assert.That(editor.CancelCurrentOperation(), Is.True);

            // The operation should remain active until the underlying synchronous
            // call is allowed to return.
            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Working));
        }
        finally
        {
            // Let the fake synchronous operation finish normally.
            operations.AllowPreviewToComplete.Set();
        }

        Assert.That(
            runningPreview.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "The preview operation did not complete within the test timeout.");

        string result = runningPreview.GetAwaiter().GetResult();

        // The actual successful result must be preserved. A late cancellation
        // request must not make this operation appear to have been aborted.
        Assert.That(
            result,
            Is.EqualTo("<p>Preview completed after cancellation request</p>"));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(abortedRaised.IsSet, Is.False);
    }

    [Test]
    public void PreviewAsync_WhenTokenIsAlreadyCanceled_ReturnsCanceledTaskWithoutInvokingPreview()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            PreviewResult = "<p>This result should never be returned</p>"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text that should not be previewed",
            cancellation.Token);

        Assert.That(previewTask.IsCanceled, Is.True);

        Assert.That(operations.PreviewCallCount, Is.EqualTo(0));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    [Test]
    public void PreviewAsync_WhenOperationFails_SetsFailedStateAndRaisesOperationFailed()
    {
        InvalidOperationException expectedException =
            new InvalidOperationException("Controlled preview failure.");

        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            PreviewExceptionFactory =
                delegate (ApiEdit apiEdit)
                {
                    return expectedException;
                }
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        string reportedOperationName = null;
        Exception reportedException = null;

        ManualResetEventSlim operationFailedRaised =
            new ManualResetEventSlim(false);

        editor.OperationFailed +=
            delegate (object sender, AsyncApiEditOperationFailedEventArgs e)
            {
                reportedOperationName = e.OperationName;
                reportedException = e.Exception;
                operationFailedRaised.Set();
            };

        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text that triggers a normal failure");

        Action waitForPreview = () =>
        {
            previewTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForPreview,
            Throws.TypeOf<InvalidOperationException>());

        Assert.That(
            operationFailedRaised.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "OperationFailed was not raised within the test timeout.");

        Assert.That(
            reportedOperationName,
            Is.EqualTo("Preview"));

        Assert.That(
            reportedException,
            Is.SameAs(expectedException));

        Assert.That(
            operations.PreviewCallCount,
            Is.EqualTo(1));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Failed));

        Assert.That(
            editor.IsActive,
            Is.False);
    }

    [Test]
    public void PreviewAsync_WhenLoggedOff_RaisesLoggedOffWithoutOperationFailed()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            PreviewExceptionFactory =
                delegate (ApiEdit apiEdit)
                {
                    return new LoggedOffException(apiEdit);
                }
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ManualResetEventSlim loggedOffRaised =
            new ManualResetEventSlim(false);

        ManualResetEventSlim operationFailedRaised =
            new ManualResetEventSlim(false);

        editor.LoggedOff +=
            delegate (object sender, EventArgs e)
            {
                loggedOffRaised.Set();
            };

        editor.OperationFailed +=
            delegate (object sender, AsyncApiEditOperationFailedEventArgs e)
            {
                operationFailedRaised.Set();
            };

        var previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text that triggers a logged-off failure");

        Action waitForPreview = () =>
        {
            previewTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForPreview,
            Throws.TypeOf<LoggedOffException>());

        Assert.That(
            loggedOffRaised.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "LoggedOff was not raised within the test timeout.");

        // Once LoggedOff has been raised, ReportFailure(...) has completed its
        // special-case branch. This failure must not also be reported as a
        // generic OperationFailed event.
        Assert.That(operationFailedRaised.IsSet, Is.False);

        Assert.That(operations.PreviewCallCount, Is.EqualTo(1));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Failed));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void PreviewAsync_WhenMaxlagOccurs_RaisesMaxlagExceededWithoutOperationFailed()
    {
        const double expectedMaxlag = 12.5;
        const int expectedRetryAfter = 10;

        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            PreviewExceptionFactory =
                delegate (ApiEdit apiEdit)
                {
                    return new MaxlagException(
                        apiEdit,
                        expectedMaxlag,
                        expectedRetryAfter);
                }
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ManualResetEventSlim maxlagRaised =
            new ManualResetEventSlim(false);

        ManualResetEventSlim operationFailedRaised =
            new ManualResetEventSlim(false);

        double reportedMaxlag = 0;
        int reportedRetryAfter = 0;

        editor.MaxlagExceeded +=
            delegate (object sender, AsyncApiEditMaxlagEventArgs e)
            {
                reportedMaxlag = e.Maxlag;
                reportedRetryAfter = e.RetryAfter;
                maxlagRaised.Set();
            };

        editor.OperationFailed +=
            delegate (object sender, AsyncApiEditOperationFailedEventArgs e)
            {
                operationFailedRaised.Set();
            };

        var previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text that triggers maxlag");

        Action waitForPreview = () =>
        {
            previewTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForPreview,
            Throws.TypeOf<MaxlagException>());

        Assert.That(
            maxlagRaised.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "MaxlagExceeded was not raised within the test timeout.");

        // Maxlag is a special API condition. It should not also be raised as
        // the generic OperationFailed compatibility event.
        Assert.That(operationFailedRaised.IsSet, Is.False);

        Assert.That(reportedMaxlag, Is.EqualTo(expectedMaxlag));
        Assert.That(reportedRetryAfter, Is.EqualTo(expectedRetryAfter));

        Assert.That(operations.PreviewCallCount, Is.EqualTo(1));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Failed));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void PreviewAsync_WhenCallbackContextIsSupplied_PostsStateChangedToThatContext()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            PreviewResult = "<p>Context test preview</p>"
        };

        RecordingSynchronizationContext callbackContext =
            new RecordingSynchronizationContext();

        AsyncApiEditModern editor = CreateEditor(
            operations,
            callbackContext);

        int stateChangedCount = 0;
        List<int> eventThreadIds = new();

        editor.StateChanged +=
            delegate (object sender, EventArgs e)
            {
                stateChangedCount++;
                eventThreadIds.Add(Thread.CurrentThread.ManagedThreadId);
            };

        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text for callback-context testing");

        Assert.That(
            previewTask.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "The preview operation did not complete within the test timeout.");

        Assert.That(
            callbackContext.WaitForPostCount(
                2,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "StateChanged notifications were not posted to the callback context.");

        // The custom context has queued the callbacks but has not executed them.
        // This proves the events were posted rather than invoked directly.
        Assert.That(stateChangedCount, Is.EqualTo(0));

        // Simulate the UI message loop processing queued callbacks.
        callbackContext.RunAll();

        // A successful operation changes state twice:
        // Ready -> Working, then Working -> Ready.
        Assert.That(stateChangedCount, Is.EqualTo(2));

        Assert.That(
            eventThreadIds,
            Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));

        Assert.That(
            previewTask.GetAwaiter().GetResult(),
            Is.EqualTo("<p>Context test preview</p>"));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void PreviewAsync_WhenOperationFails_PostsOperationFailedToCallbackContext()
    {
        InvalidOperationException expectedException =
            new InvalidOperationException("Controlled callback-context failure.");

        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            PreviewExceptionFactory =
                delegate (ApiEdit apiEdit)
                {
                    return expectedException;
                }
        };

        RecordingSynchronizationContext callbackContext =
            new RecordingSynchronizationContext();

        AsyncApiEditModern editor = CreateEditor(
            operations,
            callbackContext);

        int operationFailedCount = 0;
        string reportedOperationName = null;
        Exception reportedException = null;
        List<int> eventThreadIds = new();

        editor.OperationFailed +=
            delegate (object sender, AsyncApiEditOperationFailedEventArgs e)
            {
                operationFailedCount++;
                reportedOperationName = e.OperationName;
                reportedException = e.Exception;
                eventThreadIds.Add(Thread.CurrentThread.ManagedThreadId);
            };

        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text that triggers a callback-context failure");

        // The failure path posts three callbacks:
        // 1. StateChanged for Ready -> Working
        // 2. StateChanged for Working -> Failed
        // 3. OperationFailed for the original exception.
        //
        // Waiting for all three posts also confirms the operation has reached its
        // completion and notification path without calling Task.Wait(...), which
        // would throw AggregateException for an intentionally faulted task.
        Assert.That(
            callbackContext.WaitForPostCount(
                3,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "Expected callbacks were not posted to the supplied context.");

        Assert.That(previewTask.IsCompleted, Is.True);

        Action waitForPreview = () =>
        {
            previewTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForPreview,
            Throws.TypeOf<InvalidOperationException>());

        // The callback context queues notifications, so the event handler must
        // not have executed until the test explicitly processes the queue.
        Assert.That(operationFailedCount, Is.EqualTo(0));

        callbackContext.RunAll();

        Assert.That(operationFailedCount, Is.EqualTo(1));

        Assert.That(
            reportedOperationName,
            Is.EqualTo("Preview"));

        Assert.That(
            reportedException,
            Is.SameAs(expectedException));

        Assert.That(
            eventThreadIds,
            Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Failed));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void PreviewAsync_WhenOperationObservesCancellation_CompletesAsAborted()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            BlockPreview = true,
            ThrowWhenCancellationRequested = true,
            PreviewResult = "<p>This result should not be returned</p>"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ManualResetEventSlim abortedRaised =
            new ManualResetEventSlim(false);

        editor.Aborted +=
            delegate (object sender, EventArgs e)
            {
                abortedRaised.Set();
            };

        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text being previewed");

        Assert.That(
            operations.PreviewStarted.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "The preview operation did not start within the test timeout.");

        Assert.That(editor.IsActive, Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Working));

        Assert.That(editor.CancelCurrentOperation(), Is.True);

        operations.AllowPreviewToComplete.Set();

        Action waitForPreview = () =>
        {
            previewTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForPreview,
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(
            abortedRaised.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "Aborted was not raised within the test timeout.");

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Aborted));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void PreviewAsync_WhenUnexpectedCancellationOccurs_SetsFailedState(
    bool useTaskCanceledException)
    {
        Exception expectedException = useTaskCanceledException
            ? new TaskCanceledException("Controlled HTTP timeout.")
            : new OperationCanceledException("Unexpected cancellation.");

        FakeApiEditModernOperations operations = new()
        {
            PreviewExceptionFactory = _ => expectedException
        };

        RecordingSynchronizationContext callbackContext = new();

        AsyncApiEditModern editor = CreateEditor(
            operations,
            callbackContext);

        int abortedCount = 0;
        int operationFailedCount = 0;
        string reportedOperationName = null;
        Exception reportedException = null;

        editor.Aborted += (_, _) => abortedCount++;

        editor.OperationFailed += (_, e) =>
        {
            operationFailedCount++;
            reportedOperationName = e.OperationName;
            reportedException = e.Exception;
        };

        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text that triggers unexpected cancellation");

        // Wait for both state changes and the terminal notification.
        Assert.That(
            callbackContext.WaitForPostCount(
                3,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "Expected completion callbacks were not posted.");

        Assert.That(previewTask.IsCompleted, Is.True);
        Assert.That(previewTask.IsFaulted, Is.True);
        Assert.That(previewTask.IsCanceled, Is.False);

        Action waitForPreview = () =>
        {
            previewTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForPreview,
            Throws.TypeOf(expectedException.GetType()));

        callbackContext.RunAll();

        Assert.That(abortedCount, Is.Zero);
        Assert.That(operationFailedCount, Is.EqualTo(1));
        Assert.That(reportedOperationName, Is.EqualTo("Preview"));
        Assert.That(reportedException, Is.SameAs(expectedException));

        Assert.That(operations.PreviewCallCount, Is.EqualTo(1));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Failed));

        Assert.That(editor.IsActive, Is.False);

        // Verify that the editor can perform another operation
        // without requiring a reset after the failure.
        operations.PreviewExceptionFactory = null;
        operations.PreviewResult = "<p>Recovered preview</p>";

        Task<string> recoveryTask = editor.PreviewAsync(
            "Sandbox",
            "Text for recovery testing");

        Assert.That(
            recoveryTask.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "The recovery operation did not complete.");

        Assert.That(
            recoveryTask.GetAwaiter().GetResult(),
            Is.EqualTo("<p>Recovered preview</p>"));

        Assert.That(
            callbackContext.WaitForPostCount(
                5,
                TimeSpan.FromSeconds(5)),
            Is.True);

        callbackContext.RunAll();

        Assert.That(operations.PreviewCallCount, Is.EqualTo(2));
        Assert.That(abortedCount, Is.Zero);
        Assert.That(operationFailedCount, Is.EqualTo(1));
        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    [Test]
    public void PreviewAsync_AfterRequestedCancellation_AllowsAnotherOperation()
    {
        FakeApiEditModernOperations operations = new()
        {
            BlockPreview = true,
            ThrowWhenCancellationRequested = true,
            PreviewResult = "<p>Recovered preview</p>"
        };

        RecordingSynchronizationContext callbackContext = new();

        AsyncApiEditModern editor = CreateEditor(
            operations,
            callbackContext);

        int abortedCount = 0;
        int operationFailedCount = 0;

        editor.Aborted += (_, _) => abortedCount++;
        editor.OperationFailed += (_, _) => operationFailedCount++;

        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text being previewed");

        try
        {
            Assert.That(
                operations.PreviewStarted.Wait(
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "The preview operation did not start.");

            Assert.That(editor.IsActive, Is.True);
            Assert.That(editor.CancelCurrentOperation(), Is.True);
        }
        finally
        {
            operations.AllowPreviewToComplete.Set();
        }

        Assert.That(
            callbackContext.WaitForPostCount(
                3,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "Cancellation callbacks were not posted.");

        Assert.That(previewTask.IsCanceled, Is.True);
        Assert.That(previewTask.IsFaulted, Is.False);

        Action waitForPreview = () =>
        {
            previewTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForPreview,
            Throws.InstanceOf<OperationCanceledException>());

        callbackContext.RunAll();

        Assert.That(abortedCount, Is.EqualTo(1));
        Assert.That(operationFailedCount, Is.Zero);
        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Aborted));

        // Start another operation using the same editor.
        // The previous cancellation must not affect the new token.
        operations.BlockPreview = false;

        Task<string> recoveryTask = editor.PreviewAsync(
            "Sandbox",
            "Text for recovery testing");

        Assert.That(
            recoveryTask.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "The recovery operation did not complete.");

        Assert.That(
            recoveryTask.GetAwaiter().GetResult(),
            Is.EqualTo("<p>Recovered preview</p>"));

        Assert.That(
            callbackContext.WaitForPostCount(
                5,
                TimeSpan.FromSeconds(5)),
            Is.True);

        callbackContext.RunAll();

        Assert.That(
            operations.PreviewCancellationToken.IsCancellationRequested,
            Is.False);

        Assert.That(operations.PreviewCallCount, Is.EqualTo(2));
        Assert.That(abortedCount, Is.EqualTo(1));
        Assert.That(operationFailedCount, Is.Zero);
        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    [TestCase("")]
    [TestCase("ExampleDomain")]
    public void LoginAsync_ForwardsAuthenticationArguments(
    string loginDomain)
    {
        FakeApiEditModernOperations operations = new()
        {
            LoginHandler = (_, _, _, _, _) => { }
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.LoginAsync(
            "TestUser",
            "TestPassword",
            loginDomain,
            CancellationToken.None)
            .GetAwaiter()
            .GetResult();

        Assert.That(operations.LoginCallCount, Is.EqualTo(1));

        Assert.That(
            operations.LoginUsername,
            Is.EqualTo("TestUser"));

        Assert.That(
            operations.LoginPassword,
            Is.EqualTo("TestPassword"));

        Assert.That(
            operations.LoginDomain,
            Is.EqualTo(loginDomain));

        Assert.That(
            operations.LoginEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.LoginCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LoginAsync_WithoutDomain_UsesEmptyDomain(
    bool supplyCancellationToken)
    {
        FakeApiEditModernOperations operations = new()
        {
            LoginHandler = (_, _, _, _, _) => { }
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        Task loginTask = supplyCancellationToken
            ? editor.LoginAsync(
                "TestUser",
                "TestPassword",
                CancellationToken.None)
            : editor.LoginAsync(
                "TestUser",
                "TestPassword");

        loginTask.GetAwaiter().GetResult();

        Assert.That(operations.LoginCallCount, Is.EqualTo(1));
        Assert.That(operations.LoginDomain, Is.Empty);
        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    [Test]
    public void LoginAsync_WhenOperationFails_PropagatesException()
    {
        InvalidOperationException expectedException =
            new("Controlled login failure.");

        FakeApiEditModernOperations operations = new()
        {
            LoginHandler = (_, _, _, _, _) =>
                throw expectedException
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        Task loginTask = editor.LoginAsync(
            "TestUser",
            "TestPassword",
            "ExampleDomain",
            CancellationToken.None);

        Action waitForLogin = () =>
        {
            loginTask.GetAwaiter().GetResult();
        };

        Exception actualException =
            Assert.Throws<InvalidOperationException>(
                () => waitForLogin());

        Assert.That(
            actualException,
            Is.SameAs(expectedException));

        Assert.That(operations.LoginCallCount, Is.EqualTo(1));
        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Failed));
    }

    [Test]
    public void LoginAsync_WhenTokenIsAlreadyCanceled_DoesNotInvokeLogin()
    {
        FakeApiEditModernOperations operations = new()
        {
            LoginHandler = (_, _, _, _, _) => { }
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Task loginTask = editor.LoginAsync(
            "TestUser",
            "TestPassword",
            "ExampleDomain",
            cancellation.Token);

        Assert.That(loginTask.IsCanceled, Is.True);
        Assert.That(operations.LoginCallCount, Is.Zero);
        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    [Test]
    public void ActiveLogin_RejectsConcurrentOperationsAndSupportsCancellation()
    {
        using ManualResetEventSlim loginStarted = new(false);
        using ManualResetEventSlim allowLoginToComplete = new(false);
        using CancellationTokenSource cancellation = new();

        FakeApiEditModernOperations operations = new()
        {
            LoginHandler = (_, _, _, _, token) =>
            {
                loginStarted.Set();

                if (!allowLoginToComplete.Wait(
                    TimeSpan.FromSeconds(10)))
                {
                    throw new TimeoutException(
                        "The test did not release the login operation.");
                }

                token.ThrowIfCancellationRequested();
            }
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        Task loginTask = editor.LoginAsync(
            "TestUser",
            "TestPassword",
            "ExampleDomain",
            cancellation.Token);

        try
        {
            Assert.That(
                loginStarted.Wait(TimeSpan.FromSeconds(5)),
                Is.True,
                "The login operation did not start.");

            Assert.That(editor.IsActive, Is.True);

            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Working));

            Action startSecondOperation = () =>
            {
                editor.LoginAsync(
                    "OtherUser",
                    "OtherPassword");
            };

            Assert.That(
                startSecondOperation,
                Throws.TypeOf<InvocationException>());

            cancellation.Cancel();

            Assert.That(
                operations.LoginCancellationToken
                    .IsCancellationRequested,
                Is.True);
        }
        finally
        {
            allowLoginToComplete.Set();
        }

        Action waitForLogin = () =>
        {
            loginTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForLogin,
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That(loginTask.IsCanceled, Is.True);
        Assert.That(operations.LoginCallCount, Is.EqualTo(1));
        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Aborted));
    }

    [Test]
    public void WatchAsync_CallsInjectedOperationsAdapter()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.WatchAsync("Sandbox").GetAwaiter().GetResult();

        Assert.That(operations.WatchCallCount, Is.EqualTo(1));
        Assert.That(operations.WatchTitle, Is.EqualTo("Sandbox"));

        Assert.That(
            operations.WatchEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.WatchCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void UnwatchAsync_CallsInjectedOperationsAdapter()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.UnwatchAsync("Sandbox").GetAwaiter().GetResult();

        Assert.That(operations.UnwatchCallCount, Is.EqualTo(1));
        Assert.That(operations.UnwatchTitle, Is.EqualTo("Sandbox"));

        Assert.That(
            operations.UnwatchEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.UnwatchCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void HttpGetAsync_ReturnsResultFromInjectedOperations()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            HttpGetResult = "Controlled HTTP result"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        string result = editor.HttpGetAsync(
            "https://example.invalid/w/api.php?action=query")
            .GetAwaiter()
            .GetResult();

        Assert.That(result, Is.EqualTo("Controlled HTTP result"));
        Assert.That(operations.HttpGetCallCount, Is.EqualTo(1));

        Assert.That(
            operations.HttpGetUrl,
            Is.EqualTo("https://example.invalid/w/api.php?action=query"));

        Assert.That(
            operations.HttpGetEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.HttpGetCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void QueryApiAsync_ReturnsResultFromInjectedOperations()
    {
        const string queryParameters =
            "action=query&titles=Sandbox";

        const string expectedResult =
            "<api><query /></api>";

        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            QueryApiResult = expectedResult
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        string result = editor.QueryApiAsync(queryParameters)
            .GetAwaiter()
            .GetResult();

        Assert.That(result, Is.EqualTo(expectedResult));

        Assert.That(
            operations.QueryApiCallCount,
            Is.EqualTo(1));

        Assert.That(
            operations.QueryApiParameters,
            Is.EqualTo(queryParameters));

        Assert.That(
            operations.QueryApiEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.QueryApiCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void QueryApiJsonAsync_ReturnsResultFromInjectedOperations()
    {
        const string queryParameters =
            "action=query&titles=Sandbox";

        const string expectedResult =
            "{\"query\":{\"pages\":[]}}";

        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            QueryApiJsonResult = expectedResult
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        string result = editor.QueryApiJsonAsync(queryParameters)
            .GetAwaiter()
            .GetResult();

        Assert.That(result, Is.EqualTo(expectedResult));

        Assert.That(
            operations.QueryApiJsonCallCount,
            Is.EqualTo(1));

        Assert.That(
            operations.QueryApiJsonParameters,
            Is.EqualTo(queryParameters));

        Assert.That(
            operations.QueryApiJsonEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.QueryApiJsonCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void QueryApiAsync_WhenTokenIsAlreadyCanceled_DoesNotInvokeOperation(
    bool useJson)
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            QueryApiResult = "<api />",
            QueryApiJsonResult = "{}"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Task<string> queryTask = useJson
            ? editor.QueryApiJsonAsync(
                "action=query", cancellation.Token)
            : editor.QueryApiAsync(
                "action=query", cancellation.Token);

        Assert.That(queryTask.IsCanceled, Is.True);

        Assert.That(operations.QueryApiCallCount, Is.Zero);
        Assert.That(operations.QueryApiJsonCallCount, Is.Zero);

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void QueryApiAsync_WhenOperationFails_SetsFailedState(
    bool useJson)
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        Task<string> queryTask = useJson
            ? editor.QueryApiJsonAsync("action=query")
            : editor.QueryApiAsync("action=query");

        Action waitForQuery = () =>
        {
            queryTask.GetAwaiter().GetResult();
        };

        Assert.That(
            waitForQuery,
            Throws.TypeOf<NotSupportedException>());

        Assert.That(
            operations.QueryApiCallCount,
            Is.EqualTo(useJson ? 0 : 1));

        Assert.That(
            operations.QueryApiJsonCallCount,
            Is.EqualTo(useJson ? 1 : 0));

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Failed));

        Assert.That(editor.IsActive, Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void QueryApiAsync_WhenParametersAreInvalid_RejectsRequest(
    bool useJson)
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        foreach (string queryParameters in new string[]
        {
        null,
        string.Empty,
        "   "
        })
        {
            Action startQuery = () =>
            {
                if (useJson)
                    editor.QueryApiJsonAsync(queryParameters);
                else
                    editor.QueryApiAsync(queryParameters);
            };

            Assert.That(
                startQuery,
                Throws.InstanceOf<ArgumentException>());
        }

        Assert.That(operations.QueryApiCallCount, Is.Zero);
        Assert.That(operations.QueryApiJsonCallCount, Is.Zero);

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ActivePreview_RejectsConcurrentQueryOperation(
    bool useJson)
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            BlockPreview = true,
            PreviewResult = "<p>Completed preview</p>",
            QueryApiResult = "<api />",
            QueryApiJsonResult = "{}"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        Task<string> runningPreview = editor.PreviewAsync(
            "Sandbox",
            "Text being previewed");

        try
        {
            Assert.That(
                operations.PreviewStarted.Wait(
                    TimeSpan.FromSeconds(5)),
                Is.True,
                "The preview operation did not start.");

            Assert.That(editor.IsActive, Is.True);

            Action startQuery = () =>
            {
                if (useJson)
                    editor.QueryApiJsonAsync("action=query");
                else
                    editor.QueryApiAsync("action=query");
            };

            Assert.That(
                startQuery,
                Throws.TypeOf<InvocationException>());

            Assert.That(operations.QueryApiCallCount, Is.Zero);
            Assert.That(operations.QueryApiJsonCallCount, Is.Zero);
        }
        finally
        {
            operations.AllowPreviewToComplete.Set();
        }

        Assert.That(
            runningPreview.Wait(TimeSpan.FromSeconds(5)),
            Is.True,
            "The preview operation did not complete.");

        Assert.That(
            runningPreview.GetAwaiter().GetResult(),
            Is.EqualTo("<p>Completed preview</p>"));

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));
    }

    [Test]
    public void ExpandTemplatesAsync_ReturnsResultFromInjectedOperations()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations
        {
            ExpandTemplatesResult = "Expanded template text"
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        string result = editor.ExpandTemplatesAsync(
            "Sandbox",
            "{{Test template}}")
            .GetAwaiter()
            .GetResult();

        Assert.That(result, Is.EqualTo("Expanded template text"));
        Assert.That(operations.ExpandTemplatesCallCount, Is.EqualTo(1));

        Assert.That(
            operations.ExpandTemplatesTitle,
            Is.EqualTo("Sandbox"));

        Assert.That(
            operations.ExpandTemplatesText,
            Is.EqualTo("{{Test template}}"));

        Assert.That(
            operations.ExpandTemplatesEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.ExpandTemplatesCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void RollbackAsync_CallsInjectedOperationsAdapter()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.RollbackAsync(
            "Sandbox",
            "ExampleUser")
            .GetAwaiter()
            .GetResult();

        Assert.That(operations.RollbackCallCount, Is.EqualTo(1));

        Assert.That(
            operations.RollbackTitle,
            Is.EqualTo("Sandbox"));

        Assert.That(
            operations.RollbackUser,
            Is.EqualTo("ExampleUser"));

        Assert.That(
            operations.RollbackEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.RollbackCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void MoveAsync_CallsInjectedOperationsAdapter()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.MoveAsync(
            "Sandbox",
            "Sandbox moved",
            "Testing modern move wrapper",
            false,
            true,
            true,
            CancellationToken.None)
            .GetAwaiter()
            .GetResult();

        Assert.That(operations.MoveCallCount, Is.EqualTo(1));

        Assert.That(
            operations.MoveTitle,
            Is.EqualTo("Sandbox"));

        Assert.That(
            operations.MoveNewTitle,
            Is.EqualTo("Sandbox moved"));

        Assert.That(
            operations.MoveReason,
            Is.EqualTo("Testing modern move wrapper"));

        Assert.That(operations.MoveTalk, Is.False);
        Assert.That(operations.MoveNoRedirect, Is.True);
        Assert.That(operations.MoveWatch, Is.True);

        Assert.That(
            operations.MoveEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.MoveCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void MoveAsync_ConvenienceOverload_UsesLegacyDefaults()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.MoveAsync(
            "Sandbox",
            "Sandbox moved",
            "Testing default move wrapper")
            .GetAwaiter()
            .GetResult();

        Assert.That(operations.MoveCallCount, Is.EqualTo(1));

        Assert.That(
            operations.MoveTitle,
            Is.EqualTo("Sandbox"));

        Assert.That(
            operations.MoveNewTitle,
            Is.EqualTo("Sandbox moved"));

        Assert.That(
            operations.MoveReason,
            Is.EqualTo("Testing default move wrapper"));

        Assert.That(operations.MoveTalk, Is.True);
        Assert.That(operations.MoveNoRedirect, Is.False);
        Assert.That(operations.MoveWatch, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void DeleteAsync_CallsInjectedOperationsAdapter()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.DeleteAsync(
            "Sandbox",
            "Testing modern delete wrapper",
            true,
            CancellationToken.None)
            .GetAwaiter()
            .GetResult();

        Assert.That(operations.DeleteCallCount, Is.EqualTo(1));

        Assert.That(
            operations.DeleteTitle,
            Is.EqualTo("Sandbox"));

        Assert.That(
            operations.DeleteReason,
            Is.EqualTo("Testing modern delete wrapper"));

        Assert.That(operations.DeleteWatch, Is.True);

        Assert.That(
            operations.DeleteEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.DeleteCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void DeleteAsync_ConvenienceOverload_UsesLegacyDefaults()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.DeleteAsync(
            "Sandbox",
            "Testing default delete wrapper")
            .GetAwaiter()
            .GetResult();

        Assert.That(operations.DeleteCallCount, Is.EqualTo(1));

        Assert.That(
            operations.DeleteTitle,
            Is.EqualTo("Sandbox"));

        Assert.That(
            operations.DeleteReason,
            Is.EqualTo("Testing default delete wrapper"));

        Assert.That(operations.DeleteWatch, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void ProtectAsync_CallsInjectedOperationsAdapter()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.ProtectAsync(
            "Sandbox",
            "Testing modern protect wrapper",
            "infinite",
            "sysop",
            "autoconfirmed",
            true,
            true,
            CancellationToken.None)
            .GetAwaiter()
            .GetResult();

        Assert.That(operations.ProtectCallCount, Is.EqualTo(1));

        Assert.That(
            operations.ProtectTitle,
            Is.EqualTo("Sandbox"));

        Assert.That(
            operations.ProtectReason,
            Is.EqualTo("Testing modern protect wrapper"));

        Assert.That(
            operations.ProtectExpiry,
            Is.EqualTo("infinite"));

        Assert.That(
            operations.ProtectEdit,
            Is.EqualTo("sysop"));

        Assert.That(
            operations.ProtectMove,
            Is.EqualTo("autoconfirmed"));

        Assert.That(operations.ProtectCascade, Is.True);
        Assert.That(operations.ProtectWatch, Is.True);

        Assert.That(
            operations.ProtectEditor,
            Is.SameAs(editor.SynchronousEditor));

        Assert.That(
            operations.ProtectCancellationToken.CanBeCanceled,
            Is.True);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    [Test]
    public void ProtectAsync_ConvenienceOverload_UsesLegacyDefaults()
    {
        FakeApiEditModernOperations operations = new FakeApiEditModernOperations();

        AsyncApiEditModern editor = CreateEditor(operations);

        editor.ProtectAsync(
            "Sandbox",
            "Testing default protect wrapper",
            "infinite",
            "sysop",
            "autoconfirmed")
            .GetAwaiter()
            .GetResult();

        Assert.That(operations.ProtectCallCount, Is.EqualTo(1));

        Assert.That(
            operations.ProtectTitle,
            Is.EqualTo("Sandbox"));

        Assert.That(
            operations.ProtectReason,
            Is.EqualTo("Testing default protect wrapper"));

        Assert.That(
            operations.ProtectExpiry,
            Is.EqualTo("infinite"));

        Assert.That(
            operations.ProtectEdit,
            Is.EqualTo("sysop"));

        Assert.That(
            operations.ProtectMove,
            Is.EqualTo("autoconfirmed"));

        Assert.That(operations.ProtectCascade, Is.False);
        Assert.That(operations.ProtectWatch, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Ready));

        Assert.That(editor.IsActive, Is.False);
    }

    /// <summary>
    /// Creates an AsyncApiEditModern instance whose operations are handled
    /// entirely by the supplied fake. The ApiEdit instance is required by
    /// the production class, but this test never lets the fake call it.
    /// </summary>
    private static AsyncApiEditModern CreateEditor(
        IAsyncApiEditModernOperations operations)
    {
        return CreateEditor(operations, null);
    }

    private static AsyncApiEditModern CreateEditor(
        IAsyncApiEditModernOperations operations,
        SynchronizationContext callbackContext)
    {
        return new AsyncApiEditModern(
            new ApiEdit("https://example.invalid/w/"),
            callbackContext,
            operations);
    }

    /// <summary>
    /// Test synchronization context that queues posted callbacks until a test
    /// explicitly runs them. This lets tests verify that AsyncApiEditModern uses
    /// SynchronizationContext.Post rather than invoking event handlers directly.
    /// </summary>
    private sealed class RecordingSynchronizationContext
        : SynchronizationContext
    {
        private readonly object SyncRoot = new object();

        private readonly Queue<PostedCallback> PostedCallbacks =
            new Queue<PostedCallback>();

        private int PostCount;

        public override void Post(
            SendOrPostCallback callback,
            object state)
        {
            if (callback == null)
                throw new ArgumentNullException("callback");

            lock (SyncRoot)
            {
                PostedCallbacks.Enqueue(
                    new PostedCallback(callback, state));

                PostCount++;

                Monitor.PulseAll(SyncRoot);
            }
        }

        /// <summary>
        /// Waits until at least the requested number of callbacks have been
        /// queued through Post(...).
        /// </summary>
        public bool WaitForPostCount(
            int expectedPostCount,
            TimeSpan timeout)
        {
            DateTime deadline = DateTime.UtcNow.Add(timeout);

            lock (SyncRoot)
            {
                while (PostCount < expectedPostCount)
                {
                    TimeSpan remaining = deadline - DateTime.UtcNow;

                    if (remaining <= TimeSpan.Zero)
                        return false;

                    Monitor.Wait(SyncRoot, remaining);
                }

                return true;
            }
        }

        /// <summary>
        /// Executes all callbacks that have been posted so far.
        /// </summary>
        public void RunAll()
        {
            while (true)
            {
                PostedCallback postedCallback;

                lock (SyncRoot)
                {
                    if (PostedCallbacks.Count == 0)
                        return;

                    postedCallback = PostedCallbacks.Dequeue();
                }

                postedCallback.Callback(postedCallback.State);
            }
        }

        private sealed class PostedCallback
        {
            public PostedCallback(
                SendOrPostCallback callback,
                object state)
            {
                Callback = callback;
                State = state;
            }

            public SendOrPostCallback Callback { get; private set; }

            public object State { get; private set; }
        }
    }


    [Test]
    public void SaveAsync_WhenCaptchaRequired_PreservesExceptionAndChallenge()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["mime"] = "application/javascript",
                ["key"] = "example-site-key",
                ["error"] = "missing-token"
            });

        FakeApiEditModernOperations operations = new();

        RecordingSynchronizationContext callbackContext = new();

        AsyncApiEditModern editor = CreateEditor(
            operations,
            callbackContext);

        CaptchaException expectedException = new(
            editor.SynchronousEditor,
            challenge);

        operations.SaveExceptionFactory = _ => expectedException;

        const string pageText = "Controlled article text";
        const string summary = "Controlled edit summary";

        WatchOptions watch = default;

        Task<SaveInfo> saveTask = editor.SaveAsync(
            pageText,
            summary,
            true,
            watch,
            "wikitext",
            CancellationToken.None);

        Assert.That(
            callbackContext.WaitForPostCount(
                3,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "Expected save failure callbacks were not posted.");

        CaptchaException actualException =
            Assert.Throws<CaptchaException>(() =>
            {
                saveTask.GetAwaiter().GetResult();
            });

        callbackContext.RunAll();

        Assert.Multiple(() =>
        {
            Assert.That(actualException,
                Is.SameAs(expectedException));

            Assert.That(actualException.HasChallenge,
                Is.True);

            Assert.That(actualException.Challenge,
                Is.SameAs(challenge));

            Assert.That(actualException.Challenge.Type,
                Is.EqualTo("hcaptcha"));

            Assert.That(actualException.Challenge.GetParameter("key"),
                Is.EqualTo("example-site-key"));

            Assert.That(actualException.Challenge.Error,
                Is.EqualTo("missing-token"));

            Assert.That(operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(operations.SaveEditor,
                Is.SameAs(editor.SynchronousEditor));

            Assert.That(operations.SavePageText,
                Is.EqualTo(pageText));

            Assert.That(operations.SaveSummary,
                Is.EqualTo(summary));

            Assert.That(operations.SaveMinor,
                Is.True);

            Assert.That(operations.SaveWatch,
                Is.EqualTo(watch));

            Assert.That(operations.SaveContentModel,
                Is.EqualTo("wikitext"));

            Assert.That(operations.SaveCaptchaResponse,
                Is.Null);

            Assert.That(operations.SaveCancellationToken.CanBeCanceled,
                Is.True);

            Assert.That(saveTask.IsFaulted,
                Is.True);

            Assert.That(saveTask.IsCanceled,
                Is.False);

            Assert.That(editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Failed));

            Assert.That(editor.IsActive,
                Is.False);
        });
    }


    [Test]
    public void SaveAsync_WhenCaptchaRequired_RaisesOperationFailedWithoutAborted()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "image",
                ["id"] = "12345",
                ["url"] = "/captcha/example.png"
            });

        FakeApiEditModernOperations operations = new();

        RecordingSynchronizationContext callbackContext = new();

        AsyncApiEditModern editor = CreateEditor(
            operations,
            callbackContext);

        CaptchaException expectedException = new(
            editor.SynchronousEditor,
            challenge);

        operations.SaveExceptionFactory = _ => expectedException;

        int operationFailedCount = 0;
        int abortedCount = 0;
        int loggedOffCount = 0;
        int maxlagCount = 0;

        string reportedOperationName = null;
        Exception reportedException = null;

        editor.OperationFailed += (_, e) =>
        {
            operationFailedCount++;
            reportedOperationName = e.OperationName;
            reportedException = e.Exception;
        };

        editor.Aborted += (_, _) => abortedCount++;
        editor.LoggedOff += (_, _) => loggedOffCount++;
        editor.MaxlagExceeded += (_, _) => maxlagCount++;

        Task<SaveInfo> saveTask = editor.SaveAsync(
            "Controlled article text",
            "Controlled edit summary",
            false,
            default);

        Assert.That(
            callbackContext.WaitForPostCount(
                3,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "Expected CAPTCHA failure callbacks were not posted.");

        Assert.Throws<CaptchaException>(() =>
        {
            saveTask.GetAwaiter().GetResult();
        });

        // Notifications should remain queued until the
        // supplied synchronization context processes them.
        Assert.That(operationFailedCount, Is.Zero);

        callbackContext.RunAll();

        Assert.Multiple(() =>
        {
            Assert.That(operationFailedCount,
                Is.EqualTo(1));

            Assert.That(reportedOperationName,
                Is.EqualTo("Save"));

            Assert.That(reportedException,
                Is.SameAs(expectedException));

            Assert.That(abortedCount, Is.Zero);
            Assert.That(loggedOffCount, Is.Zero);
            Assert.That(maxlagCount, Is.Zero);

            Assert.That(operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(operations.SaveCaptchaResponse,
                Is.Null);

            Assert.That(operations.SaveContentModel,
                Is.EqualTo("wikitext"));

            Assert.That(editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Failed));

            Assert.That(editor.IsActive,
                Is.False);
        });
    }


    [Test]
    public void SaveAsync_AfterCaptchaRequired_AllowsAnotherOperation()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "hcaptcha",
                ["error"] = "missing-token"
            });

        FakeApiEditModernOperations operations = new()
        {
            PreviewResult = "<p>Recovered preview</p>"
        };

        RecordingSynchronizationContext callbackContext = new();

        AsyncApiEditModern editor = CreateEditor(
            operations,
            callbackContext);

        CaptchaException expectedException = new(
            editor.SynchronousEditor,
            challenge);

        operations.SaveExceptionFactory = _ => expectedException;

        int operationFailedCount = 0;
        int abortedCount = 0;

        editor.OperationFailed += (_, _) =>
            operationFailedCount++;

        editor.Aborted += (_, _) =>
            abortedCount++;

        Task<SaveInfo> saveTask = editor.SaveAsync(
            "Controlled article text",
            "Controlled edit summary",
            false,
            default);

        Assert.That(
            callbackContext.WaitForPostCount(
                3,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "Expected CAPTCHA failure callbacks were not posted.");

        Assert.Throws<CaptchaException>(() =>
        {
            saveTask.GetAwaiter().GetResult();
        });

        callbackContext.RunAll();

        Assert.That(editor.IsActive, Is.False);

        Assert.That(
            editor.State,
            Is.EqualTo(AsyncApiEditModern.EditState.Failed));

        Assert.That(operations.SaveCallCount, Is.EqualTo(1));

        // Verify that another operation can begin without
        // resetting the editor after the CAPTCHA failure.
        Task<string> previewTask = editor.PreviewAsync(
            "Sandbox",
            "Text for recovery testing");

        Assert.That(
            callbackContext.WaitForPostCount(
                5,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "Expected recovery callbacks were not posted.");

        string result = previewTask.GetAwaiter().GetResult();

        callbackContext.RunAll();

        Assert.Multiple(() =>
        {
            Assert.That(result,
                Is.EqualTo("<p>Recovered preview</p>"));

            Assert.That(operations.PreviewCallCount,
                Is.EqualTo(1));

            Assert.That(operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(operations.ResetCallCount,
                Is.Zero);

            Assert.That(operationFailedCount,
                Is.EqualTo(1));

            Assert.That(abortedCount,
                Is.Zero);

            Assert.That(editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Ready));

            Assert.That(editor.IsActive,
                Is.False);
        });
    }

    [Test]
    public void SaveAsync_WithCaptchaResponse_ForwardsResponseAndEditParameters()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "example-challenge-id"
            });

        CaptchaResponse response = new(
            challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = "example-challenge-id",
                ["captchaword"] = "Example answer"
            });

        InvalidOperationException expectedException =
            new("Controlled save failure.");

        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = _ => expectedException
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        const string pageText = "Controlled article text";
        const string summary = "Controlled edit summary";
        const string contentModel = "wikitext";

        WatchOptions watch = WatchOptions.NoChange;

        Task<SaveInfo> saveTask = editor.SaveAsync(
            pageText,
            summary,
            true,
            watch,
            contentModel,
            response,
            CancellationToken.None);

        InvalidOperationException actualException =
            Assert.Throws<InvalidOperationException>(() =>
            {
                saveTask.GetAwaiter().GetResult();
            });

        Assert.Multiple(() =>
        {
            Assert.That(actualException,
                Is.SameAs(expectedException));

            Assert.That(operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(operations.SaveEditor,
                Is.SameAs(editor.SynchronousEditor));

            Assert.That(operations.SaveCaptchaResponse,
                Is.SameAs(response));

            Assert.That(operations.SavePageText,
                Is.EqualTo(pageText));

            Assert.That(operations.SaveSummary,
                Is.EqualTo(summary));

            Assert.That(operations.SaveMinor,
                Is.True);

            Assert.That(operations.SaveWatch,
                Is.EqualTo(watch));

            Assert.That(operations.SaveContentModel,
                Is.EqualTo(contentModel));

            Assert.That(operations.SaveCancellationToken.CanBeCanceled,
                Is.True);

            Assert.That(response.Parameters["captchaid"],
                Is.EqualTo("example-challenge-id"));

            Assert.That(response.Parameters["captchaword"],
                Is.EqualTo("Example answer"));

            Assert.That(editor.IsActive,
                Is.False);
        });
    }

    [Test]
    public void SaveAsync_WithCaptchaResponse_WhenTokenIsAlreadyCanceled_DoesNotInvokeSave()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "example-challenge-id"
            });

        CaptchaResponse response = new(
            challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = "example-challenge-id",
                ["captchaword"] = "Example answer"
            });

        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = CreateEditor(operations);

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        Task<SaveInfo> saveTask = editor.SaveAsync(
            "Controlled article text",
            "Controlled edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            response,
            cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(saveTask.IsCanceled,
                Is.True);

            Assert.That(operations.SaveCallCount,
                Is.Zero);

            Assert.That(operations.SaveCaptchaResponse,
                Is.Null);

            Assert.That(editor.IsActive,
                Is.False);

            Assert.That(editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Ready));
        });
    }

    [Test]
    public void SaveAsync_WhenCaptchaResponseIsRejected_PreservesReplacementChallenge()
    {
        CaptchaChallenge originalChallenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "original-challenge-id"
            });

        CaptchaResponse response = new(
            originalChallenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = "original-challenge-id",
                ["captchaword"] = "Incorrect answer"
            });

        CaptchaChallenge replacementChallenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "replacement-challenge-id"
            });

        FakeApiEditModernOperations operations = new();

        RecordingSynchronizationContext callbackContext = new();

        AsyncApiEditModern editor = CreateEditor(
            operations,
            callbackContext);

        CaptchaException expectedException = new(
            editor.SynchronousEditor,
            replacementChallenge);

        operations.SaveExceptionFactory = _ => expectedException;

        int operationFailedCount = 0;
        int abortedCount = 0;

        Exception reportedException = null;

        editor.OperationFailed += (_, e) =>
        {
            operationFailedCount++;
            reportedException = e.Exception;
        };

        editor.Aborted += (_, _) => abortedCount++;

        Task<SaveInfo> saveTask = editor.SaveAsync(
            "Controlled article text",
            "Controlled edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            response,
            CancellationToken.None);

        Assert.That(
            callbackContext.WaitForPostCount(
                3,
                TimeSpan.FromSeconds(5)),
            Is.True,
            "Expected CAPTCHA failure callbacks were not posted.");

        CaptchaException actualException =
            Assert.Throws<CaptchaException>(() =>
            {
                saveTask.GetAwaiter().GetResult();
            });

        callbackContext.RunAll();

        Assert.Multiple(() =>
        {
            Assert.That(actualException,
                Is.SameAs(expectedException));

            Assert.That(actualException.Challenge,
                Is.SameAs(replacementChallenge));

            Assert.That(actualException.Challenge.Id,
                Is.EqualTo("replacement-challenge-id"));

            Assert.That(actualException.Challenge,
                Is.Not.SameAs(originalChallenge));

            Assert.That(response.Challenge,
                Is.SameAs(originalChallenge));

            Assert.That(operations.SaveCaptchaResponse,
                Is.SameAs(response));

            Assert.That(operations.SaveCallCount,
                Is.EqualTo(1));

            Assert.That(operations.ResetCallCount,
                Is.Zero);

            Assert.That(operationFailedCount,
                Is.EqualTo(1));

            Assert.That(reportedException,
                Is.SameAs(expectedException));

            Assert.That(abortedCount,
                Is.Zero);

            Assert.That(saveTask.IsFaulted,
                Is.True);

            Assert.That(saveTask.IsCanceled,
                Is.False);

            Assert.That(editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Failed));

            Assert.That(editor.IsActive,
                Is.False);
        });
    }

    [Test]
    public void SaveAsync_AfterCaptchaResponse_OrdinarySaveDoesNotReuseResponse()
    {
        CaptchaChallenge challenge = new(
            new Dictionary<string, string>
            {
                ["type"] = "question",
                ["id"] = "example-challenge-id"
            });

        CaptchaResponse response = new(
            challenge,
            new Dictionary<string, string>
            {
                ["captchaid"] = "example-challenge-id",
                ["captchaword"] = "Example answer"
            });

        FakeApiEditModernOperations operations = new()
        {
            SaveExceptionFactory = _ =>
                new InvalidOperationException(
                    "Controlled save failure.")
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        Task<SaveInfo> verificationTask = editor.SaveAsync(
            "First article text",
            "First edit summary",
            false,
            WatchOptions.NoChange,
            "wikitext",
            response,
            CancellationToken.None);

        Assert.Throws<InvalidOperationException>(() =>
        {
            verificationTask.GetAwaiter().GetResult();
        });

        Assert.That(operations.SaveCallCount,
            Is.EqualTo(1));

        Assert.That(operations.SaveCaptchaResponse,
            Is.SameAs(response));

        Assert.That(editor.IsActive,
            Is.False);

        Task<SaveInfo> ordinarySaveTask = editor.SaveAsync(
            "Second article text",
            "Second edit summary",
            false,
            WatchOptions.NoChange);

        Assert.Throws<InvalidOperationException>(() =>
        {
            ordinarySaveTask.GetAwaiter().GetResult();
        });

        Assert.Multiple(() =>
        {
            Assert.That(operations.SaveCallCount,
                Is.EqualTo(2));

            Assert.That(operations.SaveCaptchaResponse,
                Is.Null);

            Assert.That(operations.SavePageText,
                Is.EqualTo("Second article text"));

            Assert.That(operations.SaveSummary,
                Is.EqualTo("Second edit summary"));

            Assert.That(operations.ResetCallCount,
                Is.Zero);

            Assert.That(editor.IsActive,
                Is.False);
        });
    }

}