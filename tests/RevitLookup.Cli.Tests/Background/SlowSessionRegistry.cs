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

using RevitLookup.Contracts.Background;

namespace RevitLookup.Cli.Tests.Background;

/// <summary>
///     Represents a registry whose connection needs time to close.
/// </summary>
internal sealed class SlowSessionRegistry : ISessionRegistry, IDisposable
{
    private readonly TaskCompletionSource _opening = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    ///     Gets the task that completes when a connection opens.
    /// </summary>
    public Task Opened => _opening.Task;

    /// <summary>
    ///     Gets a value indicating whether the connection is closed.
    /// </summary>
    public bool IsClosed { get; private set; }

    /// <summary>
    ///     Reports the open connection.
    /// </summary>
    /// <returns>This registry.</returns>
    public ISessionRegistry Open()
    {
        _opening.SetResult();

        return this;
    }

    /// <inheritdoc />
    public Task RegisterAsync(RegisterSessionRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task<ListSessionsResult> ListAsync(ListSessionsRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task ConnectAsync(ConnectSessionRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Thread.Sleep(TimeSpan.FromMilliseconds(100));
        IsClosed = true;
    }
}
