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

namespace RevitLookup.Desktop.Objects.Copying;

/// <summary>
///     Determines the text of a row that a person copies.
/// </summary>
internal enum CopyFormat
{
    /// <summary>
    ///     Copies the value of a member.
    /// </summary>
    Value,

    /// <summary>
    ///     Copies the name of a member.
    /// </summary>
    MemberName,

    /// <summary>
    ///     Copies the name of a member and its value.
    /// </summary>
    NameAndValue,

    /// <summary>
    ///     Copies the path that the search, the command line, and the MCP server open.
    /// </summary>
    Path,

    /// <summary>
    ///     Copies the command that reads the value in a terminal.
    /// </summary>
    Command,

    /// <summary>
    ///     Copies the C# expression that returns the value in an add-in.
    /// </summary>
    Code,

    /// <summary>
    ///     Copies the ID of an element.
    /// </summary>
    Id,

    /// <summary>
    ///     Copies the name of an object.
    /// </summary>
    ObjectName,

    /// <summary>
    ///     Copies the members and their values in the format of the command line.
    /// </summary>
    Json
}
