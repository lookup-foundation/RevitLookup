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
using System.Runtime.CompilerServices;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Contracts.Tests.Connections;

/// <summary>
///     Represents a script that prints its lines when the client requests them.
/// </summary>
/// <param name="lineCount">The number of the lines before the end of the script.</param>
internal sealed class FakeScripts(int lineCount) : IScripts
{
    private readonly TaskCompletionSource<bool> _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _printedLineCount;

    /// <summary>
    ///     Gets the exception that the run throws after its lines, or <see langword="null" /> if the script returns.
    /// </summary>
    public Exception? Failure { get; init; }

    /// <summary>
    ///     Gets the number of the lines that the client requested.
    /// </summary>
    public int PrintedLineCount => Volatile.Read(ref _printedLineCount);

    /// <summary>
    ///     Gets the task that completes when the run ends.
    /// </summary>
    public Task Ended => _ended.Task;

    /// <inheritdoc />
    public Task<GetReferencesResult> GetReferencesAsync(CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ScriptOutput> RunAsync(RunScriptRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        try
        {
            for (var i = 1; i <= lineCount; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
                Interlocked.Increment(ref _printedLineCount);
                yield return new TextOutput { Text = $"{i}" };
            }

            if (Failure is not null)
            {
                throw Failure;
            }

            yield return new ExitOutput { ExitCode = 0, HasUndoneChanges = false };
        }
        finally
        {
            _ended.TrySetResult(true);
        }
    }
}
#endif
