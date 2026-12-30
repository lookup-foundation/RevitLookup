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

using System.Reflection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Scripts.Execution;

namespace RevitLookup.Backend.Scripts;

/// <summary>
///     Runs the scripts of one client in Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The objects of the client.</param>
/// <param name="transactions">The transactions around the scripts.</param>
/// <param name="revitVersion">The year in the name of the Revit version.</param>
/// <param name="revitAssemblies">The assemblies of the Revit API in this process.</param>
/// <remarks>A script is one step of the queue. Revit doesn't process the input of the person during the script.</remarks>
internal sealed class RevitScripts<TDocument>(OpenObjects<TDocument> objects, IRevitTransactions<TDocument> transactions, string revitVersion, params IReadOnlyList<Assembly> revitAssemblies) : IScripts, IDisposable where TDocument : class
{
    private readonly CancellationTokenSource _connection = new();

    /// <inheritdoc />
    public Task<GetReferencesResult> GetReferencesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetReferencesResult
        {
            TargetFramework = $"net{Environment.Version.Major}.0{(OperatingSystem.IsWindows() ? "-windows" : "")}",
            RevitVersion = revitVersion,
            AssemblyPaths = [..revitAssemblies.Select(static assembly => assembly.Location)],
            DumpSource = ScriptProgram.DumpSource
        });
    }

    /// <inheritdoc />
    public IAsyncEnumerable<ScriptOutput> RunAsync(RunScriptRequest request, CancellationToken cancellationToken)
    {
        return ScriptRun.StartAsync((output, runToken) => objects.RunScriptAsync(_ => Run(request, output, runToken), runToken), _connection.Token, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The connection to the client is closed. A running script fails at its next output, and Revit undoes its changes.</remarks>
    public void Dispose()
    {
        _connection.Cancel();
    }

    private IEnumerable<ExitOutput> Run(RunScriptRequest request, ScriptOutputBuffer output, CancellationToken cancellationToken)
    {
        if (request.DocumentId is { } documentId)
        {
            transactions.Activate(objects.Model.FindDocument(documentId) ?? throw new ContractException(new DocumentClosedError()));
        }

        var dumper = new ObjectDumper<TDocument>(objects, request.MaxItemCount, request.MaxTextLength);
        var program = new ScriptProgram(output, dumper.Read, revitAssemblies);

        using var scope = transactions.Start(Path.GetFileNameWithoutExtension(request.AssemblyPath), output.Write);
        var exit = program.Run(request.AssemblyPath, request.Arguments, cancellationToken);

        yield return End(scope, exit, request.ShouldCommit && exit.Exception is null && !cancellationToken.IsCancellationRequested);
    }

    private static ExitOutput End(ITransactionScope scope, ExitOutput exit, bool shouldCommit)
    {
        try
        {
            if (shouldCommit)
            {
                scope.Commit();

                return exit;
            }

            scope.RollBack();

            return exit with { HasUndoneChanges = scope.HasChanges };
        }
        catch (InvalidOperationException exception)
        {
            return exit with
            {
                ExitCode = ScriptProgram.FailureExitCode,
                Exception = exit.Exception ?? new ScriptException { Type = exception.GetType().ToString(), Message = exception.Message },
                HasUndoneChanges = true
            };
        }
    }
}
