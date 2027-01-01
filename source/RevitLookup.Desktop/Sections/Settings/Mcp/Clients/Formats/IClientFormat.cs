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

namespace RevitLookup.Desktop.Sections.Settings.Mcp.Clients.Formats;

/// <summary>
///     Defines a contract that reads and changes the server of RevitLookup in the text of a settings file.
/// </summary>
/// <remarks>A change preserves every other character of the text, for example the comments and the order of the settings.</remarks>
internal interface IClientFormat
{
    /// <summary>
    ///     Reads the entry of the server.
    /// </summary>
    /// <param name="text">The text of the settings file.</param>
    /// <returns>The entry, or <see langword="null" /> if the text has none.</returns>
    /// <exception cref="FormatException">The text has an error. The message states the error to the user.</exception>
    ServerEntry? Read(string text);

    /// <summary>
    ///     Adds the entry of the server or changes its program.
    /// </summary>
    /// <param name="text">The text of the settings file. An empty text is a new file.</param>
    /// <param name="entry">The entry.</param>
    /// <returns>The text with the entry.</returns>
    /// <exception cref="FormatException">The text has an error. The message states the error to the user.</exception>
    /// <remarks>An existing entry preserves the settings that a person added to it, for example the tools that require a confirmation.</remarks>
    string Write(string text, ServerEntry entry);

    /// <summary>
    ///     Removes the entry of the server.
    /// </summary>
    /// <param name="text">The text of the settings file.</param>
    /// <returns>The text without the entry.</returns>
    /// <exception cref="FormatException">The text has an error. The message states the error to the user.</exception>
    string Remove(string text);
}
