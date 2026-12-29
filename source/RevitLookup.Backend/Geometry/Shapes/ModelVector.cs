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

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Represents a point or a direction in the model, in feet.
/// </summary>
/// <param name="X">The first coordinate.</param>
/// <param name="Y">The second coordinate.</param>
/// <param name="Z">The third coordinate.</param>
/// <remarks>Any thread can read the value, because it is a copy of the coordinates of Revit.</remarks>
internal readonly record struct ModelVector(double X, double Y, double Z)
{
    /// <summary>
    ///     The length below which a vector has no direction.
    /// </summary>
    /// <remarks>The method <c>XYZ.IsZeroLength</c> of the Revit API has the same tolerance.</remarks>
    public const double Tolerance = 1e-9;

    /// <summary>
    ///     Gets the vector without a length.
    /// </summary>
    public static ModelVector Zero => default;

    /// <summary>
    ///     Gets the direction of the X axis.
    /// </summary>
    public static ModelVector BasisX => new(1, 0, 0);

    /// <summary>
    ///     Gets the direction of the Y axis.
    /// </summary>
    public static ModelVector BasisY => new(0, 1, 0);

    /// <summary>
    ///     Gets the direction of the Z axis.
    /// </summary>
    public static ModelVector BasisZ => new(0, 0, 1);

    /// <summary>
    ///     Gets the length of the vector.
    /// </summary>
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);

    /// <summary>
    ///     Gets a value indicating whether the vector has no direction.
    /// </summary>
    public bool IsZero => Length < Tolerance;

    /// <summary>
    ///     Adds two vectors.
    /// </summary>
    /// <param name="left">The first vector.</param>
    /// <param name="right">The second vector.</param>
    /// <returns>The sum.</returns>
    public static ModelVector operator +(ModelVector left, ModelVector right)
    {
        return new ModelVector(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
    }

    /// <summary>
    ///     Subtracts a vector from another one.
    /// </summary>
    /// <param name="left">The first vector.</param>
    /// <param name="right">The second vector.</param>
    /// <returns>The difference.</returns>
    public static ModelVector operator -(ModelVector left, ModelVector right)
    {
        return new ModelVector(left.X - right.X, left.Y - right.Y, left.Z - right.Z);
    }

    /// <summary>
    ///     Returns the vector of the opposite direction.
    /// </summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The vector with the same length.</returns>
    public static ModelVector operator -(ModelVector vector)
    {
        return new ModelVector(-vector.X, -vector.Y, -vector.Z);
    }

    /// <summary>
    ///     Multiplies the length of a vector.
    /// </summary>
    /// <param name="vector">The vector.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The vector with the same direction.</returns>
    public static ModelVector operator *(ModelVector vector, double factor)
    {
        return new ModelVector(vector.X * factor, vector.Y * factor, vector.Z * factor);
    }

    /// <summary>
    ///     Returns the cross product with another vector.
    /// </summary>
    /// <param name="other">The other vector.</param>
    /// <returns>The vector that is perpendicular to both.</returns>
    public ModelVector Cross(ModelVector other)
    {
        return new ModelVector(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);
    }

    /// <summary>
    ///     Returns the direction of the vector.
    /// </summary>
    /// <returns>The vector of the length 1, or <see cref="Zero" /> if the vector has no direction.</returns>
    public ModelVector Normalize()
    {
        var length = Length;

        return length < Tolerance ? Zero : new ModelVector(X / length, Y / length, Z / length);
    }
}
