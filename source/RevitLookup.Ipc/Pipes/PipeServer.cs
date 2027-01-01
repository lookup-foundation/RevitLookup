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
using System.Security.AccessControl;
using System.Security.Principal;

namespace RevitLookup.Ipc.Pipes;

/// <summary>
///     Creates named pipes that accept only the current user.
/// </summary>
public static class PipeServer
{
    /// <summary>
    ///     Creates a random name, which only the client that receives it connects to.
    /// </summary>
    /// <returns>The name of a pipe.</returns>
    public static string CreateName()
    {
        return $"RevitLookup.{Guid.NewGuid():N}";
    }

    /// <summary>
    ///     Creates a named pipe that accepts one connection.
    /// </summary>
    /// <param name="pipeName">The name of the pipe.</param>
    /// <param name="maxConnections">The maximum number of pipes with the same name.</param>
    /// <returns>The pipe, which waits for its client.</returns>
    /// <exception cref="ArgumentException"><paramref name="pipeName" /> is <see langword="null" /> or empty.</exception>
    /// <remarks>The caller disposes the pipe.</remarks>
    public static NamedPipeServerStream Create(string pipeName, int maxConnections = 1)
    {
        ArgumentException.ThrowIfNullOrEmpty(pipeName);

#if NET
        if (!OperatingSystem.IsWindows())
        {
            return new NamedPipeServerStream(pipeName, PipeDirection.InOut, maxConnections, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        }

#endif
        // The Administrators group is the default owner of an object that an elevated process creates
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;

        var security = new PipeSecurity();
        security.SetOwner(user);
        security.AddAccessRule(new PipeAccessRule(user, PipeAccessRights.FullControl, AccessControlType.Allow));

#if NET
        return NamedPipeServerStreamAcl.Create(pipeName, PipeDirection.InOut, maxConnections, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, inBufferSize: 0, outBufferSize: 0, security);
#else
        return new NamedPipeServerStream(pipeName, PipeDirection.InOut, maxConnections, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, inBufferSize: 0, outBufferSize: 0, security);
#endif
    }
}
