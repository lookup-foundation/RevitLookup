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

namespace RevitLookup.Desktop.Inspector.Comparison.Distributions;

/// <summary>
///     Represents one value or the group of the other values in the row of a member, with a bar for the number of their objects.
/// </summary>
internal sealed record DistributionSegment
{
    /// <summary>
    ///     The space between two bars.
    /// </summary>
    public const double Spacing = 2;

    private const double MinWidth = 3;

    private const double TotalWidth = 64;

    private static readonly double[] Opacities = [1, 0.7, 0.5, 0.35, 0.2];

    /// <summary>
    ///     Gets the value.
    /// </summary>
    public required ValueGroup Values { get; init; }

    /// <summary>
    ///     Gets the position of the value in the row.
    /// </summary>
    public required int Index { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the segment joins the values after the most frequent ones.
    /// </summary>
    public bool IsRest { get; init; }

    /// <summary>
    ///     Gets the command that opens the objects with the value.
    /// </summary>
    public required ICommand FilterCommand { get; init; }

    /// <summary>
    ///     Gets the command that opens the objects with the value in a new window.
    /// </summary>
    public required ICommand FilterInNewWindowCommand { get; init; }

    /// <summary>
    ///     Gets the width of the bar.
    /// </summary>
    public required double Width { get; init; }

    /// <summary>
    ///     Gets the opacity of the bar.
    /// </summary>
    /// <remarks>The opacity separates the neighboring values without a meaning of the color.</remarks>
    public double Opacity => IsRest ? 1 : Opacities[Index];

    /// <summary>
    ///     Gets the text with the number of the objects.
    /// </summary>
    public string Text => string.Create(CultureInfo.InvariantCulture, $"{Values.Text} ({Values.ObjectCount:N0})");

    /// <summary>
    ///     Divides the width of the row between the bars.
    /// </summary>
    /// <param name="groups">The values of the row.</param>
    /// <returns>The width of each bar in whole pixels.</returns>
    /// <remarks>The bar of a rare value also has a visible width, and the bars of each row have the same width together.</remarks>
    public static double[] GetWidths(IReadOnlyList<ValueGroup> groups)
    {
        var width = TotalWidth - groups.Count * MinWidth - (groups.Count - 1) * Spacing;
        var objectCount = groups.Sum(static group => group.ObjectCount);
        var widths = new double[groups.Count];
        var previousCount = 0;
        for (var index = 0; index < groups.Count; index++)
        {
            var count = previousCount + groups[index].ObjectCount;
            widths[index] = MinWidth + Math.Round(width * count / objectCount) - Math.Round(width * previousCount / objectCount);
            previousCount = count;
        }

        return widths;
    }
}
