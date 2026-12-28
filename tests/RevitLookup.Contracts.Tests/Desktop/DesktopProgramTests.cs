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

using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Pipes;
using RevitLookup.Contracts.Tests.Connections;

namespace RevitLookup.Contracts.Tests.Desktop;

internal sealed class DesktopProgramTests
{
    private readonly TestProductFolder _productFolder = new();
    private int? _processId;

    [After(Test)]
    public async Task DeleteProductFolderAsync()
    {
        using var process = TestProductFolder.FindProcess(_processId);
        await _productFolder.DeleteAsync(process);
    }

    [Test]
    public async Task Start_WithoutPipeName_ExitsWithUsageError(CancellationToken cancellationToken)
    {
        // Act
        using var process = Start("");
        await process.WaitForExitAsync(cancellationToken);

        // Assert
        await Assert.That(process.ExitCode).IsEqualTo(2);
    }

    [Test]
    public async Task Connect_ClosedPipe_ExitsWithoutError(CancellationToken cancellationToken)
    {
        // Act
        var exitCode = await RunAsync(new FakeSession(), async server =>
        {
            await server.Handshake.WaitAsync(cancellationToken);
            server.Dispose();
        }, cancellationToken);

        // Assert
        await Assert.That(exitCode).IsEqualTo(0);
    }

    [Test]
    public async Task Connect_DifferentMajorVersion_ClosesConnectionAndExitsWithError(CancellationToken cancellationToken)
    {
        // Arrange
        var mismatch = new ContractException(new ProtocolMismatchError { ProtocolVersion = "2.0", ProductVersion = "2028.0.0" });

        // Act
        var exitCode = await RunAsync(new FakeSession { Failure = mismatch }, async server => await server.Completion.WaitAsync(cancellationToken), cancellationToken);

        // Assert
        await Assert.That(exitCode).IsEqualTo(1);
    }

    private async Task<int> RunAsync(FakeSession session, Func<AddinServer, Task> useConnection, CancellationToken cancellationToken)
    {
        var pipeName = $"RevitLookup.Tests.{Guid.NewGuid():N}";
        using var pipe = PipeServer.Create(pipeName);
        using var process = Start(pipeName);

        await pipe.WaitForConnectionAsync(cancellationToken);
        using var server = AddinServer.Open(pipe, new AddinContracts { Session = session }, NullLogger.Instance);
        await useConnection(server);
        await process.WaitForExitAsync(cancellationToken);

        return process.ExitCode;
    }

    private Process Start(string arguments)
    {
        var process = Process.Start(new ProcessStartInfo(DesktopExecutable.Path, arguments)
        {
            UseShellExecute = false,
            Environment = { [ProductFolderOptions.NameVariable] = _productFolder.Name }
        })!;

        _processId = process.Id;

        return process;
    }
}
