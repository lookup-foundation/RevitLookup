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

using System.Globalization;
using System.Windows.Input;

namespace RevitLookup.Desktop.Inspector.Comparison.Shares;

/// <summary>
///     Represents a value in the row of a member with its share among the objects.
/// </summary>
internal sealed record ShareSegment
{
    private const double MinWidth = 3;

    private const double TotalWidth = 56;

    private static readonly double[] Opacities = [1, 0.6, 0.35, 0.2];

    /// <summary>
    ///     Gets the value.
    /// </summary>
    public required ValueGroup Values { get; init; }

    /// <summary>
    ///     Gets the part of the objects with the value, from 0 to 1.
    /// </summary>
    public required double Fraction { get; init; }

    /// <summary>
    ///     Gets the position of the value in the row.
    /// </summary>
    public required int Index { get; init; }

    /// <summary>
    ///     Gets the command that opens the objects with the value.
    /// </summary>
    public required ICommand FilterCommand { get; init; }

    /// <summary>
    ///     Gets the width of the bar.
    /// </summary>
    /// <remarks>The bar of a rare value also has a visible width.</remarks>
    public double Width => Math.Max(MinWidth, Fraction * TotalWidth);

    /// <summary>
    ///     Gets the opacity of the bar.
    /// </summary>
    /// <remarks>The opacity separates the neighboring values without a meaning of the color.</remarks>
    public double Opacity => Opacities[Index];

    /// <summary>
    ///     Gets the text with the number of the objects.
    /// </summary>
    public string Text => string.Create(CultureInfo.InvariantCulture, $"{Values.Text} ({Values.ObjectCount:N0})");
}
