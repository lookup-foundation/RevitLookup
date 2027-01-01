// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Runs the operations of one part of a section and shows the message of the last failed one.
/// </summary>
/// <param name="logger">The logger of the failures.</param>
/// <remarks>The user interface thread calls the methods. An operation without an open connection fails without a message, because the window closes after it.</remarks>
internal sealed partial class RequestRunner(ILogger<RequestRunner> logger) : ObservableObject
{
    /// <summary>
    ///     Gets the message about the last failed operation, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether <see cref="ErrorMessage" /> is about a reading that a person can repeat.
    /// </summary>
    [ObservableProperty]
    public partial bool CanReload { get; private set; }

    /// <summary>
    ///     Runs an operation and shows the message of its failure.
    /// </summary>
    /// <param name="operation">The operation with requests to Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="describeFailure">The function that creates the message, or <see langword="null" /> for the general message of the error.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result is <see langword="false" /> if a request failed; otherwise, <see langword="true" />. A canceled operation didn't fail.
    /// </returns>
    public async Task<bool> RunAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken, Func<RemoteRpcException, string>? describeFailure = null)
    {
        try
        {
            await operation(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception.IsConnectionClosed)
        {
            return false;
        }
        catch (RemoteRpcException exception)
        {
            LogRequestFailed(logger, exception);
            ShowError(describeFailure?.Invoke(exception) ?? exception.UserMessage);

            return false;
        }

        return true;
    }

    /// <summary>
    ///     Runs a reading that a person can repeat after a failure.
    /// </summary>
    /// <param name="reading">The operation with requests to Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result is <see langword="false" /> if a request failed; otherwise, <see langword="true" />.
    /// </returns>
    public async Task<bool> ReadAsync(Func<CancellationToken, Task> reading, CancellationToken cancellationToken)
    {
        if (await RunAsync(reading, cancellationToken))
        {
            return true;
        }

        CanReload = true;

        return false;
    }

    /// <summary>
    ///     Shows a message in place of the previous one.
    /// </summary>
    /// <param name="message">The message, or <see langword="null" /> to remove the previous one.</param>
    public void ShowError(string? message)
    {
        CanReload = false;
        ErrorMessage = message;
    }

    /// <summary>
    ///     Removes the message.
    /// </summary>
    [RelayCommand]
    public void CloseError()
    {
        ErrorMessage = null;
    }

    [LoggerMessage(LogLevel.Warning, "A request to Revit failed")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}
