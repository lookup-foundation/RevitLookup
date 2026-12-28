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

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Represents a command that a descriptor declares for an object.
/// </summary>
public sealed record ObjectAction
{
    /// <summary>
    ///     Gets or initializes the identifier of the command, which is unique for the object.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     Gets or initializes the text of the command in the window.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the keys of the command, or <see langword="null" /> if it has none.
    /// </summary>
    public string? Shortcut { get; init; }

    /// <summary>
    ///     Gets a value indicating whether Revit permits the command now.
    /// </summary>
    public required bool CanExecute { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the command changes the model.
    /// </summary>
    public required bool ChangesModel { get; init; }
}
