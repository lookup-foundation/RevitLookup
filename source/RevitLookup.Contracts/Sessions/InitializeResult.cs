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

namespace RevitLookup.Contracts.Sessions;

/// <summary>
///     Represents the Revit that accepted a connection.
/// </summary>
public sealed record InitializeResult
{
    /// <summary>
    ///     Gets or initializes the major and the minor version of the protocol.
    /// </summary>
    public required string ProtocolVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the version of RevitLookup.
    /// </summary>
    public required string ProductVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the year in the name of the Revit version.
    /// </summary>
    public required string RevitVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the file version of <c>Revit.exe</c>, or <see langword="null" /> if it is unknown.
    /// </summary>
    /// <example><c>27.4.0.32</c>.</example>
    public string? RevitBuild { get; init; }

    /// <summary>
    ///     Gets or initializes the BCP 47 tag of the language of Revit.
    /// </summary>
    public required string Language { get; init; }

    /// <summary>
    ///     Gets or initializes the functions that this Revit supports.
    /// </summary>
    public required IReadOnlyList<RevitCapability> Capabilities { get; init; }

    /// <summary>
    ///     Gets or initializes the open documents.
    /// </summary>
    public required IReadOnlyList<OpenDocument> Documents { get; init; }

    /// <summary>
    ///     Gets or initializes the theme of Revit, or <see langword="null" /> if Revit doesn't have the capability <see cref="RevitCapability.Theme" />.
    /// </summary>
    public RevitTheme? Theme { get; init; }

    /// <summary>
    ///     Gets or initializes the color behind the model in the views of Revit in the form <c>#RRGGBB</c>.
    /// </summary>
    public required string BackgroundColor { get; init; }
}
