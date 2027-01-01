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

namespace RevitLookup.Contracts.Scripts;

/// <summary>
///     Represents an exception of a script.
/// </summary>
public sealed record ScriptExceptionInfo
{
    /// <summary>
    ///     Gets or initializes the full name of the type.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    ///     Gets or initializes the message.
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    ///     Gets or initializes the path of the source file that called the failed code, or <see langword="null" /> if the stack contains no line of the script.
    /// </summary>
    public string? FilePath { get; init; }

    /// <summary>
    ///     Gets or initializes the number of the line in the source file.
    /// </summary>
    public int? LineNumber { get; init; }
}
