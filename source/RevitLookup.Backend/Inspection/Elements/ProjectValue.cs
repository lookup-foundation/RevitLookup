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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Represents the value of a parameter in the units of the project.
/// </summary>
/// <param name="Text">The text that Revit shows, or an empty string if the parameter has no value or stores a number with decimal places.</param>
internal sealed record ProjectValue(string Text)
{
    /// <summary>
    ///     Gets or initializes the number, or <see langword="null" /> if the parameter stores no number.
    /// </summary>
    public double? Number { get; init; }

    /// <summary>
    ///     Gets or initializes the smallest difference of two numbers that the project shows.
    /// </summary>
    public double Accuracy { get; init; }
}
