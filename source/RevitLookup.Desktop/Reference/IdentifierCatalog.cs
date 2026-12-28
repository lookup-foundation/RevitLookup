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

using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Tools;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Reference;

/// <summary>
///     Represents the identifiers of the running Revit, which all windows share.
/// </summary>
/// <param name="tools">The contract that reads the identifiers.</param>
/// <param name="requests">The requests that wait for the end of a dialog or a command in Revit.</param>
/// <param name="logger">The logger of the failures.</param>
/// <remarks>
///     <para>The names appear first, because Revit returns them at any time. The labels follow, one class after another.</para>
///     <para>The user interface thread calls the methods and receives the events.</para>
/// </remarks>
internal sealed partial class IdentifierCatalog(ITools tools, RevitRequests requests, ILogger<IdentifierCatalog> logger)
{
    private Task? _loading;

    /// <summary>
    ///     An event that is raised when the names appear and after the labels of each class.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    ///     An event that is raised when <see cref="IsWaiting" /> changes.
    /// </summary>
    public event EventHandler? IsWaitingChanged
    {
        add => requests.IsWaitingChanged += value;
        remove => requests.IsWaitingChanged -= value;
    }

    /// <summary>
    ///     Gets the classes, or an empty list until Revit returns their names.
    /// </summary>
    public IReadOnlyList<IdentifierGroup> Classes { get; private set; } = [];

    /// <summary>
    ///     Gets the message of the last failed request, or <see langword="null" />.
    /// </summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a request waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting => requests.IsWaiting;

    /// <summary>
    ///     Reads the names and the labels that aren't read.
    /// </summary>
    /// <returns>A task that represents the asynchronous reading.</returns>
    /// <remarks>If another window started the reading, the method returns the same task.</remarks>
    public Task LoadAsync()
    {
        if (_loading is null or { IsCompleted: true })
        {
            _loading = ReadAsync();
        }

        return _loading;
    }

    private async Task ReadAsync()
    {
        ErrorMessage = null;

        if (Classes.Count == 0)
        {
            await SendAsync(async () =>
            {
                var result = await tools.GetIdentifiersAsync(CancellationToken.None);
                Classes = [..result.Classes.Select(static item => new IdentifierGroup(item.Name, [..item.Identifiers.Select(identifier => new IdentifierRow(item.Name, identifier))]))];
            });
        }

        foreach (var group in Classes.Where(static group => group.Identifiers.Any(static row => !row.IsRead)))
        {
            await SendAsync(async () =>
            {
                var result = await requests.SendAsync(token => tools.ReadIdentifiersAsync(new ReadIdentifiersRequest { Class = group.Name }, token), CancellationToken.None);

                foreach (var (row, identifier) in group.Identifiers.Zip(result.Identifiers))
                {
                    row.Load(identifier);
                }
            });
        }
    }

    private async Task SendAsync(Func<Task> read)
    {
        try
        {
            await read();
        }
        catch (Exception exception) when (exception is ConnectionLostException or IOException or ObjectDisposedException)
        {
            // The window closes together with the connection
            return;
        }
        catch (RemoteRpcException exception)
        {
            LogReadingFailed(logger, exception);
            ErrorMessage = exception.Message;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    [LoggerMessage(LogLevel.Warning, "The reading of the identifiers failed")]
    private static partial void LogReadingFailed(ILogger logger, Exception exception);
}
