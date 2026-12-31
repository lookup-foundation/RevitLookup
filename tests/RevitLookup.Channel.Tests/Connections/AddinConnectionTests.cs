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
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Nerdbank.Streams;
using RevitLookup.Channel.Connections;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Testing.Sessions;
using RevitLookup.Testing.Threading;
using StreamJsonRpc;
using TUnit.Assertions.Enums;

namespace RevitLookup.Channel.Tests.Connections;

internal sealed class AddinConnectionTests
{
    private static readonly FindElementsRequest AllElements = new() { Conditions = [], Skip = 0, Take = 20 };
    private static readonly RunScriptRequest Script = new() { AssemblyPath = "check-walls.dll", Arguments = [], ShouldCommit = false, MaxItemCount = 30, MaxTextLength = 80 };

    [Test]
    public async Task Initialize_SameMajorVersion_ReturnsStateOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = Connect(new AddinContracts { Session = new FakeSession() });

        // Act
        var result = await connection.Client.InitializeAsync(cancellationToken);
        await connection.Server.Handshake.WaitAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.RevitVersion).IsEqualTo("2027");
            await Assert.That(result.Capabilities).IsEquivalentTo([RevitCapability.UserInterface]);
            await Assert.That(result.Documents).IsEquivalentTo([new OpenDocument { Id = "d:1", Name = "Tower.rvt", IsActive = true }]);
        }
    }

    [Test]
    [Arguments("2.0")]
    [Arguments("0.9")]
    [Arguments("latest")]
    public async Task Initialize_DifferentMajorVersion_FailsInBothProcesses(string protocolVersion, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = Connect(new AddinContracts { Session = new FakeSession() });

        // Act
        var exception = await Assert.That(async () => await connection.Client.Session.InitializeAsync(new InitializeRequest { ProtocolVersion = protocolVersion, ProductVersion = "2028.0.0" }, cancellationToken)).Throws<RemoteInvocationException>();

        // Assert
        var expectedError = new ProtocolMismatchError { ProtocolVersion = ProtocolVersion.Current, ProductVersion = ProductVersion.Current };
        using (Assert.Multiple())
        {
            await Assert.That(exception!.DeserializedErrorData).IsEqualTo(expectedError);
            await Assert.That(async () => await connection.Server.Handshake.WaitAsync(cancellationToken)).Throws<ContractException>();
        }
    }

    [Test]
    public async Task Initialize_FailedHandshake_ClosesConnection(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = Connect(new AddinContracts { Session = new FakeSession { Failure = new InvalidOperationException("Revit is closing.") } });

        // Act
        await Assert.That(async () => await connection.Client.InitializeAsync(cancellationToken)).Throws<RemoteInvocationException>();

        // Assert
        await connection.Server.Completion.WaitAsync(cancellationToken);
    }

    [Test]
    public async Task Initialize_FailedHandshakeWithoutReader_LeavesNoUnobservedException(CancellationToken cancellationToken)
    {
        // Arrange
        const string message = "Revit is closing during the handshake.";
        var logger = new FakeLogger();

        // Act
        var exceptions = await UnobservedExceptions.CollectAsync(message, async () =>
        {
            using var connection = Connect(new AddinContracts { Session = new FakeSession { Failure = new InvalidOperationException(message) } }, logger);
            await Assert.That(async () => await connection.Client.InitializeAsync(cancellationToken)).Throws<RemoteInvocationException>();
            await connection.Server.Completion.WaitAsync(cancellationToken);

            return new WeakReference(connection.Server.Handshake);
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exceptions).IsEmpty();
            await Assert.That(logger.Collector.GetSnapshot().Where(record => record.Message.Contains(message))).HasSingleItem().Because("the log of the connection contains the exception");
        }
    }

    [Test]
    public async Task StateChanged_BrokenPipe_LeavesNoUnobservedException(CancellationToken cancellationToken)
    {
        // Arrange
        const string message = "The window process ended during the notification.";
        var logger = new FakeLogger();

        // Act
        var exceptions = await UnobservedExceptions.CollectAsync(message, () =>
        {
            var exception = new IOException(message);
            var stream = new MonitoringStream(FullDuplexStream.CreatePair().Item1);
            stream.WillWriteAny += (_, _) => throw exception;
            var session = new FakeSession();
            using var server = AddinServer.Open(stream, new AddinContracts { Session = session }, logger);
            session.ChangeState(new SessionState { Documents = [], BackgroundColor = "#FFFFFF" });

            return Task.FromResult(new WeakReference(exception));
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exceptions).IsEmpty();
            await Assert.That(logger.Collector.GetSnapshot().Where(record => record.Message.Contains(message))).IsNotEmpty().Because("the log of the connection contains the exception");
        }
    }

    [Test]
    [MethodDataSource(nameof(Errors))]
    public async Task Request_RejectedByAddin_FailsWithTypedError(ContractError error, int code, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = Connect(new AddinContracts { Session = new FakeSession(), Search = new FakeSearch { Failure = new ContractException(error) } });

        // Act
        var exception = await Assert.That(async () => await connection.Client.Search.FindAsync(AllElements, cancellationToken)).Throws<RemoteInvocationException>();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exception!.ErrorCode).IsEqualTo(code);
            await Assert.That(exception.DeserializedErrorData?.GetType()).IsEqualTo(error.GetType());
        }
    }

    [Test]
    public async Task Request_ContractWithoutImplementation_Fails(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = Connect(new AddinContracts { Session = new FakeSession() });

        // Assert
        await Assert.That(async () => await connection.Client.Search.FindAsync(AllElements, cancellationToken)).Throws<RemoteMethodNotFoundException>();
    }

    [Test]
    public async Task Request_CanceledByClient_IsCanceledInAddin(CancellationToken cancellationToken)
    {
        // Arrange
        var search = new FakeSearch();
        using var connection = Connect(new AddinContracts { Session = new FakeSession(), Search = search });
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var request = connection.Client.Search.FindAsync(AllElements, cancellation.Token);
        await search.Started.WaitAsync(cancellationToken);

        // Act
        cancellation.Cancel();

        // Assert
        await search.Canceled.WaitAsync(cancellationToken);
        await Assert.That(async () => await request).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Request_AddinClosesConnection_Fails(CancellationToken cancellationToken)
    {
        // Arrange
        var search = new FakeSearch();
        using var connection = Connect(new AddinContracts { Session = new FakeSession(), Search = search });

        var request = connection.Client.Search.FindAsync(AllElements, cancellationToken);
        await search.Started.WaitAsync(cancellationToken);

        // Act
        connection.Server.Dispose();

        // Assert
        await Assert.That(async () => await request).Throws<ConnectionLostException>();
        await connection.Client.Completion.WaitAsync(cancellationToken);
    }

    [Test]
    public async Task Request_ClientClosesConnection_IsCanceledInAddin(CancellationToken cancellationToken)
    {
        // Arrange
        var search = new FakeSearch();
        using var connection = Connect(new AddinContracts { Session = new FakeSession(), Search = search });

        var request = connection.Client.Search.FindAsync(AllElements, cancellationToken);
        await search.Started.WaitAsync(cancellationToken);

        // Act
        connection.Client.Dispose();

        // Assert
        await search.Canceled.WaitAsync(cancellationToken);
        await connection.Server.Completion.WaitAsync(cancellationToken);
        await Assert.That(async () => await request).Throws<ConnectionLostException>();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Completion_ClosedConnection_DisposesTheOwner(bool isClosedByClient, CancellationToken cancellationToken)
    {
        // Arrange
        var search = new FakeSearch();
        using var connection = Connect(new AddinContracts { Session = new FakeSession(), Search = search, Owner = search });

        // Act
        if (isClosedByClient)
        {
            connection.Client.Dispose();
        }
        else
        {
            connection.Server.Dispose();
        }

        // Assert
        await search.Disposed.WaitAsync(cancellationToken);
        await connection.Server.Completion.WaitAsync(cancellationToken);
    }

    [Test]
    public async Task StateChanged_RaisedInAddin_IsRaisedInClient(CancellationToken cancellationToken)
    {
        // Arrange
        var session = new FakeSession();
        using var connection = Connect(new AddinContracts { Session = session });

        var received = new TaskCompletionSource<SessionState>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Client.Session.StateChanged += (_, state) => received.TrySetResult(state);

        // Act
        session.ChangeState(new SessionState { Documents = [], WaitReason = WaitReason.DialogOpen, BackgroundColor = "#FFFFFF" });

        // Assert
        var state = await received.Task.WaitAsync(cancellationToken);
        await Assert.That(state.WaitReason).IsEqualTo(WaitReason.DialogOpen);
    }

    [Test]
    public async Task UnitsChanged_RaisedInAddin_IsRaisedInClient(CancellationToken cancellationToken)
    {
        // Arrange
        var session = new FakeSession();
        using var connection = Connect(new AddinContracts { Session = session });

        var received = new TaskCompletionSource<OpenDocument>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Client.Session.UnitsChanged += (_, document) => received.TrySetResult(document);

        // Act
        session.ChangeUnits(new OpenDocument { Id = "d:1", Name = "Tower.rvt", IsActive = true });

        // Assert
        var document = await received.Task.WaitAsync(cancellationToken);
        await Assert.That(document.Id).IsEqualTo("d:1");
    }

    [Test]
    public async Task WindowRequested_RaisedInAddin_IsRaisedInClient(CancellationToken cancellationToken)
    {
        // Arrange
        var session = new FakeSession();
        using var connection = Connect(new AddinContracts { Session = session });

        var received = new TaskCompletionSource<WindowRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Client.Session.WindowRequested += (_, request) => received.TrySetResult(request);

        // Act
        session.RequestWindow(new WindowRequest { DocumentId = "d:1", ObjectIds = ["o:41"] });

        // Assert
        var request = await received.Task.WaitAsync(cancellationToken);
        await Assert.That(request.DocumentId).IsEqualTo("d:1");
        await Assert.That(request.ObjectIds).IsEquivalentTo(["o:41"]);
    }

#if NET
    [Test]
    public async Task RunScript_SeveralOutputs_ArriveInOrder(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = Connect(new AddinContracts { Session = new FakeSession(), Scripts = new FakeScripts(lineCount: 3) });
        var outputs = new List<ScriptOutput>();

        // Act
        await foreach (var output in connection.Client.Scripts.RunAsync(Script, cancellationToken))
        {
            outputs.Add(output);
        }

        // Assert
        ScriptOutput[] expectedOutputs = [new TextOutput { Text = "1" }, new TextOutput { Text = "2" }, new TextOutput { Text = "3" }, new ExitOutput { ExitCode = 0, HasUndoneChanges = false }];
        await Assert.That(outputs).IsEquivalentTo(expectedOutputs, CollectionOrdering.Matching);
    }

    [Test]
    public async Task RunScript_ClientEndsEnumeration_StopsEndlessScript(CancellationToken cancellationToken)
    {
        // Arrange
        var scripts = new FakeScripts(lineCount: int.MaxValue);
        using var connection = Connect(new AddinContracts { Session = new FakeSession(), Scripts = scripts });

        // Act
        await foreach (var _ in connection.Client.Scripts.RunAsync(Script, cancellationToken))
        {
            break;
        }

        await scripts.Ended.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(scripts.PrintedLineCount).IsEqualTo(1).Because("the script prints the next line when the client requests it");
    }

    [Test]
    public async Task RunScript_RejectedByAddin_FailsWithTypedError(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = Connect(new AddinContracts { Session = new FakeSession(), Scripts = new FakeScripts(lineCount: 0) { Failure = new ContractException(new DocumentClosedError()) } });
        await using var outputs = connection.Client.Scripts.RunAsync(Script, cancellationToken).GetAsyncEnumerator(cancellationToken);

        // Act
        var exception = await Assert.That(async () => await outputs.MoveNextAsync()).Throws<RemoteInvocationException>();

        // Assert
        await Assert.That(exception!.DeserializedErrorData).IsEqualTo(new DocumentClosedError());
    }
#endif

    /// <summary>
    ///     Returns the errors with their codes.
    /// </summary>
    public static IEnumerable<(ContractError Error, int Code)> Errors()
    {
        yield return (new ProtocolMismatchError { ProtocolVersion = "1.0", ProductVersion = "2027.1.0" }, 1000);
        yield return (new RequestTimeoutError { WaitReason = WaitReason.DialogOpen }, 1001);
        yield return (new ObjectDeletedError { ObjectIds = ["o:42"] }, 1002);
        yield return (new DocumentClosedError(), 1003);
        yield return (new NotFoundError { MissingPart = "WallTypes" }, 1004);
        yield return (new RevitRejectedError { Messages = ["The walls overlap."] }, 1005);
        yield return (new InvalidArgumentError { ParameterName = "index", Message = "Enter a GUID." }, 1006);
    }

    private static Connection Connect(AddinContracts contracts, ILogger? logger = null)
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();

        return new Connection(AddinServer.Open(addinStream, contracts, logger ?? NullLogger.Instance), AddinClient.Open(clientStream, NullLogger.Instance));
    }

    private sealed record Connection(AddinServer Server, AddinClient Client) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            Client.Dispose();
            Server.Dispose();
        }
    }
}
