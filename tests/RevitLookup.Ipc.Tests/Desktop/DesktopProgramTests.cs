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
using RevitLookup.Contracts;
using RevitLookup.Contracts.Errors;
using RevitLookup.Ipc.Connections;
using RevitLookup.Ipc.Pipes;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Folders;
using RevitLookup.Testing.Sessions;
using RevitLookup.Testing.Telemetry;

namespace RevitLookup.Ipc.Tests.Desktop;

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
        using var process = Start(string.Empty);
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
    public async Task Connect_PipeClosedDuringHandshake_ExitsWithoutError(CancellationToken cancellationToken)
    {
        // Act
        var exitCode = await RunAsync(new FakeSession(), static server =>
        {
            server.Dispose();
            return Task.CompletedTask;
        }, cancellationToken);

        // Assert
        await Assert.That(exitCode).IsEqualTo(0);
    }

    [Test]
    public async Task Connect_DifferentMajorVersion_ExitsWithErrorAndWritesLog(CancellationToken cancellationToken)
    {
        // Arrange
        var mismatch = new ContractException(new ProtocolMismatchError { ProtocolVersion = "2.0", ProductVersion = "2028.0.0" });

        // Act
        var exitCode = await RunAsync(new FakeSession { Failure = mismatch }, async server => await server.Completion.WaitAsync(cancellationToken), cancellationToken);

        // Assert
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(Directory.GetFiles(_productFolder.LogPath)).HasSingleItem();
    }

    [Test]
    public async Task Run_WindowFails_ExitsWithErrorAndWritesFailureOnce(CancellationToken cancellationToken)
    {
        // Act
        var exitCode = await RunAsync(new FakeSession { RevitVersion = "Preview" }, async server => await server.Completion.WaitAsync(cancellationToken), cancellationToken);

        // Assert
        var records = await File.ReadAllLinesAsync(Directory.GetFiles(_productFolder.LogPath).Single(), cancellationToken);
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(records.Where(static record => record.Contains("[Error]") || record.Contains("[Critical]"))).HasSingleItem();
        await Assert.That(records).Contains(static record => record.StartsWith("System.FormatException", StringComparison.Ordinal));
    }

    [Test]
    public async Task Connect_ResourceOfPlayground_SendsLogUnderNameOfResource(CancellationToken cancellationToken)
    {
        // Arrange
        using var telemetry = new TelemetryEndpoint();
        (string Path, string Body) records = default;

        // Act
        await RunAsync(new FakeSession(), async server =>
        {
            records = await telemetry.ReceiveAsync("Connected to Revit", cancellationToken);
            server.Dispose();
        }, cancellationToken, telemetry);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(records.Path).IsEqualTo("/v1/logs");
            await Assert.That(records.Body).Contains("revit-addin-2027-desktop");
        }
    }

    private async Task<int> RunAsync(FakeSession session, Func<AddinServer, Task> useConnection, CancellationToken cancellationToken, TelemetryEndpoint? telemetry = null)
    {
        var pipeName = $"RevitLookup.Tests.{Guid.NewGuid():N}";
        using var pipe = PipeServer.Create(pipeName);
        using var process = Start(pipeName, telemetry);

        await pipe.WaitForConnectionAsync(cancellationToken);
        using var server = AddinServer.Open(pipe, new AddinContracts { Session = session }, NullLogger.Instance);
        await useConnection(server);
        await process.WaitForExitAsync(cancellationToken);

        return process.ExitCode;
    }

    private Process Start(string arguments, TelemetryEndpoint? telemetry = null)
    {
        var startInfo = new ProcessStartInfo(DesktopExecutable.Path, arguments)
        {
            UseShellExecute = false,
            Environment = { [ProductFolderOptions.NameVariable] = _productFolder.Name }
        };

        telemetry?.AddTo(startInfo.Environment, "revit-addin-2027");
        var process = Process.Start(startInfo)!;

        _processId = process.Id;

        return process;
    }
}
