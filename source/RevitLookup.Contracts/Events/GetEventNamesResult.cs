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

namespace RevitLookup.Contracts.Events;

/// <summary>
///     Represents the events that the Revit API declares.
/// </summary>
public sealed record GetEventNamesResult
{
    /// <summary>
    ///     Gets or initializes the full names of the events, for example <c>Autodesk.Revit.ApplicationServices.Application.DocumentChanged</c>.
    /// </summary>
    public required IReadOnlyList<string> Names { get; init; }
}
