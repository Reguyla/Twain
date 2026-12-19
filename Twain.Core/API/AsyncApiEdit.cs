/*
Copyright (C) 2008 Max Semenik

This program is free software; you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation; either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program; if not, write to the Free Software
Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
*/
using System.Threading;
using System.Windows.Forms;
using Twain.Core.API.Capabilities;
using Twain.Core.API.Captcha;

namespace Twain.Core.API;

public delegate void AsyncEventHandler(AsyncApiEdit sender);

public delegate void AsyncOpenEditHandler(AsyncApiEdit sender, PageInfo pageInfo);

public delegate void AsyncSaveEventHandler(AsyncApiEdit sender, SaveInfo saveInfo);

/// <summary>
/// Handles completion of a Save operation with its unique identifier.
/// </summary>
public delegate void AsyncSaveCompletedWithIdEventHandler(
    AsyncApiEdit sender,
    SaveInfo saveInfo,
    long saveOperationId);

public delegate void AsyncStringEventHandler(AsyncApiEdit sender, string result);

public delegate void AsyncExceptionEventHandler(AsyncApiEdit sender, Exception ex);

/// <summary>
/// Handles a failed asynchronous API operation.
/// </summary>
public delegate void AsyncOperationFailedEventHandler(
    AsyncApiEdit sender,
    string operation,
    Exception exception);

/// <summary>
/// Handles a failed Save operation with its operation identifier.
/// </summary>
public delegate void AsyncSaveFailedWithIdEventHandler(
    AsyncApiEdit sender,
    Exception exception,
    long saveOperationId);

public delegate void AsyncMaxlagEventHandler(AsyncApiEdit sender, double maxlag, int retryAfter);

/// <summary>
/// Multithreaded API editor class
/// </summary>
public class AsyncApiEdit
{
    private readonly Control ParentControl;
    private readonly AsyncApiEditModern ModernEditor;
    private readonly object ModernSyncRoot = new object();

    private Task ActiveModernOperation;
    private Task ActiveModernCompletion;
    private CancellationTokenSource ActiveModernCancellation;
    private bool InCrossThreadCall;

    /// <summary>
    /// Identifies the current asynchronous operation generation.
    /// Incremented when an operation starts or is invalidated.
    /// </summary>
    private long _operationGeneration;

    /// <summary>
    /// Identifies the most recently started Save operation.
    /// Unlike the general operation generation, this value
    /// is not invalidated by Abort().
    /// </summary>
    private long _saveOperationGeneration;
    public AsyncApiEdit(string url)
        : this(url, null)
    {
    }

    public AsyncApiEdit(string url, Control parentControl)
        : this(new ApiEdit(url), parentControl)
    {
    }

    private AsyncApiEdit(ApiEdit editor, Control parentControl)
        : this(
            editor,
            parentControl,
            new ApiEditModernOperations())
    {
    }

    /// <summary>
    /// Creates an asynchronous API editor using the supplied
    /// operations adapter.
    /// </summary>
    /// <remarks>
    /// Production callers use the existing constructors.
    /// Unit tests can supply a controlled operations adapter
    /// without contacting a live MediaWiki installation.
    /// </remarks>
    /// <param name="editor">
    /// The underlying synchronous API editor.
    /// </param>
    /// <param name="parentControl">
    /// The optional legacy parent control.
    /// </param>
    /// <param name="apiOperations">
    /// The operations adapter used by the modern editor.
    /// </param>
    internal AsyncApiEdit(
        ApiEdit editor,
        Control parentControl,
        IAsyncApiEditModernOperations apiOperations)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(apiOperations);

        SynchronousEditor = editor;
        ParentControl = parentControl;

        ModernEditor = new AsyncApiEditModern(
            editor,
            null,
            apiOperations);

        State = EditState.Ready;
    }

    /// <summary>
    /// Provides access to the underlying ApiEdit
    /// </summary>
    public ApiEdit SynchronousEditor { get; private set; }

    public enum EditState
    {
        /// <summary>
        /// Nothing goes on, last operation completed successfully
        /// </summary>
        Ready,

        /// <summary>
        /// The editor is performing a background operation
        /// </summary>
        Working,

        /// <summary>
        /// Operation aborted
        /// </summary>
        Aborted,

        /// <summary>
        /// Last operation ended unsuccessfully
        /// </summary>
        Failed
    }

    private EditState mState = EditState.Ready;

    /// <summary>
    /// State of the editor
    /// </summary>
    public EditState State
    {
        get { return mState; }
        protected set
        {
            mState = value;
            CallEvent(StateChanged, this);
        }
    }

    /// <summary>
    /// True if we are currently performing an operation
    /// </summary>
    public bool IsActive
    {
        get
        {
            return State == EditState.Working ||
                   IsModernOperationActive ||
                   ModernEditor.IsActive;
        }
    }

    /// <summary>
    /// Gets the task representing the current asynchronous
    /// operation or its legacy completion handling.
    /// </summary>
    /// <returns>
    /// The current operation task, or a completed task when
    /// no asynchronous operation is pending.
    /// </returns>
    /// <remarks>
    /// Legacy completion handling takes precedence over the
    /// underlying modern operation so that existing completion
    /// and failure handling remains intact.
    /// </remarks>
    private Task GetCurrentOperationTask()
    {
        lock (ModernSyncRoot)
        {
            return ActiveModernCompletion
                ?? ActiveModernOperation
                ?? ModernEditor.WaitAsync()
                ?? Task.CompletedTask;
        }
    }

    /// <summary>
    /// Waits synchronously for the current asynchronous
    /// operation to complete.
    /// </summary>
    /// <remarks>
    /// Supports both legacy and directly invoked task-based
    /// operations.
    ///
    /// Windows Forms message processing is retained for
    /// compatibility with existing synchronous UI callers.
    /// New asynchronous callers should use WaitAsync() or
    /// await the original operation task directly.
    /// </remarks>
    public void Wait()
    {
        Task operation = GetCurrentOperationTask();

        if (ParentControl != null &&
            !ParentControl.InvokeRequired)
        {
            while (!operation.IsCompleted)
            {
                Application.DoEvents();
            }
        }
        else
        {
            try
            {
                operation.Wait();
            }
            catch (AggregateException)
            {
                // Preserve the existing non-throwing wait behavior.
                // Operation failures and cancellation are reported
                // through the original operation task or legacy
                // completion and failure events.
            }
        }
    }

    /// <summary>
    /// Asynchronously waits for the current API operation
    /// or its legacy completion handling to finish.
    /// </summary>
    /// <returns>
    /// A task representing completion of the wait.
    /// </returns>
    /// <remarks>
    /// This method does not block the calling thread or
    /// process Windows Forms messages.
    ///
    /// Like Wait(), this method waits for operation completion
    /// without propagating operation failures or cancellation.
    ///
    /// Callers requiring the operation result or exception
    /// should await the original operation task directly.
    ///
    /// The operation is captured when this method is called.
    /// Operations started subsequently are not included.
    /// 
    /// Legacy completion callbacks that have already released
    /// their operation reservation are not included in the wait.
    /// </remarks>
    public async Task WaitAsync()
    {
        Task operation = GetCurrentOperationTask();

        await operation.ConfigureAwait(
            ConfigureAwaitOptions.SuppressThrowing);
    }

    #region Events

    public event AsyncOpenEditHandler OpenComplete;
    public event AsyncSaveEventHandler SaveComplete;

    /// <summary>
    /// Raised when a Save completes, including its operation identifier.
    /// </summary>
    public event AsyncSaveCompletedWithIdEventHandler SaveCompletedWithId;

    public event AsyncStringEventHandler PreviewComplete;

    public event AsyncExceptionEventHandler ExceptionCaught;

    /// <summary>
    /// Raised when an asynchronous API operation fails.
    /// Includes the operation name for operation-specific handling.
    /// </summary>
    public event AsyncOperationFailedEventHandler OperationFailed;

    /// <summary>
    /// Occurs when a Save operation fails, providing the
    /// identifier of the failed Save operation.
    /// </summary>
    public event AsyncSaveFailedWithIdEventHandler? SaveFailedWithId;

    public event AsyncMaxlagEventHandler MaxlagExceeded;
    public event AsyncEventHandler LoggedOff;

    public event AsyncEventHandler StateChanged;

    public event AsyncEventHandler Aborted;

    #endregion

    #region Events internal

    private delegate void OperationEndedInternal(string operation, object result);

    private delegate void OperationFailedInternal(string operation, Exception ex);

    private delegate void ExceptionCaughtInternal(Exception ex);

    protected virtual void OnOperationComplete(string operation, object result)
    {
        switch (operation)
        {
            case "Open":
                if (OpenComplete != null)
                    OpenComplete(this, (PageInfo)result);
                break;
            case "Preview":
                if (PreviewComplete != null) PreviewComplete(this, (string)result);
                break;
        }
    }

    protected virtual void OnOperationFailed(string operation, Exception ex)
    {
        Tools.WriteDebug("ApiEdit", ex.Message);

        CallEvent(OperationFailed, this, operation, ex);

        if (ex is MaxlagException)
        {
            var exm = (MaxlagException)ex;
            if (MaxlagExceeded != null) MaxlagExceeded(this, exm.Maxlag, exm.RetryAfter);
        }
        else if (ex is LoggedOffException)
        {
            if (LoggedOff != null) LoggedOff(this);
        }
        else
            OnExceptionCaught(ex);
    }

    protected virtual void OnExceptionCaught(Exception ex)
    {
        if (ExceptionCaught != null) ExceptionCaught(this, ex);
    }

    #endregion

    #region Death magic invocations

    /// <summary>
    /// Invokes a supplied delegate. If the editor is owned by a control, the
    /// delegate will called from the control's thread, otherwise it will be
    /// called from current thread.
    /// </summary>
    private void CallEvent(Delegate method, params object[] args)
    {
        if (method == null) return;

        if (ParentControl == null)
        {
            method.DynamicInvoke(args);
        }
        else
        {
            InCrossThreadCall = true;
            try
            {
                if (!ParentControl.IsDisposed)
                    ParentControl.Invoke(method, args);
            }
            finally
            {
                InCrossThreadCall = false;
            }
        }
    }

    private bool IsModernOperationActive
    {
        get
        {
            lock (ModernSyncRoot)
            {
                return (ActiveModernOperation != null &&
                        !ActiveModernOperation.IsCompleted) ||
                       (ActiveModernCompletion != null &&
                        !ActiveModernCompletion.IsCompleted);
            }
        }
    }

    /// <summary>
    /// Starts a task-based API operation while synchronizing
    /// operation startup with the legacy asynchronous wrapper.
    /// </summary>
    /// <typeparam name="TResult">
    /// The result returned by the API operation.
    /// </typeparam>
    /// <param name="operationFactory">
    /// Factory used to start the modern API operation.
    /// </param>
    /// <returns>
    /// The task representing the active API operation.
    /// </returns>
    /// <remarks>
    /// The synchronization lock is held only during operation
    /// startup, not while the operation is executing.
    /// </remarks>
    /// <exception cref="InvocationException">
    /// Another asynchronous API operation is already active.
    /// </exception>
    private Task<TResult> StartDirectModernOperation<TResult>(
        Func<Task<TResult>> operationFactory)
    {
        ArgumentNullException.ThrowIfNull(operationFactory);

        lock (ModernSyncRoot)
        {
            if (IsActive)
            {
                throw new InvocationException(
                    "An asynchronous call is already being performed.");
            }

            return operationFactory();
        }
    }

    /// <summary>
    /// Starts a task-based API operation that does not return
    /// a result while synchronizing operation startup with
    /// the legacy asynchronous wrapper.
    /// </summary>
    /// <param name="operationFactory">
    /// Factory used to start the modern API operation.
    /// </param>
    /// <returns>
    /// The task representing the active API operation.
    /// </returns>
    /// <exception cref="InvocationException">
    /// Another asynchronous API operation is already active.
    /// </exception>
    private Task StartDirectModernOperation(
        Func<Task> operationFactory)
    {
        ArgumentNullException.ThrowIfNull(operationFactory);

        lock (ModernSyncRoot)
        {
            if (IsActive)
            {
                throw new InvocationException(
                    "An asynchronous call is already being performed.");
            }

            return operationFactory();
        }
    }

    private delegate Task ModernActionFactory(
        CancellationToken cancellationToken);

    private delegate Task<TResult> ModernOperationFactory<TResult>(
        CancellationToken cancellationToken);

    private void InvokeModernAction(
        string operation,
        ModernActionFactory operationFactory)
    {
        if (operationFactory == null)
            throw new ArgumentNullException("operationFactory");

        InvokeModernFunction<object>(
            operation,
            delegate (CancellationToken cancellationToken)
            {
                Task actionTask = operationFactory(cancellationToken);

                if (actionTask == null)
                    throw new InvalidOperationException(
                        "Modern operation did not return a task.");

                return ConvertModernActionTask(actionTask);
            });
    }

    private static Task<object> ConvertModernActionTask(Task actionTask)
    {
        TaskCompletionSource<object> completion =
            new TaskCompletionSource<object>();

        actionTask.ContinueWith(
            delegate (Task completedTask)
            {
                if (completedTask.IsCanceled)
                {
                    completion.TrySetCanceled();
                    return;
                }

                if (completedTask.IsFaulted)
                {
                    completion.TrySetException(
                        completedTask.Exception.InnerExceptions);

                    return;
                }

                completion.TrySetResult(null);
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        return completion.Task;
    }


    /// <summary>
    /// Starts and coordinates a legacy asynchronous API operation
    /// using the modern task-based editor.
    /// </summary>
    /// <typeparam name="TResult">
    /// The result returned by the API operation.
    /// </typeparam>
    /// <param name="operation">
    /// The name of the API operation.
    /// </param>
    /// <param name="operationFactory">
    /// Factory used to start the modern API operation.
    /// </param>
    /// <returns>
    /// The assigned Save operation identifier, or zero for
    /// non-Save operations or unsuccessful initialization.
    /// </returns>
    private long InvokeModernFunction<TResult>(
        string operation,
        ModernOperationFactory<TResult> operationFactory)
    {
        ArgumentNullException.ThrowIfNull(operationFactory);

        CancellationTokenSource cancellation = new();

        TaskCompletionSource<bool> completion = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var (operationGeneration, saveOperationGeneration) =
            ReserveModernOperation(
                operation,
                cancellation,
                completion.Task);

        Task<TResult> task;

        try
        {
            task = StartModernOperation(
                operationFactory,
                cancellation.Token);
        }
        catch (Exception ex)
        {
            HandleModernStartupFailure(
                operation,
                ex,
                cancellation,
                operationGeneration,
                completion);

            return 0;
        }

        TrackModernOperation(
            task,
            cancellation,
            operationGeneration);

        RegisterModernCompletion(
            operation,
            task,
            cancellation,
            operationGeneration,
            saveOperationGeneration,
            completion);

        return saveOperationGeneration;
    }

    /// <summary>
    /// Reserves the asynchronous editor for a new legacy
    /// API operation.
    /// </summary>
    /// <param name="operation">
    /// The name of the API operation.
    /// </param>
    /// <param name="cancellation">
    /// The cancellation source assigned to the operation.
    /// </param>
    /// <param name="completionTask">
    /// The task representing legacy completion handling.
    /// </param>
    /// <returns>
    /// The assigned operation generation and Save operation
    /// generation identifiers.
    /// </returns>
    /// <exception cref="InvocationException">
    /// Another asynchronous API operation is already active.
    /// </exception>
    /// <remarks>
    /// Rejects both tracked legacy operations and operations
    /// started directly through the task-based editor.
    ///
    /// The operation reservation and generation assignments
    /// are synchronized using the shared operation lock.
    /// </remarks>
    private (long OperationGeneration, long SaveOperationGeneration)
        ReserveModernOperation(
            string operation,
            CancellationTokenSource cancellation,
            Task completionTask)
    {
        lock (ModernSyncRoot)
        {
            if ((ActiveModernOperation != null &&
                 !ActiveModernOperation.IsCompleted) ||
                (ActiveModernCompletion != null &&
                 !ActiveModernCompletion.IsCompleted) ||
                ModernEditor.IsActive)
            {
                cancellation.Dispose();

                throw new InvocationException(
                    "An asynchronous call is already being performed");
            }

            long operationGeneration = ++_operationGeneration;
            long saveOperationGeneration = 0;

            if (operation == "Save")
            {
                saveOperationGeneration = ++_saveOperationGeneration;
            }

            ActiveModernCancellation = cancellation;
            ActiveModernOperation = null;
            ActiveModernCompletion = completionTask;

            return (
                operationGeneration,
                saveOperationGeneration);
        }
    }

    /// <summary>
    /// Transitions the legacy editor to the Working state
    /// and starts the supplied modern API operation.
    /// </summary>
    /// <typeparam name="TResult">
    /// The result returned by the API operation.
    /// </typeparam>
    /// <param name="operationFactory">
    /// Factory used to start the modern API operation.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel the operation.
    /// </param>
    /// <returns>
    /// The task representing the started API operation.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The operation factory did not return a task.
    /// </exception>
    private Task<TResult> StartModernOperation<TResult>(
        ModernOperationFactory<TResult> operationFactory,
        CancellationToken cancellationToken)
    {
        State = EditState.Working;

        Task<TResult> task = operationFactory(cancellationToken);

        if (task == null)
        {
            throw new InvalidOperationException(
                "Modern operation did not return a task.");
        }

        return task;
    }

    /// <summary>
    /// Handles an exception encountered while starting
    /// a modern API operation.
    /// </summary>
    /// <param name="operation">
    /// The name of the failed API operation.
    /// </param>
    /// <param name="exception">
    /// The exception encountered during operation startup.
    /// </param>
    /// <param name="cancellation">
    /// The cancellation source assigned to the operation.
    /// </param>
    /// <param name="operationGeneration">
    /// The generation identifier assigned to the operation.
    /// </param>
    /// <param name="completion">
    /// The completion source representing legacy operation
    /// completion handling.
    /// </param>
    /// <remarks>
    /// Clears the failed operation's tracking information,
    /// resets the underlying editor and reports the failure.
    ///
    /// The operation reservation is released before invoking
    /// failure handlers so that those handlers may start
    /// another API operation.
    ///
    /// Completion and cancellation resources are cleaned up
    /// even if failure handling throws an exception.
    /// </remarks>
    private void HandleModernStartupFailure(
        string operation,
        Exception exception,
        CancellationTokenSource cancellation,
        long operationGeneration,
        TaskCompletionSource<bool> completion)
    {
        lock (ModernSyncRoot)
        {
            if (operationGeneration == _operationGeneration &&
                ReferenceEquals(
                    ActiveModernCancellation,
                    cancellation))
            {
                ActiveModernCancellation = null;
                ActiveModernOperation = null;
            }
        }

        try
        {
            SynchronousEditor.Reset();

            State = EditState.Failed;

            // Allow failure handlers to start another operation.
            ReleaseModernCompletion(completion.Task);

            CallModernFailure(operation, exception);
        }
        finally
        {
            ReleaseModernCompletion(completion.Task);

            completion.TrySetResult(true);

            cancellation.Dispose();
        }
    }

    /// <summary>
    /// Registers the task representing the active modern
    /// API operation.
    /// </summary>
    /// <param name="operationTask">
    /// The task representing the started API operation.
    /// </param>
    /// <param name="cancellation">
    /// The cancellation source assigned to the operation.
    /// </param>
    /// <param name="operationGeneration">
    /// The generation identifier assigned to the operation.
    /// </param>
    /// <remarks>
    /// Registers the task only when the operation still owns
    /// the current reservation.
    ///
    /// This prevents an older operation from overwriting
    /// the tracking information of a newer operation.
    /// </remarks>
    private void TrackModernOperation(
        Task operationTask,
        CancellationTokenSource cancellation,
        long operationGeneration)
    {
        lock (ModernSyncRoot)
        {
            if (operationGeneration == _operationGeneration &&
                ReferenceEquals(
                    ActiveModernCancellation,
                    cancellation))
            {
                ActiveModernOperation = operationTask;
            }
        }
    }

    /// <summary>
    /// Registers completion handling for a modern API operation.
    /// </summary>
    /// <typeparam name="TResult">
    /// The result returned by the API operation.
    /// </typeparam>
    /// <param name="operation">
    /// The name of the API operation.
    /// </param>
    /// <param name="operationTask">
    /// The task representing the active API operation.
    /// </param>
    /// <param name="cancellation">
    /// The cancellation source assigned to the operation.
    /// </param>
    /// <param name="operationGeneration">
    /// The generation identifier assigned to the operation.
    /// </param>
    /// <param name="saveOperationGeneration">
    /// The Save operation identifier, or zero for
    /// non-Save operations.
    /// </param>
    /// <param name="completion">
    /// The completion source representing legacy operation
    /// completion handling.
    /// </param>
    /// <remarks>
    /// Signals completion only after the legacy completion
    /// handler has processed the API result.
    ///
    /// The operation reservation is released even if
    /// completion handling throws an exception.
    /// </remarks>
    private void RegisterModernCompletion<TResult>(
        string operation,
        Task<TResult> operationTask,
        CancellationTokenSource cancellation,
        long operationGeneration,
        long saveOperationGeneration,
        TaskCompletionSource<bool> completion)
    {
        operationTask.ContinueWith(
            delegate (Task<TResult> completedTask)
            {
                try
                {
                    CompleteModernOperation(
                        operation,
                        completedTask,
                        cancellation,
                        operationGeneration,
                        saveOperationGeneration,
                        completion.Task);
                }
                finally
                {
                    ReleaseModernCompletion(completion.Task);

                    completion.TrySetResult(true);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    /// <summary>
    /// Coordinates completion of a modern API operation
    /// initiated through the legacy asynchronous wrapper.
    /// </summary>
    /// <typeparam name="TResult">
    /// The result returned by the API operation.
    /// </typeparam>
    /// <param name="operation">
    /// The name of the completed API operation.
    /// </param>
    /// <param name="completedTask">
    /// The completed API operation task.
    /// </param>
    /// <param name="cancellation">
    /// The cancellation source assigned to the operation.
    /// </param>
    /// <param name="operationGeneration">
    /// The generation identifier assigned to the operation.
    /// </param>
    /// <param name="saveOperationGeneration">
    /// The Save operation identifier, or zero for
    /// non-Save operations.
    /// </param>
    /// <param name="completionTask">
    /// The task representing legacy completion handling.
    /// </param>
    private void CompleteModernOperation<TResult>(
        string operation,
        Task<TResult> completedTask,
        CancellationTokenSource cancellation,
        long operationGeneration,
        long saveOperationGeneration,
        Task completionTask)
    {
        bool isCurrentOperation = false;

        try
        {
            isCurrentOperation =
                IsCurrentModernOperation(operationGeneration);

            var (cancelled, failure, result) =
                GetModernOperationOutcome(
                    operation,
                    completedTask,
                    cancellation,
                    isCurrentOperation);

            ClearModernOperation(completedTask, cancellation);

            if (!isCurrentOperation && operation != "Save")
            {
                return;
            }

            if (cancelled)
            {
                HandleModernCancellation(
                    operation,
                    isCurrentOperation,
                    saveOperationGeneration);

                return;
            }

            if (failure != null)
            {
                HandleModernFailure(
                    operation,
                    failure,
                    isCurrentOperation,
                    saveOperationGeneration);

                return;
            }

            HandleModernSuccess(
                operation,
                result,
                isCurrentOperation,
                saveOperationGeneration,
                completionTask);
        }
        catch (Exception ex)
        {
            HandleModernCompletionException(
                operation,
                ex,
                completedTask,
                cancellation,
                isCurrentOperation,
                saveOperationGeneration);
        }
    }

    /// <summary>
    /// Determines whether the supplied operation generation
    /// represents the current asynchronous operation.
    /// </summary>
    /// <param name="operationGeneration">
    /// The generation identifier assigned to the operation.
    /// </param>
    /// <returns>
    /// True when the operation generation matches the current
    /// generation; otherwise, false.
    /// </returns>
    private bool IsCurrentModernOperation(
        long operationGeneration)
    {
        lock (ModernSyncRoot)
        {
            return operationGeneration == _operationGeneration;
        }
    }

    /// <summary>
    /// Determines the outcome of a completed modern
    /// API operation.
    /// </summary>
    /// <typeparam name="TResult">
    /// The result returned by the API operation.
    /// </typeparam>
    /// <param name="operation">
    /// The name of the completed API operation.
    /// </param>
    /// <param name="completedTask">
    /// The completed API operation task.
    /// </param>
    /// <param name="cancellation">
    /// The cancellation source assigned to the operation.
    /// </param>
    /// <param name="isCurrentOperation">
    /// Whether the operation represents the current generation.
    /// </param>
    /// <returns>
    /// The cancellation status, operation failure and
    /// operation result.
    /// </returns>
    /// <remarks>
    /// Legacy Save operations retain their special cancellation
    /// handling because a Save may have completed on the wiki
    /// before cancellation was requested.
    /// </remarks>
    private static (
        bool Cancelled,
        Exception Failure,
        TResult Result)
        GetModernOperationOutcome<TResult>(
            string operation,
            Task<TResult> completedTask,
            CancellationTokenSource cancellation,
            bool isCurrentOperation)
    {
        bool cancelled =
            completedTask.IsCanceled ||
            (operation != "Save" &&
             (cancellation.IsCancellationRequested ||
              !isCurrentOperation));

        Exception failure = null;
        TResult result = default(TResult);

        if (!cancelled)
        {
            if (completedTask.IsFaulted)
            {
                failure = GetModernTaskException(
                    completedTask.Exception);

                // Treat cancellation exceptions as intentional cancellation
                // only when cancellation was requested for this operation.
                // Unexpected cancellations, including HTTP timeouts,
                // must remain operation failures.
                if (failure is OperationCanceledException &&
                    cancellation.IsCancellationRequested)
                {
                    cancelled = true;
                    failure = null;
                }
            }
            else
            {
                result = completedTask.Result;
            }
        }

        return (cancelled, failure, result);
    }

    /// <summary>
    /// Handles cancellation of a completed modern
    /// API operation.
    /// </summary>
    /// <param name="operation">
    /// The name of the cancelled API operation.
    /// </param>
    /// <param name="isCurrentOperation">
    /// Whether the operation represents the current generation.
    /// </param>
    /// <param name="saveOperationGeneration">
    /// The Save operation identifier, or zero for
    /// non-Save operations.
    /// </param>
    private void HandleModernCancellation(
        string operation,
        bool isCurrentOperation,
        long saveOperationGeneration)
    {
        if (isCurrentOperation)
        {
            State = EditState.Aborted;

            if (Aborted != null)
            {
                CallEvent(Aborted, this);
            }
        }

        if (operation == "Save")
        {
            NotifyLegacySaveFailure(
                new OperationCanceledException(
                    "The Save operation was cancelled."),
                saveOperationGeneration,
                "Save cancellation callback failed: ");
        }
    }

    /// <summary>
    /// Handles a failed modern API operation.
    /// </summary>
    /// <param name="operation">
    /// The name of the failed API operation.
    /// </param>
    /// <param name="failure">
    /// The exception representing the operation failure.
    /// </param>
    /// <param name="isCurrentOperation">
    /// Whether the operation represents the current generation.
    /// </param>
    /// <param name="saveOperationGeneration">
    /// The Save operation identifier, or zero for
    /// non-Save operations.
    /// </param>
    /// <remarks>
    /// Resets the underlying editor and updates its state
    /// when the failed operation is still current.
    ///
    /// Legacy Save failure notifications are preserved.
    /// </remarks>
    private void HandleModernFailure(
        string operation,
        Exception failure,
        bool isCurrentOperation,
        long saveOperationGeneration)
    {
        if (isCurrentOperation)
        {
            SynchronousEditor.Reset();

            State = EditState.Failed;
        }

        if (operation == "Save")
        {
            NotifyLegacySaveFailure(
                failure,
                saveOperationGeneration,
                "Save failure callback failed: ");
        }

        CallModernFailure(operation, failure);
    }

    /// <summary>
    /// Handles successful completion of a modern
    /// API operation.
    /// </summary>
    /// <typeparam name="TResult">
    /// The result returned by the API operation.
    /// </typeparam>
    /// <param name="operation">
    /// The name of the completed API operation.
    /// </param>
    /// <param name="result">
    /// The result returned by the operation.
    /// </param>
    /// <param name="isCurrentOperation">
    /// Whether the operation represents the current generation.
    /// </param>
    /// <param name="saveOperationGeneration">
    /// The Save operation identifier, or zero for
    /// non-Save operations.
    /// </param>
    /// <param name="completionTask">
    /// The task representing legacy completion handling.
    /// </param>
    /// <remarks>
    /// Open, Save and Preview completion callbacks may start
    /// another API operation.
    ///
    /// Other operations retain their reservation until
    /// completion processing finishes.
    /// </remarks>
    private void HandleModernSuccess<TResult>(
        string operation,
        TResult result,
        bool isCurrentOperation,
        long saveOperationGeneration,
        Task completionTask)
    {
        if (isCurrentOperation)
        {
            State = EditState.Ready;
        }

        // Open, Save and Preview completion callbacks may
        // start the next operation. Other operations retain
        // their reservation until completion processing finishes.
        if (isCurrentOperation &&
            (operation == "Open" ||
             operation == "Save" ||
             operation == "Preview"))
        {
            ReleaseModernCompletion(completionTask);
        }

        if (operation == "Save" &&
            result is SaveInfo saveInfo)
        {
            NotifyLegacySaveSuccess(
                saveInfo,
                saveOperationGeneration);
        }

        // No state changes past this point; the callback
        // may launch another operation.
        NotifyModernOperationComplete(operation, result);
    }

    /// <summary>
    /// Handles an unexpected exception encountered while
    /// processing completion of a modern API operation.
    /// </summary>
    /// <param name="operation">
    /// The name of the API operation.
    /// </param>
    /// <param name="exception">
    /// The exception encountered during completion processing.
    /// </param>
    /// <param name="completedTask">
    /// The completed API operation task.
    /// </param>
    /// <param name="cancellation">
    /// The cancellation source assigned to the operation.
    /// </param>
    /// <param name="isCurrentOperation">
    /// Whether the operation represents the current generation.
    /// </param>
    /// <param name="saveOperationGeneration">
    /// The Save operation identifier, or zero for
    /// non-Save operations.
    /// </param>
    /// <remarks>
    /// Attempts to recover the underlying editor without
    /// allowing a secondary reset failure to replace the
    /// original completion exception.
    /// </remarks>
    private void HandleModernCompletionException(
        string operation,
        Exception exception,
        Task completedTask,
        CancellationTokenSource cancellation,
        bool isCurrentOperation,
        long saveOperationGeneration)
    {
        ClearModernOperation(completedTask, cancellation);

        if (isCurrentOperation)
        {
            try
            {
                SynchronousEditor.Reset();
            }
            catch
            {
                // Preserve the original completion exception
                // if resetting the editor also fails.
            }

            State = EditState.Failed;
        }

        if (operation == "Save")
        {
            NotifyLegacySaveFailure(
                exception,
                saveOperationGeneration,
                "Save failure callback failed: ");
        }

        CallModernFailure(operation, exception);
    }

    /// <summary>
    /// Notifies subscribers of a failed or cancelled
    /// legacy Save operation.
    /// </summary>
    /// <param name="exception">
    /// The exception representing the Save failure
    /// or cancellation.
    /// </param>
    /// <param name="saveOperationGeneration">
    /// The identifier assigned to the Save operation.
    /// </param>
    /// <param name="callbackFailureMessage">
    /// The diagnostic message prefix used if a notification
    /// callback throws an exception.
    /// </param>
    private void NotifyLegacySaveFailure(
        Exception exception,
        long saveOperationGeneration,
        string callbackFailureMessage)
    {
        try
        {
            CallEvent(
                SaveFailedWithId,
                this,
                exception,
                saveOperationGeneration);
        }
        catch (Exception callbackException)
        {
            Tools.WriteDebug(
                "ApiEdit",
                callbackFailureMessage +
                callbackException.Message);
        }
    }

    /// <summary>
    /// Notifies subscribers of a successfully completed
    /// legacy Save operation.
    /// </summary>
    /// <param name="saveInfo">
    /// Information returned by the completed Save operation.
    /// </param>
    /// <param name="saveOperationGeneration">
    /// The identifier assigned to the Save operation.
    /// </param>
    private void NotifyLegacySaveSuccess(
        SaveInfo saveInfo,
        long saveOperationGeneration)
    {
        try
        {
            CallEvent(
                SaveCompletedWithId,
                this,
                saveInfo,
                saveOperationGeneration);
        }
        catch (Exception callbackException)
        {
            Tools.WriteDebug(
                "ApiEdit",
                "Save completion callback failed: " +
                callbackException.Message);
        }
    }

    /// <summary>
    /// Notifies subscribers that an asynchronous API
    /// operation has completed successfully.
    /// </summary>
    /// <param name="operation">
    /// The name of the completed API operation.
    /// </param>
    /// <param name="result">
    /// The result returned by the operation.
    /// </param>
    /// <remarks>
    /// Exceptions raised by completion callbacks are logged
    /// without changing the completed operation's state.
    /// </remarks>
    private void NotifyModernOperationComplete(
        string operation,
        object result)
    {
        try
        {
            CallEvent(
                new OperationEndedInternal(OnOperationComplete),
                operation,
                result);
        }
        catch (Exception callbackException)
        {
            Tools.WriteDebug(
                "ApiEdit",
                "Operation completion callback failed: " +
                callbackException.Message);
        }
    }

    private void CallModernFailure(
        string operation,
        Exception exception)
    {
        if (operation != null)
        {
            CallEvent(
                new OperationFailedInternal(OnOperationFailed),
                operation,
                exception);
        }
        else
        {
            CallEvent(
                new ExceptionCaughtInternal(OnExceptionCaught),
                exception);
        }
    }

    // Release only this operation's reservation. A callback may have
    // already started another operation with a different completion task.
    private void ReleaseModernCompletion(Task completionTask)
    {
        lock (ModernSyncRoot)
        {
            if (ReferenceEquals(ActiveModernCompletion, completionTask))
                ActiveModernCompletion = null;
        }
    }

    private void ClearModernOperation(
        Task completedTask,
        CancellationTokenSource cancellation)
    {
        lock (ModernSyncRoot)
        {
            if (object.ReferenceEquals(
                ActiveModernOperation,
                completedTask))
            {
                ActiveModernOperation = null;
            }

            if (object.ReferenceEquals(
                ActiveModernCancellation,
                cancellation))
            {
                ActiveModernCancellation = null;
            }
        }

        try
        {
            cancellation.Dispose();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static Exception GetModernTaskException(
        AggregateException aggregateException)
    {
        AggregateException flattened = aggregateException.Flatten();

        if (flattened.InnerExceptions.Count == 1)
            return flattened.InnerExceptions[0];

        return flattened;
    }

    #endregion

    #region IApiEdit Members

    public string URL
    {
        get { return SynchronousEditor.URL; }
    }

    public int Maxlag
    {
        get { return SynchronousEditor.Maxlag; }
        set { SynchronousEditor.Maxlag = value; }
    }

    public bool NewMessageThrows
    {
        get { return SynchronousEditor.NewMessageThrows; }
        set { SynchronousEditor.NewMessageThrows = value; }
    }

    public PageInfo Page
    {
        get { return SynchronousEditor.Page; }
    }

    /// <summary>
    /// Resets the underlying API editor when no asynchronous
    /// operation is active.
    /// </summary>
    /// <remarks>
    /// Resetting does not cancel an active operation.
    ///
    /// Callers that need to cancel an operation should call
    /// Abort(), await WaitAsync(), and then call Reset().
    ///
    /// Operation startup and the reset state transition are
    /// synchronized to prevent another API operation from
    /// starting before the underlying editor has been reset.
    ///
    /// State change notifications are dispatched outside the
    /// synchronization lock to avoid callback deadlocks.
    /// </remarks>
    /// <exception cref="InvocationException">
    /// Thrown when an asynchronous API operation is active.
    /// </exception>
    public void Reset()
    {
        lock (ModernSyncRoot)
        {
            if (IsActive)
            {
                throw new InvocationException(
                    "Cannot reset the API editor while an operation is active.");
            }

            ModernEditor.Reset();

            mState = EditState.Ready;
        }

        CallEvent(StateChanged, this);
    }

    /// <summary>
    /// Authenticates the current API editor asynchronously.
    /// </summary>
    /// <param name="username">
    /// The username to use for authentication.
    /// </param>
    /// <param name="password">
    /// The password to use for authentication.
    /// </param>
    /// <param name="loginDomain">
    /// The optional login domain.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel the login operation.
    /// </param>
    /// <returns>
    /// A task representing the authentication operation.
    /// </returns>
    /// <remarks>
    /// Reuses the existing asynchronous operation infrastructure.
    /// Authentication failures are returned to the awaiting caller
    /// without invoking the legacy operation failure handler.
    /// </remarks>
    /// <exception cref="InvocationException">
    /// Another asynchronous API operation is already active.
    /// </exception>
    public Task LoginAsync(
        string username,
        string password,
        string loginDomain,
        CancellationToken cancellationToken = default)
    {
        return StartDirectModernOperation(
            () => ModernEditor.LoginAsync(
                username,
                password,
                loginDomain,
                cancellationToken));
    }

    public void Logout()
    {
        InvokeModernAction(
            "Logout",
            delegate (CancellationToken cancellationToken)
            {
                return ModernEditor.LogoutAsync(cancellationToken);
            });
    }

    public void Open(string title, bool resolveRedirects)
    {
        InvokeModernFunction<PageInfo>(
            "Open",
            delegate (CancellationToken cancellationToken)
            {
                return ModernEditor.OpenAsync(
                    title,
                    resolveRedirects,
                    cancellationToken);
            });
    }

    /// <summary>
    /// Saves the current article asynchronously and returns
    /// when the wiki Save operation completes.
    /// </summary>
    /// <param name="pageText">The article text to save.</param>
    /// <param name="summary">The edit summary.</param>
    /// <param name="minor">Whether this is a minor edit.</param>
    /// <param name="watch">The watchlist behavior.</param>
    /// <param name="contentModel">The article content model.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// Information about the completed Save operation.
    /// </returns>
    public Task<SaveInfo> SaveArticleAsync(
        string pageText,
        string summary,
        bool minor,
        WatchOptions watch,
        string contentModel = "wikitext",
        CancellationToken cancellationToken = default)
    {
        return SaveArticleAsync(
            pageText,
            summary,
            minor,
            watch,
            contentModel,
            null,
            cancellationToken);
    }

    /// <summary>
    /// Retries a pending article save following CAPTCHA
    /// verification while preserving the original editing
    /// context and server-side protection.
    /// </summary>
    /// <param name="pendingEdit">
    /// The original pending article edit.
    /// </param>
    /// <param name="captchaResponse">
    /// The verification response for the pending challenge.
    /// </param>
    /// <param name="capabilities">
    /// The capabilities advertised by the target API.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel the retry operation.
    /// </param>
    /// <returns>
    /// Information returned after a successful save.
    /// </returns>
    public Task<SaveInfo> RetryCaptchaSaveAsync(
        CaptchaPendingEdit pendingEdit,
        CaptchaResponse captchaResponse,
        ApiCapabilitiesSnapshot capabilities,
        CancellationToken cancellationToken = default)
    {
        return StartDirectModernOperation(
            () => ModernEditor.RetryCaptchaSaveAsync(
                pendingEdit,
                captchaResponse,
                capabilities,
                cancellationToken));
    }


    /// <summary>
    /// Retrieves a CAPTCHA image through the modern
    /// asynchronous API operation pipeline.
    /// </summary>
    public Task<byte[]> GetCaptchaImageAsync(
        CaptchaPendingEdit pendingEdit,
        CancellationToken cancellationToken = default)
    {
        return StartDirectModernOperation(
            () => ModernEditor.GetCaptchaImageAsync(
                pendingEdit,
                cancellationToken));
    }

    /// <summary>
    /// Discovers the editing capabilities advertised by
    /// the current MediaWiki API.
    /// </summary>
    public Task<ApiCapabilitiesSnapshot> ResolveEditCapabilitiesAsync(
        CancellationToken cancellationToken = default)
    {
        ApiCapabilitiesResolver resolver = new(ModernEditor);

        return resolver.ResolveEditCapabilitiesAsync(
            cancellationToken);
    }

    /// <summary>
    /// Saves the current article asynchronously with optional
    /// CAPTCHA verification parameters.
    /// </summary>
    /// <param name="pageText">The article text to save.</param>
    /// <param name="summary">The edit summary.</param>
    /// <param name="minor">Whether this is a minor edit.</param>
    /// <param name="watch">The watchlist behavior.</param>
    /// <param name="contentModel">The article content model.</param>
    /// <param name="captchaResponse">
    /// Optional CAPTCHA verification response.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// Information about the completed Save operation.
    /// </returns>
    /// <remarks>
    /// Reuses the existing authenticated editor and asynchronous
    /// operation infrastructure. Save failures are returned to
    /// the awaiting caller without invoking the legacy operation
    /// failure handler.
    /// </remarks>
    public Task<SaveInfo> SaveArticleAsync(
        string pageText,
        string summary,
        bool minor,
        WatchOptions watch,
        string contentModel,
        CaptchaResponse captchaResponse,
        CancellationToken cancellationToken)
    {
        return StartDirectModernOperation(
            () => ModernEditor.SaveAsync(
                pageText,
                summary,
                minor,
                watch,
                contentModel,
                captchaResponse,
                cancellationToken));
    }

    /// <summary>
    /// Adds the specified article to the user's watchlist asynchronously.
    /// Returns when the wiki operation completes.
    /// </summary>
    /// <param name="title">The article title.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task WatchArticleAsync(
        string title,
        CancellationToken cancellationToken = default)
    {
        return StartDirectModernOperation(
            () => ModernEditor.WatchAsync(
                title,
                cancellationToken));
    }

    /// <summary>
    /// Removes the specified article from the user's watchlist asynchronously.
    /// Returns when the wiki operation completes.
    /// </summary>
    /// <param name="title">The article title.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task UnwatchArticleAsync(
        string title,
        CancellationToken cancellationToken = default)
    {
        return StartDirectModernOperation(
            () => ModernEditor.UnwatchAsync(
                title,
                cancellationToken));
    }

    public void Delete(string title, string reason, bool watch)
    {
        InvokeModernAction(
            "Delete",
            delegate (CancellationToken cancellationToken)
            {
                return ModernEditor.DeleteAsync(
                    title,
                    reason,
                    watch,
                    cancellationToken);
            });
    }

    public void Protect(string title, string reason, string expiry, string edit, string move, bool cascade,
        bool watch)
    {
        InvokeModernAction(
            "Protect",
            delegate (CancellationToken cancellationToken)
            {
                return ModernEditor.ProtectAsync(
                    title,
                    reason,
                    expiry,
                    edit,
                    move,
                    cascade,
                    watch,
                    cancellationToken);
            });
    }

    public void Move(string title, string newTitle, string reason, bool moveTalk, bool noRedirect, bool watch)
    {
        InvokeModernAction(
            "Move",
            delegate (CancellationToken cancellationToken)
            {
                return ModernEditor.MoveAsync(
                    title,
                    newTitle,
                    reason,
                    moveTalk,
                    noRedirect,
                    watch,
                    cancellationToken);
            });
    }

    public void Preview(string title, string text)
    {
        InvokeModernFunction<string>(
            "Preview",
            delegate (CancellationToken cancellationToken)
            {
                return ModernEditor.PreviewAsync(
                    title,
                    text,
                    cancellationToken);
            });
    }

    /// <summary>
    /// Executes an asynchronous API query using the current
    /// authenticated editor and returns the raw XML response.
    /// </summary>
    /// <param name="queryParameters">
    /// MediaWiki API query parameters to submit.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel the query.
    /// </param>
    /// <returns>
    /// A task containing the raw XML API response.
    /// </returns>
    /// <remarks>
    /// Reuses the existing authenticated editor and its
    /// asynchronous operation infrastructure.
    ///
    /// Query failures are returned to the awaiting caller
    /// without invoking the legacy operation failure handler.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The query parameters are null, empty, or whitespace.
    /// </exception>
    /// <exception cref="InvocationException">
    /// Another asynchronous API operation is already active.
    /// </exception>
    public Task<string> QueryApiAsync(
        string queryParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            queryParameters);

        return StartDirectModernOperation(
            () => ModernEditor.QueryApiAsync(
                queryParameters,
                cancellationToken));
    }

    /// <summary>
    /// Executes an asynchronous API query using the current
    /// authenticated editor and returns the raw JSON response.
    /// </summary>
    /// <param name="queryParameters">
    /// MediaWiki API query parameters to submit.
    /// </param>
    /// <param name="cancellationToken">
    /// Token used to cancel the query.
    /// </param>
    /// <returns>
    /// A task containing the raw JSON API response.
    /// </returns>
    /// <remarks>
    /// Reuses the existing authenticated editor, including
    /// its authentication cookies and session information.
    ///
    /// The query participates in the modern asynchronous
    /// operation gate and supports transport cancellation.
    ///
    /// Query failures are returned to the awaiting caller
    /// without invoking the legacy operation failure handler.
    ///
    /// This method is intended for read-only API queries,
    /// including redirect resolution and wikilink analysis.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The query parameters are null, empty, or whitespace.
    /// </exception>
    /// <exception cref="InvocationException">
    /// Another asynchronous API operation is already active.
    /// </exception>
    public Task<string> QueryApiJsonAsync(
        string queryParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            queryParameters);

        return StartDirectModernOperation(
            () => ModernEditor.QueryApiJsonAsync(
                queryParameters,
                cancellationToken));
    }

    /// <summary>
    /// Requests cancellation of the active API operation.
    /// Preserves legacy operation tracking while supporting
    /// operations started directly through the task-based editor.
    /// </summary>
    /// <remarks>
    /// Cancellation is asynchronous. This method does not
    /// wait for the active operation to finish.
    ///
    /// Cancellation requests made during legacy cross-thread
    /// callbacks are ignored to avoid deadlocks.
    /// </remarks>
    public void Abort()
    {
        if (InCrossThreadCall)
        {
            return; // Avoid deadlocking during a cross-thread callback.
        }

        // Handle operations started through the legacy wrapper.
        if (TryCancelTrackedModernOperation())
        {
            return;
        }

        // Handle operations started directly through the task-based
        // editor, including Save, Watch, Unwatch, and API queries.
        if (ModernEditor.CancelCurrentOperation())
        {
            return;
        }

        // No operation is currently active.
        NotifyIdleAbort();
    }

    /// <summary>
    /// Requests cancellation of an operation started through
    /// the legacy asynchronous API wrapper.
    /// </summary>
    /// <returns>
    /// True when a tracked operation exists and the cancellation
    /// request has been handled; otherwise, false.
    /// </returns>
    /// <remarks>
    /// Operation tracking information is captured while holding
    /// the shared synchronization lock.
    ///
    /// Cancellation is requested outside the synchronization
    /// lock to avoid potential callback deadlocks.
    ///
    /// The operation generation is not invalidated because
    /// the completion handler must still update the legacy
    /// editor's state to Aborted and release its reservation.
    ///
    /// A tracked operation may already be undergoing completion
    /// handling and no longer have an associated cancellation
    /// source. In that case, this method still returns true.
    /// </remarks>
    private bool TryCancelTrackedModernOperation()
    {
        CancellationTokenSource modernCancellation;
        bool hasTrackedOperation;

        lock (ModernSyncRoot)
        {
            hasTrackedOperation =
                (ActiveModernCompletion != null &&
                 !ActiveModernCompletion.IsCompleted) ||
                (ActiveModernOperation != null &&
                 !ActiveModernOperation.IsCompleted);

            modernCancellation = ActiveModernCancellation;
        }

        if (!hasTrackedOperation)
        {
            return false;
        }

        if (modernCancellation != null)
        {
            try
            {
                modernCancellation.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // The operation finished while cancellation was requested.
            }
        }

        // Cancellation is asynchronous. The operation's completion
        // handler will update its state and release its reservation.
        // Do not block the calling thread while waiting for it.
        return true;
    }

    /// <summary>
    /// Reports an abort request when no asynchronous API
    /// operation has been identified as active.
    /// </summary>
    /// <remarks>
    /// Preserves the legacy notification order by raising
    /// the Aborted event before updating the editor state.
    /// </remarks>
    private void NotifyIdleAbort()
    {
        if (Aborted != null)
        {
            Aborted(this);
        }

        State = EditState.Aborted;
    }

    #endregion

    #region User info

    public UserInfo User
    {
        get { return SynchronousEditor.User; }
    }

    #endregion
}