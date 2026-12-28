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

using System.Text;
using RevitLookup.Launcher.Output;

namespace RevitLookup.Cli.Tests.Launcher;

/// <summary>
///     Stores the texts of the launcher.
/// </summary>
internal sealed class TestTerminal : ITerminal
{
    private readonly StringBuilder _data = new();
    private readonly StringBuilder _messages = new();

    /// <summary>
    ///     Gets the text of the standard output.
    /// </summary>
    public string Data => _data.ToString();

    /// <summary>
    ///     Gets the text of the standard error.
    /// </summary>
    public string Messages => _messages.ToString();

    /// <inheritdoc />
    public void WriteData(string text)
    {
        _data.Append(text);
    }

    /// <inheritdoc />
    public void WriteMessage(string text)
    {
        _messages.AppendLine(text);
    }
}
