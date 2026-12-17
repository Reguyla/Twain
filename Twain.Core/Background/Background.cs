/*
WikiFunctions
Copyright (C) 2007 Max Semenik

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
using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.Threading;
using System.Windows.Forms;
using Twain.Core.Lists.Providers;

namespace Twain.Core.Background;

/// <summary>
/// Represents the method invoked when a background request completes successfully.
/// </summary>
/// <param name="req">
/// The completed <see cref="BackgroundRequest"/> instance containing the
/// operation result.
/// </param>
public delegate void BackgroundRequestComplete(BackgroundRequest req);

/// <summary>
/// Represents the method invoked when a background request terminates due to
/// an unhandled exception.
/// </summary>
/// <param name="req">
/// The <see cref="BackgroundRequest"/> instance containing the exception details.
/// </param>
public delegate void BackgroundRequestErrored(BackgroundRequest req);

/// <summary>
/// Represents a parameterless method executed on a background worker thread.
/// </summary>
public delegate void ExecuteFunctionDelegate();

/// <summary>
/// Executes long-running operations on a background thread and provides
/// completion, error, and cancellation support for the calling code.
/// </summary>
public class BackgroundRequest
{

    /// <summary>
    /// Gets or sets the result produced by the background operation.
    /// </summary>
    public object Result;

    /// <summary>
    /// Gets a value indicating whether the background operation has completed.
    /// </summary>
    public bool Done =>
        BgThread != null &&
        (BgThread.ThreadState == ThreadState.Stopped ||
         BgThread.ThreadState == ThreadState.Aborted);

    /// <summary>
    /// Gets the exception thrown by the background operation, if one occurred.
    /// </summary>
    public Exception ErrorException { get; private set; }

    /// <summary>
    /// Worker thread used to execute the current background operation.
    /// </summary>
    private Thread BgThread;

    /// <summary>
    /// Indicates whether cooperative cancellation has been requested for the
    /// current background operation.
    /// </summary>
    private volatile bool _cancellationRequested;

    /// <summary>
    /// Occurs when the background request completes successfully.
    /// </summary>
    public event BackgroundRequestComplete Complete;

    /// <summary>
    /// Occurs when the background request terminates because of an exception.
    /// </summary>
    public event BackgroundRequestErrored Errored;

    /// <summary>
    /// Initializes a new instance of the <see cref="BackgroundRequest"/> class.
    /// </summary>
    public BackgroundRequest()
    { }

    /// <summary>
    /// Initializes a new instance of the <see cref="BackgroundRequest"/> class
    /// and registers a completion handler.
    /// </summary>
    /// <param name="handler">
    /// The method to invoke when the background request completes successfully.
    /// </param>
    public BackgroundRequest(BackgroundRequestComplete handler)
    {
        Complete += handler;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BackgroundRequest"/> class
    /// and registers completion and error handlers.
    /// </summary>
    /// <param name="completeHandler">
    /// The method to invoke when the background request completes successfully.
    /// </param>
    /// <param name="errorHandler">
    /// The method to invoke when the background request terminates because of an exception.
    /// </param>
    public BackgroundRequest(
        BackgroundRequestComplete completeHandler,
        BackgroundRequestErrored errorHandler)
        : this(completeHandler)
    {
        Errored += errorHandler;
    }

    /// <summary>
    /// Waits for request to complete
    /// </summary>
    public void Wait()
    {
        while (!Done) Application.DoEvents();
    }

    /// <summary>
    /// Returns ThreadState of the thread, or ThreadState.Unstarted if the thread is null
    /// </summary>
    /// <returns>ThreadState of the thread</returns>
    public ThreadState ThreadStatus()
    {
        if (BgThread != null)
            return BgThread.ThreadState;

        return ThreadState.Unstarted;
    }

    /// <summary>
    /// Requests that the background operation stop cooperatively.
    /// </summary>
    /// <remarks>
    /// Records the cancellation request without forcibly terminating
    /// or waiting for the worker thread.
    /// </remarks>
    public void Abort()
    {
        _cancellationRequested = true;
        Result = null;
    }

    protected string StrParam;
    protected object ObjParam1, ObjParam2, ObjParam3;

    /// <summary>
    /// Creates and starts the worker thread used by the background request.
    /// </summary>
    /// <param name="start">
    /// The method to execute on the new background thread.
    /// </param>
    private void InitThread(ThreadStart start)
    {
        _cancellationRequested = false;

        BgThread = new Thread(start)
        {
            IsBackground = true,
            Name = string.Format(
                "BackgroundRequest (StrParam = {0}, ObjParam1 = {1}, ObjParam2 = {2}, ObjParam3 = {3})",
                StrParam, ObjParam1, ObjParam2, ObjParam3)
        };

        BgThread.Start();
    }

    /// <summary>
    /// Raises the <see cref="Complete"/> event for the current background request.
    /// </summary>
    private void InvokeOnComplete()
    {
        if (Complete != null)
            Complete(this);
    }

    /// <summary>
    /// Raises the <see cref="Errored"/> event for the current background request.
    /// </summary>
    private void InvokeOnError()
    {
        if (Errored != null)
            Errored(this);
    }

    /// <summary>
    /// Sends form data to the specified URL on a background thread.
    /// </summary>
    /// <param name="url">
    /// The URL to which the form data will be submitted.
    /// </param>
    /// <param name="postvars">
    /// The form values to include in the request.
    /// </param>
    public void PostData(string url, NameValueCollection postvars)
    {
        StrParam = url;
        ObjParam1 = postvars;

        InitThread(PostDataFunc);
    }

    /// <summary>
    /// Executes an HTTP POST request on the background worker thread.
    /// </summary>
    /// <remarks>
    /// This method is executed by the worker thread created by
    /// <see cref="PostData(string, NameValueCollection)"/>.
    /// </remarks>
    private void PostDataFunc()
    {
        try
        {
            Result = Tools.PostData((NameValueCollection)ObjParam1, StrParam);
            InvokeOnComplete();
        }
        catch (Exception e)
        {
            ErrorException = e;
            InvokeOnError();
        }
    }

    /// <summary>
    /// Executes the specified delegate on a background worker thread.
    /// </summary>
    /// <param name="d">
    /// The delegate to execute asynchronously.
    /// </param>
    public void Execute(ExecuteFunctionDelegate d)
    {
        _cancellationRequested = false;

        BgThread = new Thread(ExecuteFunc)
        {
            Name = "BackgroundThread",
            IsBackground = true
        };

        BgThread.Start(d);
    }

    /// <summary>
    /// Executes the supplied delegate and raises the appropriate completion
    /// or error event when the operation finishes.
    /// </summary>
    /// <param name="d">
    /// The delegate passed to <see cref="Execute(ExecuteFunctionDelegate)"/>.
    /// </param>
    private void ExecuteFunc(object d)
    {
        try
        {
            ((ExecuteFunctionDelegate)d)();
            InvokeOnComplete();
        }
        catch (Exception e)
        {
            ErrorException = e;
            InvokeOnError();
        }
    }

    /// <summary>
    /// Retrieves a list of articles from the specified list provider.
    /// </summary>
    /// <param name="what">The list provider to use.</param>
    /// <param name="params1">
    /// Optional parameters specific to the list provider.
    /// </param>
    public void GetList(
        IListProvider what,
        params string[] params1)
    {
        ObjParam1 = what;
        ObjParam2 = params1;

        InitThread(GetListFunc);
    }

    /// <summary>
    /// Retrieves a list of pages from the configured <see cref="IListProvider"/>
    /// on the background worker thread.
    /// </summary>
    /// <remarks>
    /// This method is executed by the worker thread created by
    /// <see cref="GetList(IListProvider, string[])"/>. The resulting page list
    /// is stored in <see cref="Result"/> before the completion event is raised.
    /// </remarks>
    private void GetListFunc()
    {
        try
        {
            if (_cancellationRequested)
                return;

            Result = ((IListProvider)ObjParam1).MakeList(
                (string[])ObjParam2);

            if (_cancellationRequested)
                return;

            InvokeOnComplete();
        }
        catch (Exception e)
        {
            ErrorException = e;
            InvokeOnError();
        }
    }
}

/// TODO: Either move it into its own CrossThreadQueue.cs file
/// or eliminate the wrapper entirely in favor of ConcurrentQueue<T>
/// <summary>
/// Provides a thread-safe FIFO queue supporting multiple
/// producers and consumers.
/// </summary>
/// <typeparam name="T">
/// The type of item stored in the queue.
/// </typeparam>
public class CrossThreadQueue<T>
{
    private readonly ConcurrentQueue<T> _queue = new();

    /// <summary>
    /// Adds an item to the end of the queue.
    /// </summary>
    public void Add(T value)
    {
        _queue.Enqueue(value);
    }

    /// <summary>
    /// Removes and returns the item at the front of the queue.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The queue is empty.
    /// </exception>
    public T Remove()
    {
        if (_queue.TryDequeue(out T? value))
            return value;

        throw new InvalidOperationException("The queue is empty.");
    }

    /// <summary>
    /// Attempts to remove and return an item from the queue.
    /// </summary>
    public bool TryRemove(
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)]
        out T value)
    {
        return _queue.TryDequeue(out value);
    }

    /// <summary>
    /// Gets the number of items currently in the queue.
    /// </summary>
    public int Count => _queue.Count;

    /// <summary>
    /// Gets whether the queue is currently empty.
    /// </summary>
    public bool IsEmpty => _queue.IsEmpty;

    /// <summary>
    /// Removes all items from the queue.
    /// </summary>
    public void Clear()
    {
        _queue.Clear();
    }
}
