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
using RevitLookup.Backend.Scripts.Execution;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Testing.Scripts;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Scripts.Execution;

internal sealed class ScriptProgramTests
{
    /// <summary>
    ///     The number of characters in the output buffer before a script waits for its client.
    /// </summary>
    private const int BufferLength = 65_536;

    [Test]
    public async Task Run_ArgumentsWithSpaces_PassesThemToScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 Console.Write(string.Join('|', args));
                                                 return args.Length;
                                                 """);

        ScriptOutput[] expectedOutputs = [new TextOutput { Text = "--level|Ground floor||\"quoted\"" }, new ExitOutput { ExitCode = 4, HasUndoneChanges = false }];

        // Act
        var outputs = await RunAsync(script, ["--level", "Ground floor", string.Empty, "\"quoted\""], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        await Assert.That(outputs).IsEquivalentTo(expectedOutputs, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_ThreadsOfScript_WriteInOrderOfCalls(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 for (var i = 0; i < 100; i++)
                                                 {
                                                     Console.Write($"{i},");
                                                     var number = ++i;
                                                     var thread = new Thread(() => Console.Write($"{number},"));
                                                     thread.Start();
                                                     thread.Join();
                                                 }
                                                 """);

        // Act
        var outputs = await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        await Assert.That(GetText(outputs)).IsEqualTo(string.Concat(Enumerable.Range(0, 100).Select(static number => $"{number},")));
    }

    [Test]
    public async Task Run_TextToBothStreams_ReturnsPartsInOrderOfCalls(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 Console.Write("1");
                                                 Console.Error.Write('2');
                                                 Console.Out.Write(new[] { '3' });
                                                 """);

        // Act
        var outputs = await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        var expectedOutputs = new ScriptOutput[] { new TextOutput { Text = "1" }, new ErrorOutput { Text = "2" }, new TextOutput { Text = "3" }, new ExitOutput { ExitCode = 0, HasUndoneChanges = false } };
        await Assert.That(outputs).IsEquivalentTo(expectedOutputs, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_ConsoleOfProcess_IsSeparate(CancellationToken cancellationToken)
    {
        // Arrange
        var processOutput = Console.Out;
        using var script = CompiledScript.Create("""
                                                 Console.Write("script");
                                                 1.Dump();
                                                 """);

        // Act
        var outputs = await RunAsync(script, [], cancellationToken, readObject: (_, _) =>
        {
            Console.Write("other add-in");
            return CreateObject();
        }).ToListAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetText(outputs)).IsEqualTo("script");
            await Assert.That(Console.Out).IsSameReferenceAs(processOutput);
        }
    }

    [Test]
    public async Task Run_TwoScriptsAtOnce_ReturnSeparateOutputs(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 for (var i = 0; i < 1000; i++)
                                                 {
                                                     Console.Write(args[0]);
                                                 }
                                                 """);

        // Act
        var outputs = await Task.WhenAll(
            RunAsync(script, ["1"], cancellationToken).ToListAsync(cancellationToken).AsTask(),
            RunAsync(script, ["2"], cancellationToken).ToListAsync(cancellationToken).AsTask());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetText(outputs[0])).IsEqualTo(new string('1', 1000));
            await Assert.That(GetText(outputs[1])).IsEqualTo(new string('2', 1000));
        }
    }

    [Test]
    [Arguments("throw new InvalidOperationException(\"No walls\");")]
    [Arguments("static void Fail() => throw new InvalidOperationException(\"No walls\");\nFail();")]
    [Arguments("await Task.Yield(); throw new InvalidOperationException(\"No walls\");")]
    [Arguments("await Task.Run(() => throw new InvalidOperationException(\"No walls\"));")]
    public async Task Run_Exception_ReturnsItsTypeMessageAndLine(string statement, CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create($"""
                                                  Console.Write("before");
                                                  {statement}
                                                  """);

        var expectedException = new ScriptExceptionInfo { Type = "System.InvalidOperationException", Message = "No walls", FilePath = script.SourcePath, LineNumber = 2 };

        // Act
        var outputs = await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetText(outputs)).IsEqualTo("before");
            await Assert.That(outputs[^1]).IsEqualTo(new ExitOutput { ExitCode = 1, Exception = expectedException, HasUndoneChanges = false });
        }
    }

    [Test]
    public async Task Run_AsyncScript_ReturnsToItsThread(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("""
                                                 var threadId = Environment.CurrentManagedThreadId;
                                                 await Task.Run(() => { });
                                                 await Task.Yield();
                                                 return Environment.CurrentManagedThreadId == threadId ? 7 : 8;
                                                 """);

        // Act
        var outputs = await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        await Assert.That(outputs[^1]).IsEqualTo(new ExitOutput { ExitCode = 7, HasUndoneChanges = false });
    }

    [Test]
    public async Task Run_ScriptBlocksItsTask_EndsWithoutContextOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        var revitContext = new CountingSynchronizationContext();
        SynchronizationContext? contextAfterRun = null;

        using var script = CompiledScript.Create("""
                                                 return Read().GetAwaiter().GetResult();

                                                 async Task<int> Read()
                                                 {
                                                     await Task.Yield();
                                                     return 7;
                                                 }
                                                 """);

        // Act
        var outputs = await ScriptRun.StartAsync((output, runToken) => Task.Factory.StartNew(() =>
        {
            SynchronizationContext.SetSynchronizationContext(revitContext);
            var exit = new ScriptProgram(output, static (_, _) => CreateObject()).Run(script.AssemblyPath, [], runToken);
            contextAfterRun = SynchronizationContext.Current;

            return exit;
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default), CancellationToken.None, cancellationToken).ToListAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(outputs[^1]).IsEqualTo(new ExitOutput { ExitCode = 7, HasUndoneChanges = false });
            await Assert.That(revitContext.PostCount).IsEqualTo(0).Because("the Revit thread runs the script and can't run the next part of the task");
            await Assert.That(contextAfterRun).IsSameReferenceAs(revitContext);
        }
    }

    [Test]
    public async Task Run_LongOutput_WaitsForClient(CancellationToken cancellationToken)
    {
        // Arrange
        const int lineLength = 100;
        const int lineCount = 100_000;

        using var script = CompiledScript.Create($$"""
                                                   for (var i = 0; i < {{lineCount}}; i++)
                                                   {
                                                       Console.Write(new string('-', {{lineLength}}));
                                                   }
                                                   """);

        // Act
        var outputs = await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(outputs.OfType<TextOutput>().Sum(static output => output.Text.Length)).IsEqualTo(lineCount * lineLength);
            await Assert.That(outputs.OfType<TextOutput>().Max(static output => output.Text.Length)).IsLessThan(BufferLength + lineLength);
        }
    }

    [Test]
    [Arguments("while (true) { Console.WriteLine(\"line\"); }")]
    [Arguments("Console.WriteLine(\"line\"); await new TaskCompletionSource().Task;")]
    [Arguments("while (true) { 1.Dump(); }")]
    public async Task Run_ClientEndsEnumeration_EndsScript(string source, CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create(source);
        Task<ExitOutput>? run = null;

        // Act
        await foreach (var _ in RunAsync(script, [], cancellationToken, onStarted: task => run = task))
        {
            break;
        }

        // Assert
        await Assert.That(async () => await run!.WaitAsync(cancellationToken)).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Run_ChangedFile_RunsNewCode(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("Console.Write(\"first\");");
        var firstOutputs = await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Act
        script.Compile("Console.Write(\"second\");");
        var secondOutputs = await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetText(firstOutputs)).IsEqualTo("first");
            await Assert.That(GetText(secondOutputs)).IsEqualTo("second");
        }
    }

    [Test]
    [Arguments("Console.WriteLine(\"text\");")]
    [Arguments("throw new InvalidOperationException();")]
    [Arguments("await Task.Yield(); throw new InvalidOperationException();")]
    [Arguments("var thread = new Thread(static () => Console.WriteLine(\"text\")); thread.Start(); thread.Join();")]
    [Arguments("Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new Wall(\"W-1\"))); internal sealed record Wall(string Mark);")]
    [Arguments("new Wall(\"W-1\").Dump(\"Mark\"); internal sealed record Wall(string Mark);")]
    public async Task Run_EndedScript_UnloadsItsContext(string source, CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create(source);

        // Act
        await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        await Assert.That(script.WaitForUnload()).IsTrue();
    }

    [Test]
    public async Task Dump_SelectedMembers_ReturnsObjectAndPrintsItsMembers(CancellationToken cancellationToken)
    {
        // Arrange
        IReadOnlyList<string> selectedPaths = [];
        object? printedObject = null;

        using var script = CompiledScript.Create("""
                                                 var date = new DateTime(2027, 1, 2).Dump("Year", "Parameters['Mark'].Value");
                                                 return date.Year;
                                                 """);

        // Act
        var outputs = await RunAsync(script, [], cancellationToken, readObject: (value, memberPaths) =>
        {
            printedObject = value;
            selectedPaths = memberPaths;
            return CreateObject();
        }).ToListAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(printedObject).IsEqualTo(new DateTime(2027, 1, 2));
            await Assert.That(selectedPaths).IsEquivalentTo(["Year", "Parameters[\"Mark\"].Value"], CollectionOrdering.Matching);
            await Assert.That(outputs).Count().IsEqualTo(2);
            await Assert.That(outputs[0]).IsTypeOf<ObjectOutput>();
            await Assert.That(outputs[1]).IsEqualTo(new ExitOutput { ExitCode = 2027, HasUndoneChanges = false });
        }
    }

    [Test]
    public async Task Dump_OtherThread_WritesMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = CompiledScript.Create("await Task.Run(() => 1.Dump());");

        // Act
        var outputs = await RunAsync(script, [], cancellationToken).ToListAsync(cancellationToken);

        // Assert
        ScriptOutput[] expectedOutputs =
        [
            new ErrorOutput { Text = $"Dump prints an object only on the thread of the script.{Environment.NewLine}" },
            new ExitOutput { ExitCode = 0, HasUndoneChanges = false }
        ];

        await Assert.That(outputs).IsEquivalentTo(expectedOutputs, CollectionOrdering.Matching);
    }

    private static IAsyncEnumerable<ScriptOutput> RunAsync(CompiledScript script, string[] arguments, CancellationToken cancellationToken, Func<object?, IReadOnlyList<string>, ObjectOutput>? readObject = null, Action<Task<ExitOutput>>? onStarted = null)
    {
        return ScriptRun.StartAsync((output, runToken) =>
        {
            var run = Task.Factory.StartNew(() => new ScriptProgram(output, readObject ?? ((_, _) => CreateObject())).Run(script.AssemblyPath, arguments, runToken), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            onStarted?.Invoke(run);

            return run;
        }, CancellationToken.None, cancellationToken);
    }

    private static ObjectOutput CreateObject()
    {
        return new ObjectOutput { Value = new NumberValue { Value = 1, Text = "1" }, Objects = [] };
    }

    private static string GetText(IEnumerable<ScriptOutput> outputs)
    {
        return string.Concat(outputs.OfType<TextOutput>().Select(static output => output.Text));
    }

    /// <summary>
    ///     Represents the context of a thread, which counts the posted calls and runs them on another thread.
    /// </summary>
    private sealed class CountingSynchronizationContext : SynchronizationContext
    {
        private int _postCount;

        /// <summary>
        ///     Gets the number of the posted calls.
        /// </summary>
        public int PostCount => _postCount;

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _postCount);
            base.Post(d, state);
        }
    }
}
#endif
