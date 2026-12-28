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
///     Contains the operations on the vectors of a drawing.
/// </summary>
internal static class VectorExtensions
{
    extension(Vector3D vector)
    {
        /// <summary>
        ///     Calculates the cross product of two vectors.
        /// </summary>
        /// <param name="other">The second vector.</param>
        /// <returns>The vector that is perpendicular to both vectors.</returns>
        public Vector3D Cross(Vector3D other)
        {
            return new Vector3D(vector.Y * other.Z - vector.Z * other.Y, vector.Z * other.X - vector.X * other.Z, vector.X * other.Y - vector.Y * other.X);
        }

        /// <summary>
        ///     Converts a place of a drawing with a depth to a point.
        /// </summary>
        /// <returns>The point without the depth.</returns>
        public Point ToPoint()
        {
            return new Point(vector.X, vector.Y);
        }
    }
}
