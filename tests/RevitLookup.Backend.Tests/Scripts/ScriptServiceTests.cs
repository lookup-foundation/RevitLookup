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

#if NET
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Testing.Scripts;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Scripts;

internal sealed class ScriptServiceTests : IDisposable
{
    private readonly InspectionClient _client = new();
    private readonly ScriptService<SampleDocument> _scripts;
    private readonly FakeScriptTransactions _transactions;

    public ScriptServiceTests()
    {
        _transactions = new FakeScriptTransactions(_client.Elements);
        _scripts = ActivatorUtilities.CreateInstance<ScriptService<SampleDocument>>(_client.Services, _transactions, new ScriptReferences("2027", typeof(SampleDocument).Assembly));
    }

    [After(Test)]
    public void Dispose()
    {
        _scripts.Dispose();
        _client.Dispose();
    }

    [Test]
    public async Task GetReferences_RunningRevit_ReturnsItsFrameworkAndAssemblies(CancellationToken cancellationToken)
    {
        // Act
        var references = await _scripts.GetReferencesAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(references.TargetFramework).IsEqualTo($"net{Environment.Version.Major}.0{(OperatingSystem.IsWindows() ? "-windows" : string.Empty)}");
            await Assert.That(references.RevitVersion).IsEqualTo("2027");
            await Assert.That(references.AssemblyPaths).IsEquivalentTo([typeof(SampleDocument).Assembly.Location]);
            await Assert.That(references.DumpSource).Contains("Dump(");
        }
    }

    [Test]
    [Arguments(false, "start d:1,roll back d:1,dispose d:1")]
    [Arguments(true, "start d:1,assimilate d:1,dispose d:1")]
    public async Task Run_ChangedModel_EndsGroupByRequest(bool shouldCommit, string expectedCalls, CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("return 7;");

        // Act
        var outputs = await RunAsync(CreateRequest(script, shouldCommit), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo(expectedCalls);
            await Assert.That(outputs.Single()).IsEqualTo(new ExitOutput { ExitCode = 7, HasUndoneChanges = !shouldCommit });
        }
    }

    [Test]
    public async Task Run_UnchangedModel_HasNoUndoneChanges(CancellationToken cancellationToken)
    {
        // Arrange
        _transactions.HasChanges = false;
        using var script = CompiledScript.Create("return 0;");

        // Act
        var outputs = await RunAsync(CreateRequest(script), cancellationToken);

        // Assert
        await Assert.That(outputs.Single()).IsEqualTo(new ExitOutput { ExitCode = 0, HasUndoneChanges = false });
    }

    [Test]
    public async Task Run_ExceptionWithCommit_RollsBack(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("throw new InvalidOperationException(\"No walls\");");

        // Act
        var outputs = await RunAsync(CreateRequest(script, shouldCommit: true), cancellationToken);

        // Assert
        var expectedException = new ScriptExceptionInfo { Type = "System.InvalidOperationException", Message = "No walls", FilePath = script.SourcePath, LineNumber = 1 };

        using (Assert.Multiple())
        {
            await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo("start d:1,roll back d:1,dispose d:1");
            await Assert.That(outputs.Single()).IsEqualTo(new ExitOutput { ExitCode = 1, Exception = expectedException, HasUndoneChanges = true });
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Run_OpenTransaction_FailsWithUndoneChanges(bool shouldCommit, CancellationToken cancellationToken)
    {
        // Arrange
        _transactions.OpenTransactions.Add(_client.Document);
        using var script = CompiledScript.Create("return 0;");

        // Act
        var outputs = await RunAsync(CreateRequest(script, shouldCommit), cancellationToken);

        // Assert
        var expectedException = new ScriptExceptionInfo { Type = "System.InvalidOperationException", Message = "The script ended before its transaction. Commit the transaction and declare it with 'using'." };

        using (Assert.Multiple())
        {
            await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo("start d:1,dispose d:1");
            await Assert.That(outputs.Single()).IsEqualTo(new ExitOutput { ExitCode = 1, Exception = expectedException, HasUndoneChanges = true });
        }
    }

    [Test]
    public async Task Run_RejectedTransaction_ReturnsMessageOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        _transactions.RejectionMessage = "The wall is too short.";
        using var script = CompiledScript.Create("Console.Write(\"end\");");

        // Act
        var outputs = await RunAsync(CreateRequest(script, shouldCommit: true), cancellationToken);

        // Assert
        ScriptOutput[] expectedOutputs =
        [
            new FailureOutput { Text = "The wall is too short.", IsRolledBack = true },
            new TextOutput { Text = "end" },
            new ExitOutput { ExitCode = 0, HasUndoneChanges = false }
        ];

        await Assert.That(outputs).IsEquivalentTo(expectedOutputs, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_DumpOfScriptType_UnloadsScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 new Wall("W-1").Dump();
                                                 new[] { new Wall("W-1") }.Dump("Mark");

                                                 internal sealed record Wall(string Mark);
                                                 """);

        // Act
        var outputs = await RunAsync(CreateRequest(script), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(outputs.OfType<ObjectOutput>().SelectMany(static output => output.Objects).Select(static target => target.Members.Single(static member => member.Name == "Mark").Value!.Text)).IsEquivalentTo(["W-1", "W-1"]);
            await Assert.That(script.WaitForUnload()).IsTrue();
        }
    }

    [Test]
    public async Task Run_Document_ActivatesItBeforeScript(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Model.OpenDocument("d:2");
        using var script = CompiledScript.Create("return 0;");

        // Act
        await RunAsync(CreateRequest(script) with { DocumentId = "d:2" }, cancellationToken);

        // Assert
        await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo("activate d:2,start d:1,start d:2,roll back d:1,roll back d:2,dispose d:1,dispose d:2");
    }

    [Test]
    public async Task Run_ClosedDocument_StartsNoScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("return 0;");

        // Act
        var outputs = RunAsync(CreateRequest(script) with { DocumentId = "d:9" }, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await outputs).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That(exception!.Error).IsEqualTo(new DocumentClosedError());
            await Assert.That(_transactions.Calls).IsEmpty();
        }
    }

    [Test]
    public async Task Run_TwoScripts_RunOneAfterAnother(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("Console.Write(args[0]);");

        // Act
        var outputs = await Task.WhenAll(
            RunAsync(CreateRequest(script) with { Arguments = ["1"] }, cancellationToken),
            RunAsync(CreateRequest(script) with { Arguments = ["2"] }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo("start d:1,roll back d:1,dispose d:1,start d:1,roll back d:1,dispose d:1");
            await Assert.That(outputs[0][0]).IsEqualTo(new TextOutput { Text = "1" });
            await Assert.That(outputs[1][0]).IsEqualTo(new TextOutput { Text = "2" });
        }
    }

    [Test]
    public async Task Run_CanceledBeforeStart_StartsNoScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("return 0;");
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var outputs = ReadAsync(_scripts.RunAsync(CreateRequest(script), cancellation.Token));

        // Act
        await cancellation.CancelAsync();
        _client.RevitThread.RunAll();

        // Assert
        await Assert.That(async () => await outputs).Throws<OperationCanceledException>();
        await Assert.That(_transactions.Calls).IsEmpty();
    }

    [Test]
    public async Task Dispose_EndlessScript_RollsBackAndReleasesRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("while (true) { Console.WriteLine(\"line\"); }");
        await using var outputs = _scripts.RunAsync(CreateRequest(script, shouldCommit: true), cancellationToken).GetAsyncEnumerator(cancellationToken);
        var firstOutput = outputs.MoveNextAsync();
        var revit = Task.Run(_client.RevitThread.RunAll, cancellationToken);
        await firstOutput;

        // Act
        _scripts.Dispose();
        await revit.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(_transactions.Calls[^1]).IsEqualTo("dispose d:1");
        await Assert.That(_transactions.Calls).DoesNotContain("assimilate d:1");
    }

    private async Task<List<ScriptOutput>> RunAsync(RunScriptRequest request, CancellationToken cancellationToken)
    {
        var outputs = ReadAsync(_scripts.RunAsync(request, cancellationToken));
        _client.RevitThread.RunAll();

        return await outputs;
    }

    private static async Task<List<ScriptOutput>> ReadAsync(IAsyncEnumerable<ScriptOutput> outputs)
    {
        var items = new List<ScriptOutput>();

        await foreach (var output in outputs)
        {
            items.Add(output);
        }

        return items;
    }

    private static RunScriptRequest CreateRequest(CompiledScript script, bool shouldCommit = false)
    {
        return new RunScriptRequest { AssemblyPath = script.AssemblyPath, Arguments = [], ShouldCommit = shouldCommit, MaxItemCount = 30, MaxTextLength = 80 };
    }
}
#endif
