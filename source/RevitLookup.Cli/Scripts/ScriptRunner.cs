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
using RevitLookup.Cli.Output;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Cli.Scripts;

/// <summary>
///     Runs a compiled script and writes its output.
/// </summary>
/// <param name="scripts">The contract of the add-in.</param>
/// <param name="syntax">The names in the messages and the form of the tables.</param>
/// <param name="output">The writer of the standard output and the printed objects.</param>
/// <param name="error">The writer of the standard error, the messages of Revit, and the messages about the printed objects.</param>
internal sealed class ScriptRunner(IScripts scripts, CommandSyntax syntax, TextWriter output, TextWriter error)
{
    /// <summary>
    ///     Runs a script.
    /// </summary>
    /// <param name="request">The compiled script and its arguments.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the script.</param>
    /// <returns>
    ///     A task that represents the asynchronous run.
    ///     The task result contains the exit code of the script.
    /// </returns>
    /// <remarks>If a writer rejects the output, the script runs to its end, and the result contains the cause.</remarks>
    public async Task<ScriptResult> RunAsync(RunScriptRequest request, CancellationToken cancellationToken)
    {
        ScriptResult? result = null;
        IOException? writeFailure = null;

        try
        {
            await foreach (var item in scripts.RunAsync(request, cancellationToken))
            {
                if (item is ExitOutput exit)
                {
                    result = new ScriptResult(exit.ExitCode, [..GetMessages(exit, writeFailure)]);
                }
                else if (writeFailure is null)
                {
                    writeFailure = await TryWriteAsync(item);
                }
            }
        }
        catch (Exception) when (result is not null)
        {
            // The script is complete, and a repeated command would change the model twice
        }
        catch (OperationCanceledException)
        {
            await error.WriteLineAsync("The script is canceled. Revit undoes its changes when it ends.");
            throw;
        }

        return result ?? throw new UnreachableException("The exit code is the last output of a script.");
    }

    private async Task<IOException?> TryWriteAsync(ScriptOutput item)
    {
        try
        {
            await WriteAsync(item);

            return null;
        }
        catch (IOException exception)
        {
            return exception;
        }
    }

    private async Task WriteAsync(ScriptOutput item)
    {
        switch (item)
        {
            case TextOutput text:
                await output.WriteAsync(text.Text);
                break;
            case ErrorOutput text:
                await error.WriteAsync(text.Text);
                break;
            case ObjectOutput target:
                await WriteObjectAsync(target);
                break;
            case FailureOutput failure:
                await error.WriteLineAsync(failure.IsRolledBack ? $"Revit rolled back the transaction: {failure.Text}" : $"Warning: {failure.Text}");
                break;
        }
    }

    private async Task WriteObjectAsync(ObjectOutput target)
    {
        await output.WriteAsync(target switch
        {
            { MemberPaths: { } memberPaths } => MemberText.FormatJson(target.Objects.Select(item => InspectionJson.FormatObject(item.Path, itemCount: null, exception: null, memberPaths.Zip(item.Members)))),
            { Objects: [var onlyObject] } => MemberText.FormatTable(onlyObject.Members, syntax.HasAlignedColumns),
            { Value: CollectionValue collection } => string.Concat(collection.FirstItems.Select(static item => $"{item}{Environment.NewLine}")),
            _ => $"{target.Value.Text}{Environment.NewLine}"
        });

        if (target is { Value: CollectionValue { ItemCount: var itemCount, FirstItems: var firstItems } } && firstItems.Count < itemCount)
        {
            await error.WriteLineAsync($"Showing {firstItems.Count:N0} of {itemCount:N0} items.");
        }

        if (target is { MemberPaths: null, Objects: [{ Members: var members, MemberCount: var memberCount }] } && members.Count < memberCount)
        {
            await error.WriteLineAsync($"Showing {members.Count:N0} of {memberCount:N0} members. Select the members with their paths, for example Dump(\"{members[0].Name}\").");
        }
    }

    private IEnumerable<string> GetMessages(ExitOutput exit, IOException? writeFailure)
    {
        if (writeFailure is not null)
        {
            yield return $"Can't write the output of the script. {writeFailure.Message}";
        }

        if (exit.Exception is { } exception)
        {
            var position = exception.FilePath is null ? string.Empty : $"{exception.FilePath}({exception.LineNumber}): ";

            yield return $"{position}{exception.Type}: {exception.Message}";
        }

        if (exit.HasUndoneChanges)
        {
            yield return exit.Exception is null ? $"The changes are undone. Run the script with {syntax.Commit} to change the model." : "The changes are undone.";
        }
    }
}
