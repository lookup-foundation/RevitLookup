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

using System.IO.Pipes;
#if NET
using System.Runtime.Versioning;
#endif
using System.Security.Principal;

namespace RevitLookup.Contracts.Pipes;

/// <summary>
///     Connects to the named pipes of the current user.
/// </summary>
public static class PipeClient
{
    /// <summary>
    ///     Connects to a named pipe.
    /// </summary>
    /// <param name="pipeName">The name of the pipe.</param>
    /// <param name="timeout">The time to wait for the pipe.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the connected pipe.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="pipeName" /> is <see langword="null" /> or empty.</exception>
    /// <exception cref="TimeoutException">No pipe with this name accepts a connection within the timeout.</exception>
    /// <exception cref="UnauthorizedAccessException">The pipe belongs to another user.</exception>
    /// <remarks>The caller disposes the pipe.</remarks>
    public static async Task<NamedPipeClientStream> ConnectAsync(string pipeName, TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(pipeName);

#if NET
        // On Windows, CurrentUserOnly rejects the pipe of a process with another elevation of the same user
        var options = OperatingSystem.IsWindows() ? PipeOptions.Asynchronous : PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
#else
        const PipeOptions options = PipeOptions.Asynchronous;
#endif
        var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, options);

        try
        {
            await pipe.ConnectAsync((int)timeout.TotalMilliseconds, cancellationToken).ConfigureAwait(false);

            if (OperatingSystem.IsWindows())
            {
                ThrowIfNotOwnedByUser(pipe);
            }

            return pipe;
        }
        catch
        {
            await pipe.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

#if NET
    [SupportedOSPlatform("windows")]
#endif
    private static void ThrowIfNotOwnedByUser(NamedPipeClientStream pipe)
    {
        using var identity = WindowsIdentity.GetCurrent();

        if (pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) != identity.User)
        {
            throw new UnauthorizedAccessException("The pipe belongs to another user.");
        }
    }
}
