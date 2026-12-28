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

namespace RevitLookup.Contracts.Inspection.Values;

/// <summary>
///     Represents the quantities that a number can mean.
/// </summary>
public sealed record ConvertNumberResult
{
    /// <summary>
    ///     Gets or initializes the length for a number in feet.
    /// </summary>
    public required QuantityValue Length { get; init; }

    /// <summary>
    ///     Gets or initializes the area for a number in square feet.
    /// </summary>
    public required QuantityValue Area { get; init; }

    /// <summary>
    ///     Gets or initializes the volume for a number in cubic feet.
    /// </summary>
    public required QuantityValue Volume { get; init; }

    /// <summary>
    ///     Gets or initializes the angle for a number in radians.
    /// </summary>
    public required QuantityValue Angle { get; init; }
}
