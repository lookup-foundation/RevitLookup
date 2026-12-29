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

namespace RevitLookup.Launcher.Output;

/// <summary>
///     Defines a contract that writes the texts of the launcher.
/// </summary>
internal interface ITerminal
{
    /// <summary>
    ///     Writes data to the standard output.
    /// </summary>
    /// <param name="text">The complete text with its line breaks.</param>
    void WriteData(string text);

    /// <summary>
    ///     Writes a line to the standard error.
    /// </summary>
    /// <param name="text">The text of the line.</param>
    void WriteMessage(string text);
}
