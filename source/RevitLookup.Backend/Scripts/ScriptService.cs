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
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Scripts.Execution;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Scripts;

/// <summary>
///     Runs the scripts of one client in Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The objects of the client.</param>
/// <param name="memberReader">The reader of the members that the scripts print.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="elements">The elements that report the changes of the documents.</param>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="paths">The paths of the objects.</param>
/// <param name="transactions">The transaction groups around the scripts.</param>
/// <param name="references">The Revit API of the scripts.</param>
/// <remarks>A script is one step of the queue. Revit doesn't process the input of the person during the script.</remarks>
internal sealed class ScriptService<TDocument>(OpenObjects<TDocument> objects, MemberReader<TDocument> memberReader, IRevitDocuments<TDocument> documents, IRevitElements<TDocument> elements, IRevitObjects<TDocument> revitObjects, ObjectPaths<TDocument> paths, IScriptTransactions<TDocument> transactions, ScriptReferences references) : IScripts, IDisposable where TDocument : class
{
    private readonly CancellationTokenSource _connection = new();

    /// <inheritdoc />
    public Task<GetReferencesResult> GetReferencesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetReferencesResult
        {
            TargetFramework = $"net{Environment.Version.Major}.0{(OperatingSystem.IsWindows() ? "-windows" : string.Empty)}",
            RevitVersion = references.RevitVersion,
            AssemblyPaths = [..references.Assemblies.Select(static assembly => assembly.Location)],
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
            transactions.Activate(documents.FindDocument(documentId) ?? throw new ContractException(new DocumentClosedError()));
        }

        var dumper = new ObjectDumper<TDocument>(objects, memberReader, documents, revitObjects, paths, request.MaxItemCount, request.MaxTextLength);
        var program = new ScriptProgram(output, dumper.Read, references.Assemblies);

        using var scope = new ScriptTransactionScope<TDocument>(transactions, documents, elements, output.Write);
        scope.Start(Path.GetFileNameWithoutExtension(request.AssemblyPath));
        var exit = program.Run(request.AssemblyPath, request.Arguments, cancellationToken);

        yield return End(scope, exit, request.ShouldCommit && exit.Exception is null && !cancellationToken.IsCancellationRequested);
    }

    private static ExitOutput End(ScriptTransactionScope<TDocument> scope, ExitOutput exit, bool shouldCommit)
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
            return new ExitOutput
            {
                ExitCode = ScriptProgram.FailureExitCode,
                Exception = exit.Exception ?? new ScriptExceptionInfo { Type = exception.GetType().ToString(), Message = exception.Message },
                HasUndoneChanges = true
            };
        }
    }
}
#endif
