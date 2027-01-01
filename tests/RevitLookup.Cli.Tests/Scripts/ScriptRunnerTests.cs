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

using System.Runtime.CompilerServices;
using System.Text.Json;
using RevitLookup.Cli.Mcp;
using RevitLookup.Cli.Scripts;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Serialization;
using StreamJsonRpc;

namespace RevitLookup.Cli.Tests.Scripts;

internal sealed class ScriptRunnerTests
{
    private static readonly RunScriptRequest Request = new() { AssemblyPath = "check-walls.dll", Arguments = [], ShouldCommit = false, MaxItemCount = 30, MaxTextLength = 80 };

    [Test]
    public async Task Run_OutputOfUnknownKind_PrintsOnlyOtherOutputs(CancellationToken cancellationToken)
    {
        // Arrange
        await using var output = new StringWriter();
        await using var error = new StringWriter();
        var scripts = new FakeScripts("""{"kind":"text","text":"42 walls"}""", """{"kind":"hologram","text":"Tower"}""", """{"kind":"exit","exitCode":3,"hasUndoneChanges":false}""");

        // Act
        var result = await new ScriptRunner(scripts, ModelServer.Syntax, output, error).RunAsync(Request, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(3);
            await Assert.That(output.ToString()).IsEqualTo("42 walls");
            await Assert.That(error.ToString()).IsEmpty();
        }
    }

    [Test]
    public async Task Run_WarningOfRevit_PrintsItWithoutRollback(CancellationToken cancellationToken)
    {
        // Arrange
        await using var output = new StringWriter();
        await using var error = new StringWriter();
        var scripts = new FakeScripts("""{"kind":"failure","text":"Elements have duplicate values.","isRolledBack":false}""", """{"kind":"exit","exitCode":0,"hasUndoneChanges":false}""");

        // Act
        await new ScriptRunner(scripts, ModelServer.Syntax, output, error).RunAsync(Request, cancellationToken);

        // Assert
        await Assert.That(error.ToString()).IsEqualTo($"Warning: Elements have duplicate values.{Environment.NewLine}");
    }

    [Test]
    public async Task Run_RejectedOutput_ReturnsExitCodeAndCause(CancellationToken cancellationToken)
    {
        // Arrange
        await using var output = new FullDiskWriter();
        await using var error = new StringWriter();
        var scripts = new FakeScripts("""{"kind":"text","text":"42 walls"}""", """{"kind":"text","text":"7 doors"}""", """{"kind":"exit","exitCode":3,"hasUndoneChanges":false}""");

        // Act
        var result = await new ScriptRunner(scripts, ModelServer.Syntax, output, error).RunAsync(Request, cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(3);
        await Assert.That(result.Messages).IsEquivalentTo([$"Can't write the output of the script. {FullDiskWriter.Message}"]);
    }

    [Test]
    public async Task Run_ConnectionLostAfterExit_ReturnsExitCode(CancellationToken cancellationToken)
    {
        // Arrange
        await using var output = new StringWriter();
        await using var error = new StringWriter();
        var scripts = new FakeScripts("""{"kind":"exit","exitCode":3,"hasUndoneChanges":false}""") { Failure = new ConnectionLostException() };

        // Act
        var result = await new ScriptRunner(scripts, ModelServer.Syntax, output, error).RunAsync(Request, cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(3);
    }

    private sealed class FakeScripts(params string[] outputs) : IScripts
    {
        /// <summary>
        ///     Gets the exception after the last output, or <see langword="null" /> for a complete run.
        /// </summary>
        public Exception? Failure { get; init; }

        /// <inheritdoc />
        public Task<GetReferencesResult> GetReferencesAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public async IAsyncEnumerable<ScriptOutput> RunAsync(RunScriptRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var output in outputs)
            {
                await Task.Yield();
                yield return JsonSerializer.Deserialize(output, ContractJsonContext.Default.ScriptOutput)!;
            }

            if (Failure is not null)
            {
                throw Failure;
            }
        }
    }
}
