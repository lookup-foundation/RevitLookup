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

using System.Globalization;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Scripts.Execution;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Scripts;

/// <summary>
///     Runs the scripts of one client in the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects of the client.</param>
/// <param name="reader">The reader of the objects.</param>
/// <param name="members">The members of the classes.</param>
/// <remarks>A script has no Revit API. It uses .NET, the packages, and <see cref="EmulatedModel" />.</remarks>
internal sealed class EmulatedScripts(EmulatedRevit revit, RequestQueue queue, OpenObjects objects, ObjectReader reader, ObjectMembers members) : IScripts, IDisposable
{
    private readonly CancellationTokenSource _connection = new();

    /// <inheritdoc />
    public Task<GetReferencesResult> GetReferencesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetReferencesResult
        {
            TargetFramework = $"net{Environment.Version.Major}.0",
            RevitVersion = revit.Session.RevitVersion.ToString(CultureInfo.InvariantCulture),
            AssemblyPaths = [typeof(EmulatedModel).Assembly.Location],
            DumpSource = ScriptProgram.DumpSource
        });
    }

    /// <inheritdoc />
    public IAsyncEnumerable<ScriptOutput> RunAsync(RunScriptRequest request, CancellationToken cancellationToken)
    {
        // The queue runs a request on the thread of the caller, which also reads the output
        return ScriptRun.StartAsync((output, runToken) => Task.Run(() => queue.RunAsync(() => Run(request, output, runToken), runToken), runToken), _connection.Token, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The connection to the client is closed. A running script fails at its next output, and the emulated Revit undoes its changes.</remarks>
    public void Dispose()
    {
        _connection.Cancel();
    }

    private ExitOutput Run(RunScriptRequest request, ScriptOutputBuffer output, CancellationToken cancellationToken)
    {
        var document = request.DocumentId is { } documentId ? revit.Session.FindDocument(documentId) ?? throw new ContractException(new DocumentClosedError()) : revit.Session.Document;
        var dumper = new ObjectDumper(objects, reader, members, request.MaxItemCount, request.MaxTextLength);
        var program = new ScriptProgram(output, dumper.Read, typeof(EmulatedModel).Assembly);
        var changes = new ScriptChanges(revit, document, output.Write);
        EmulatedModel.SetChanges(changes);

        try
        {
            var exit = program.Run(request.AssemblyPath, request.Arguments, cancellationToken);
            var shouldCommit = request.ShouldCommit && exit.Exception is null && !cancellationToken.IsCancellationRequested;

            return shouldCommit ? exit : exit with { HasUndoneChanges = changes.RollBack() };
        }
        catch
        {
            changes.RollBack();
            throw;
        }
        finally
        {
            EmulatedModel.SetChanges(changes: null);
        }
    }
}
