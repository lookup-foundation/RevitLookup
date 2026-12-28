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
using System.Security.AccessControl;
using System.Security.Principal;
using RevitLookup.Contracts.Pipes;
using TUnit.Core.Enums;

namespace RevitLookup.Contracts.Tests.Pipes;

internal sealed class NamedPipeTests
{
    private readonly string _pipeName = $"RevitLookup.Tests.{Guid.NewGuid():N}";

    [Test]
    public async Task ConnectAsync_ExistingPipe_ExchangesData(CancellationToken cancellationToken)
    {
        // Arrange
        using var server = PipeServer.Create(_pipeName);
        var connection = server.WaitForConnectionAsync(cancellationToken);

        var buffer = new byte[1];

        // Act
        using var client = await PipeClient.ConnectAsync(_pipeName, TimeSpan.FromSeconds(10), cancellationToken);
        await connection;

        // On Windows, a write waits until the other end reads
        var reading = server.ReadExactlyAsync(buffer, cancellationToken);
        await client.WriteAsync(new byte[] { 42 }, cancellationToken);
        await reading;

        // Assert
        await Assert.That(buffer[0]).IsEqualTo((byte)42);
    }

    [Test]
    public async Task Create_SeveralConnections_ConnectsEachClient(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstServer = PipeServer.Create(_pipeName, maxConnections: 2);
        using var secondServer = PipeServer.Create(_pipeName, maxConnections: 2);
        var connections = Task.WhenAll(firstServer.WaitForConnectionAsync(cancellationToken), secondServer.WaitForConnectionAsync(cancellationToken));

        // Act
        using var firstClient = await PipeClient.ConnectAsync(_pipeName, TimeSpan.FromSeconds(10), cancellationToken);
        using var secondClient = await PipeClient.ConnectAsync(_pipeName, TimeSpan.FromSeconds(10), cancellationToken);

        // Assert
        await connections;
    }

    [Test]
    public async Task ConnectAsync_MissingPipe_ThrowsTimeoutException(CancellationToken cancellationToken)
    {
        await Assert.That(async () => await PipeClient.ConnectAsync(_pipeName, TimeSpan.FromMilliseconds(50), cancellationToken)).Throws<TimeoutException>();
    }

    [Test]
    [RunOn(OS.Windows)]
#if NET
    [SupportedOSPlatform("windows")]
#endif
    public async Task Create_Windows_GrantsAccessOnlyToCurrentUser()
    {
        // Arrange
        using var server = PipeServer.Create(_pipeName);
        using var identity = WindowsIdentity.GetCurrent();

        // Act
        var security = server.GetAccessControl();
        var rules = security.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier)).Cast<PipeAccessRule>().Select(rule => $"{rule.AccessControlType} {rule.IdentityReference.Value}");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(security.GetOwner(typeof(SecurityIdentifier))!.Value).IsEqualTo(identity.User!.Value);
            await Assert.That(rules).IsEquivalentTo([$"Allow {identity.User!.Value}"]);
        }
    }

#if NET
    [Test]
    [RunOn(OS.Linux)]
    [UnsupportedOSPlatform("windows")]
    public async Task Create_Linux_GrantsAccessOnlyToCurrentUser()
    {
        // Arrange
        using var server = PipeServer.Create(_pipeName);

        // Act
        var mode = File.GetUnixFileMode(Path.Combine(Path.GetTempPath(), $"CoreFxPipe_{_pipeName}"));

        // Assert
        await Assert.That(mode).IsEqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
#endif
}
