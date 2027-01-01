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

using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Errors;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Tests.Sessions;

internal sealed class RequestRunnerTests
{
    private readonly RequestRunner _runner = new(NullLogger<RequestRunner>.Instance);

    [Test]
    public async Task RunAsync_ErrorOfAddin_ShowsMessageWithoutReload(CancellationToken cancellationToken)
    {
        // Arrange
        await _runner.ReadAsync(static _ => throw CreateError(), cancellationToken);

        // Act
        var isSuccessful = await _runner.RunAsync(static _ => throw CreateError(), cancellationToken, static _ => "The command is not available");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isSuccessful).IsFalse();
            await Assert.That(_runner.ErrorMessage).IsEqualTo("The command is not available");
            await Assert.That(_runner.CanReload).IsFalse();
        }
    }

    [Test]
    public async Task ReadAsync_ErrorOfAddin_ShowsMessageUntilItIsClosed(CancellationToken cancellationToken)
    {
        // Act
        var isSuccessful = await _runner.ReadAsync(static _ => throw CreateError(), cancellationToken);
        await _runner.RunAsync(static _ => Task.CompletedTask, cancellationToken);
        var message = _runner.ErrorMessage;
        var canReload = _runner.CanReload;
        _runner.CloseErrorCommand.Execute(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isSuccessful).IsFalse();
            await Assert.That(message).IsEqualTo("The element is deleted.");
            await Assert.That(canReload).IsTrue();
            await Assert.That(_runner.ErrorMessage).IsNull();
        }
    }

    [Test]
    public async Task RunAsync_ClosedConnection_FailsWithoutMessage(CancellationToken cancellationToken)
    {
        // Act
        var isSuccessful = await _runner.RunAsync(static _ => throw new ConnectionLostException(), cancellationToken);

        // Assert
        await Assert.That(isSuccessful).IsFalse();
        await Assert.That(_runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task RunAsync_CanceledOperation_IsNoFailure()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();

        // Act
        var running = _runner.RunAsync(static token => Task.Delay(Timeout.Infinite, token), cancellation.Token);
        await cancellation.CancelAsync();

        // Assert
        await Assert.That(await running).IsTrue();
        await Assert.That(_runner.ErrorMessage).IsNull();
    }

    private static RemoteInvocationException CreateError()
    {
        return new RemoteInvocationException("The request failed.", errorCode: 0, errorData: null, new ObjectDeletedError { ObjectIds = ["1"] });
    }
}
