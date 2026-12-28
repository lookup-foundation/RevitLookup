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

using System.Collections.Concurrent;
using ModularPipelines;

namespace Build.Tests;

/// <summary>
///     Records the commands of a pipeline and replaces their results.
/// </summary>
/// <param name="respond">A function that returns the result of a command, or <see langword="null" /> to run the command.</param>
internal sealed class CommandRecorder(Func<string, CommandResult?> respond) : ICommandInterceptor
{
    private readonly ConcurrentQueue<string> _commands = [];

    /// <summary>
    ///     Gets the replaced commands in the order of their start.
    /// </summary>
    public IReadOnlyCollection<string> Commands => _commands;

    /// <inheritdoc />
    public ValueTask<CommandResult> InvokeAsync(CommandInvocation invocation, CommandDelegate next, CancellationToken cancellationToken)
    {
        var command = $"{Path.GetFileNameWithoutExtension(invocation.CommandLine.Tool)} {string.Join(' ', invocation.CommandLine.Arguments)}";
        if (respond(command) is not { } result)
        {
            return next(invocation, cancellationToken);
        }

        _commands.Enqueue(command);

        return ValueTask.FromResult(result);
    }
}
