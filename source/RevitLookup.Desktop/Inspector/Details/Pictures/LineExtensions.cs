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

using Avalonia;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Contains the operations on the points of a line.
/// </summary>
internal static class LineExtensions
{
    /// <summary>
    ///     The length of a dash of a line with the thickness 1.
    /// </summary>
    /// <remarks>ISO 128-2:2022, table 4: a dash has 12 widths of the line, and a gap has 3.</remarks>
    private const double DashLength = 12;

    private const double GapLength = 3;

    extension(IReadOnlyList<Point> line)
    {
        /// <summary>
        ///     Calculates the length of the line.
        /// </summary>
        /// <returns>The length.</returns>
        public double GetLength()
        {
            return line.Zip(line.Skip(1), Point.Distance).Sum();
        }

        /// <summary>
        ///     Finds the segment at a distance from the start of the line.
        /// </summary>
        /// <param name="distance">The distance along the line.</param>
        /// <returns>The place and the index of the start of its segment.</returns>
        public (Point Place, int Index) FindPlace(double distance)
        {
            for (var index = 0; index < line.Count - 1; index++)
            {
                var length = Point.Distance(line[index], line[index + 1]);
                if (length > 0 && distance <= length)
                {
                    return (line[index] + (line[index + 1] - line[index]) * (distance / length), index);
                }

                distance -= length;
            }

            return (line[^1], line.Count - 2);
        }

        /// <summary>
        ///     Divides the line into dashes.
        /// </summary>
        /// <returns>The dashes. The first one begins at the start of the line, and the last one finishes at its end.</returns>
        public IEnumerable<IReadOnlyList<Point>> Dash()
        {
            var length = line.GetLength();
            var count = Math.Max(Math.Round((length + GapLength) / (DashLength + GapLength)), 1);
            var dash = (length - GapLength * (count - 1)) / count;

            for (var number = 0; number < count; number++)
            {
                var (start, startIndex) = line.FindPlace(number * (dash + GapLength));
                var (end, endIndex) = line.FindPlace(number * (dash + GapLength) + dash);

                yield return [start, .. line.Skip(startIndex + 1).Take(endIndex - startIndex), end];
            }
        }
    }
}
