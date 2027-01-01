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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Ipc.Connections;

/// <summary>
///     Checks the version of the protocol before the session of the add-in receives the handshake.
/// </summary>
/// <param name="session">The session of the add-in.</param>
internal sealed class HandshakeSession(ISession session) : ISession
{
    private readonly TaskCompletionSource<bool> _handshake = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <inheritdoc />
    public event EventHandler<SessionState>? StateChanged
    {
        add => session.StateChanged += value;
        remove => session.StateChanged -= value;
    }

    /// <inheritdoc />
    public event EventHandler<OpenDocument>? UnitsChanged
    {
        add => session.UnitsChanged += value;
        remove => session.UnitsChanged -= value;
    }

    /// <inheritdoc />
    public event EventHandler<WindowRequest>? WindowRequested
    {
        add => session.WindowRequested += value;
        remove => session.WindowRequested -= value;
    }

    /// <summary>
    ///     Gets the task that completes after the first handshake and fails with its exception.
    /// </summary>
    public Task Handshake => _handshake.Task;

    /// <inheritdoc />
    public async Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (!ProtocolVersion.IsCompatible(request.ProtocolVersion))
            {
                throw new ContractException(new ProtocolMismatchError
                {
                    ProtocolVersion = ProtocolVersion.Current,
                    ProductVersion = ProductVersion.Current
                });
            }

            var result = await session.InitializeAsync(request, cancellationToken).ConfigureAwait(false);
            _handshake.TrySetResult(true);

            return result;
        }
        catch (Exception exception)
        {
            _handshake.TrySetException(exception);

            // The read prevents an unobserved exception if no caller waits for the task
            _ = _handshake.Task.Exception;
            throw;
        }
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return session.GetConfigurationAsync(cancellationToken);
    }
}
