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
using System.Text;

namespace RevitLookup.Backend.Scripts.Execution;

/// <summary>
///     Writes the text of the console of a script to its output.
/// </summary>
/// <param name="output">The output of the script.</param>
/// <param name="isError"><see langword="true" /> for the standard error; otherwise, <see langword="false" />.</param>
/// <param name="scriptThreadId">The identifier of the thread that runs the script.</param>
/// <param name="cancellationToken">The token that is canceled when the client ends the run.</param>
/// <remarks>
///     If the client ended the run, a write on the thread of the script throws <see cref="OperationCanceledException" />.
///     Another thread receives no exception, because an unhandled one ends the process.
/// </remarks>
internal sealed class ScriptWriter(ScriptOutputBuffer output, bool isError, int scriptThreadId, CancellationToken cancellationToken) : TextWriter
{
    /// <inheritdoc />
    public override Encoding Encoding => Encoding.UTF8;

    /// <inheritdoc />
    public override void Write(char value)
    {
        Write([value]);
    }

    /// <inheritdoc />
    public override void Write(char[] buffer, int index, int count)
    {
        Write(buffer.AsSpan(index, count));
    }

    /// <inheritdoc />
    public override void Write(string? value)
    {
        Write(value.AsSpan());
    }

    /// <inheritdoc />
    public override void Write(ReadOnlySpan<char> buffer)
    {
        output.Write(buffer, isError);

        if (Environment.CurrentManagedThreadId == scriptThreadId)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
#endif
