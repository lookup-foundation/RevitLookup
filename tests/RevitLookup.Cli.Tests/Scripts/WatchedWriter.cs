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

namespace RevitLookup.Cli.Tests.Scripts;

/// <summary>
///     Writes the output of a command and reports a text that the command printed.
/// </summary>
/// <param name="text">The expected text.</param>
internal sealed class WatchedWriter(string text) : StringWriter
{
    private readonly TaskCompletionSource _isPrinted = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    ///     Gets the task that completes when the output contains the text.
    /// </summary>
    public Task Printed => _isPrinted.Task;

    /// <inheritdoc />
    public override Task WriteAsync(string? value)
    {
        Write(value);

        if (ToString().Contains(text, StringComparison.Ordinal))
        {
            _isPrinted.TrySetResult();
        }

        return Task.CompletedTask;
    }
}
