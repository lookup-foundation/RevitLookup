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

using System.Threading.Channels;
using Microsoft.Extensions.Logging.Abstractions;
using Nerdbank.Streams;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tests.Scripts;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Scripts;

internal sealed class EmulatedScriptsTests : IDisposable
{
    private const long Wall = 875211;
    private const string ParameterName = "Comments";

    private const string WriteSource = """
                                       using RevitLookup.Playground.Revit.Scripts;
                                       return EmulatedModel.SetParameter(875211, "Comments", args.Length > 0 ? args[0] : "Checked") ? 0 : 3;
                                       """;

    private readonly EmulatedAddin _addin = new(2027, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
    private readonly AddinClient _client;
    private readonly AddinServer _server;

    public EmulatedScriptsTests()
    {
        (_server, _client) = Connect(_addin);
    }

    private string? Comments => _addin.Revit.Run(() => _addin.Revit.Session.ActiveDocument!.FindElement(Wall)!.Parameters.Single(static parameter => parameter.Name == ParameterName).ValueText);

    [Before(Test)]
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await _client.InitializeAsync(cancellationToken);
    }

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
    }

    [Test]
    public async Task Run_ChangedParameterWithoutCommit_DoesNotChangeModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create(WriteSource);

        // Act
        var outputs = await RunAsync(CreateRequest(script), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(outputs.Single()).IsEqualTo(new ExitOutput { ExitCode = 0, HasUndoneChanges = true });
            await Assert.That(Comments).IsNull();
        }
    }

    [Test]
    public async Task Run_ChangedParameterWithCommit_ChangesModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create(WriteSource);

        // Act
        var outputs = await RunAsync(CreateRequest(script) with { Arguments = ["Second floor"], ShouldCommit = true }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(outputs.Single()).IsEqualTo(new ExitOutput { ExitCode = 0, HasUndoneChanges = false });
            await Assert.That(Comments).IsEqualTo("Second floor");
        }
    }

    [Test]
    public async Task Run_ExceptionWithCommit_DoesNotChangeModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 using RevitLookup.Playground.Revit.Scripts;
                                                 EmulatedModel.SetParameter(875211, "Comments", "First");
                                                 EmulatedModel.SetParameter(875211, "Comments", "Second");
                                                 EmulatedModel.GetElement(1);
                                                 """);

        // Act
        var outputs = await RunAsync(CreateRequest(script) with { ShouldCommit = true }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(outputs.Single()).IsEqualTo(new ExitOutput
            {
                ExitCode = 1,
                Exception = new ScriptException { Type = "System.ArgumentException", Message = "The document has no element '1'.", FilePath = script.SourcePath, LineNumber = 4 },
                HasUndoneChanges = true
            });

            await Assert.That(Comments).IsNull();
        }
    }

    [Test]
    public async Task Run_RejectedTransaction_ReturnsMessageOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        _addin.Revit.Session.ShouldRejectTransactions = true;
        using var script = CompiledScript.Create(WriteSource);

        // Act
        var outputs = await RunAsync(CreateRequest(script) with { ShouldCommit = true }, cancellationToken);

        // Assert
        ScriptOutput[] expectedOutputs = [new FailureOutput { Text = "Can't keep elements joined.", IsRolledBack = true }, new ExitOutput { ExitCode = 3, HasUndoneChanges = false }];
        await Assert.That(outputs).IsEquivalentTo(expectedOutputs, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_Dump_PrintsMembersOfSampleElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 using RevitLookup.Playground.Revit.Scripts;
                                                 EmulatedModel.GetElement(875211).Dump();
                                                 EmulatedModel.GetElements("Walls").Dump("Id", "Parameters['Comments']");
                                                 "text".Dump();
                                                 """);

        // Act
        var outputs = await RunAsync(CreateRequest(script) with { MaxItemCount = 3 }, cancellationToken);
        var objects = outputs.OfType<ObjectOutput>().ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(objects).Count().IsEqualTo(3);
            await Assert.That(objects[0].Objects.Single().Path).IsEqualTo("875211");
            await Assert.That(objects[0].Objects.Single().Members).Count().IsEqualTo(3);
            await Assert.That(objects[0].Objects.Single().MemberCount).IsGreaterThan(3);
            await Assert.That(((CollectionValue)objects[1].Value).ItemCount).IsEqualTo(412);
            await Assert.That(objects[1].Objects).Count().IsEqualTo(3);
            await Assert.That(objects[1].Objects).All(static target => target.Members is [{ Name: "Id" }, { Name: "Comments" }]);
            await Assert.That(objects[2].Value).IsEqualTo(new TextValue { Text = "text" });
        }
    }

    [Test]
    public async Task Run_DumpOfMissingMember_FailsAtLineOfScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 using RevitLookup.Playground.Revit.Scripts;
                                                 EmulatedModel.GetElement(875211).Dump("Missing");
                                                 """);

        // Act
        var outputs = await RunAsync(CreateRequest(script), cancellationToken);

        // Assert
        var exit = (ExitOutput)outputs.Single();

        using (Assert.Multiple())
        {
            await Assert.That(exit.Exception!.Message).Contains("Missing");
            await Assert.That(exit.Exception.LineNumber).IsEqualTo(2);
        }
    }

    [Test]
    public async Task Run_TwoClients_RunOneAfterAnother(CancellationToken cancellationToken)
    {
        // Arrange
        var (secondServer, secondClient) = Connect(_addin);
        using var server = secondServer;
        using var client = secondClient;
        await client.InitializeAsync(cancellationToken);
        using var script = CompiledScript.Create("""
                                                 using RevitLookup.Playground.Revit.Scripts;
                                                 for (var i = 0; i < 100; i++)
                                                 {
                                                     EmulatedModel.SetParameter(875211, "Comments", args[0]);
                                                     EmulatedModel.GetElement(875211).Dump("Parameters['Comments']");
                                                 }
                                                 """);

        // Act
        var outputs = await Task.WhenAll(
            ReadAsync(_client.Scripts.RunAsync(CreateRequest(script) with { Arguments = ["1"] }, cancellationToken), cancellationToken),
            ReadAsync(client.Scripts.RunAsync(CreateRequest(script) with { Arguments = ["2"] }, cancellationToken), cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(outputs[0].OfType<ObjectOutput>().Select(static output => output.Objects[0].Members[0].Value!.Text)).All(static text => text == "1");
            await Assert.That(outputs[1].OfType<ObjectOutput>().Select(static output => output.Objects[0].Members[0].Value!.Text)).All(static text => text == "2");
            await Assert.That(Comments).IsNull();
        }
    }

    [Test]
    public async Task Run_ClosedConnection_EndsScriptAndUndoesChanges(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 using RevitLookup.Playground.Revit.Scripts;
                                                 EmulatedModel.SetParameter(875211, "Comments", "Checked");
                                                 while (true)
                                                 {
                                                     Console.WriteLine("line");
                                                 }
                                                 """);

        var outputs = _client.Scripts.RunAsync(CreateRequest(script) with { ShouldCommit = true }, cancellationToken).GetAsyncEnumerator(cancellationToken);
        await outputs.MoveNextAsync();

        // Act
        _client.Dispose();
        await _server.Completion.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(Comments).IsNull();
    }

    [Test]
    public async Task Run_LongScript_WindowReceivesReasonUntilItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        using var script = CompiledScript.Create("""
                                                 Console.WriteLine("started");
                                                 while (!File.Exists(args[0])) Thread.Sleep(10);
                                                 """);
        var endPath = Path.Combine(Path.GetDirectoryName(script.AssemblyPath)!, "end");
        var reasons = Channel.CreateUnbounded<WaitReason?>();
        connection.Client.Session.StateChanged += (_, state) => reasons.Writer.TryWrite(state.WaitReason);
        await using var outputs = connection.Client.Scripts.RunAsync(CreateRequest(script) with { Arguments = [endPath] }, cancellationToken).GetAsyncEnumerator(cancellationToken);
        await outputs.MoveNextAsync();

        // Act
        var request = connection.OpenAsync("Document", cancellationToken);
        while (!reasons.Reader.TryPeek(out _))
        {
            connection.TimeProvider.Advance(TimeSpan.FromSeconds(1));
            await Task.Yield();
        }

        await File.WriteAllTextAsync(endPath, "", cancellationToken);
        while (await outputs.MoveNextAsync())
        {
        }

        // The clock of the test can also exceed the time limit of the request
        await ((Task)request).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(await reasons.Reader.ReadAsync(cancellationToken)).IsEqualTo(WaitReason.ScriptActive);
            await Assert.That(await reasons.Reader.ReadAsync(cancellationToken)).IsNull();
        }
    }

    [Test]
    public async Task Run_ClosedDocument_StartsNoScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create(WriteSource);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => RunAsync(CreateRequest(script) with { DocumentId = "d:9" }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new DocumentClosedError());
    }

    [Test]
    [Arguments(2024, false)]
    [Arguments(2025, true)]
    public async Task CreateCommandContracts_RevitVersion_RunsScriptsFrom2025(int revitVersion, bool canRunScripts, CancellationToken cancellationToken)
    {
        // Arrange
        var addin = new EmulatedAddin(revitVersion, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);

        // Act
        var contracts = addin.CreateCommandContracts();
        var session = await contracts.Session.InitializeAsync(new InitializeRequest { ProtocolVersion = ProtocolVersion.Current, ProductVersion = ProductVersion.Current }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(contracts.Scripts is not null).IsEqualTo(canRunScripts);
            await Assert.That(session.Capabilities.Contains(RevitCapability.Scripts)).IsEqualTo(canRunScripts);
        }
    }

    private static (AddinServer Server, AddinClient Client) Connect(EmulatedAddin addin)
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();

        return (AddinServer.Open(addinStream, addin.CreateCommandContracts(), NullLogger.Instance), AddinClient.Open(clientStream, NullLogger.Instance));
    }

    private static RunScriptRequest CreateRequest(CompiledScript script)
    {
        return new RunScriptRequest { AssemblyPath = script.AssemblyPath, Arguments = [], ShouldCommit = false, MaxItemCount = 30, MaxTextLength = 80 };
    }

    private static async Task<List<ScriptOutput>> ReadAsync(IAsyncEnumerable<ScriptOutput> outputs, CancellationToken cancellationToken)
    {
        return await outputs.ToListAsync(cancellationToken);
    }

    private Task<List<ScriptOutput>> RunAsync(RunScriptRequest request, CancellationToken cancellationToken)
    {
        return ReadAsync(_client.Scripts.RunAsync(request, cancellationToken), cancellationToken);
    }
}
