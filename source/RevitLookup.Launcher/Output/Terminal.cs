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

namespace RevitLookup.Launcher.Output;

/// <summary>
///     Writes the texts of the launcher to its standard streams.
/// </summary>
/// <remarks>The console has another encoding only during a write operation, because the launcher shares it with the program that it starts.</remarks>
internal sealed class Terminal : ITerminal
{
    /// <inheritdoc />
    public void WriteData(string text)
    {
        Write(() => Console.Out.Write(text));
    }

    /// <inheritdoc />
    public void WriteMessage(string text)
    {
        Write(() => Console.Error.WriteLine(text));
    }

    private static void Write(Action write)
    {
        if (!OperatingSystem.IsWindows())
        {
            write();
            return;
        }

        var encoding = Console.OutputEncoding;
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            write();
        }
        finally
        {
            Console.OutputEncoding = encoding;
        }
    }
}
