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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Represents an image that shows a part of a brick wall.
/// </summary>
internal sealed class SampleImage : SampleObject
{
    private const int RowCount = 8;
    private const int BricksInRow = 4;

    // An image with 32 rows has four pixels in each row of bricks, and the center of the first one is at 1/8 of the row
    private const double JointPart = 0.15;

    private const uint BrickColor = 0xFFAA5C46;
    private const uint JointColor = 0xFFE4E2DC;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleImage" /> class.
    /// </summary>
    /// <param name="type">The full name of the class.</param>
    /// <param name="width">The number of pixels in a row.</param>
    /// <param name="height">The number of rows.</param>
    public SampleImage(string type, int width, int height) : base(type, $"{width} × {height} pixels")
    {
        Width = width;
        Height = height;
        Definition = new ApiType
        {
            Name = type,
            Members =
            [
                new ApiMember { Kind = MemberKind.Property, Name = "Width", ReturnType = "System.Double" },
                new ApiMember { Kind = MemberKind.Property, Name = "Height", ReturnType = "System.Double" }
            ]
        };
    }

    /// <summary>
    ///     Gets the number of pixels in a row.
    /// </summary>
    public int Width { get; }

    /// <summary>
    ///     Gets the number of rows.
    /// </summary>
    public int Height { get; }

    /// <inheritdoc />
    public override PreviewKind? PreviewKind => Contracts.Inspection.Previews.PreviewKind.Image;

    /// <inheritdoc />
    public override ObjectPreview CreatePreview(ProjectUnits units)
    {
        return CreatePreview(Width, Height);
    }

    /// <summary>
    ///     Creates the data of the drawing with a limited size.
    /// </summary>
    /// <param name="maxWidth">The maximum number of pixels in a row.</param>
    /// <param name="maxHeight">The maximum number of rows.</param>
    /// <returns>The pixels with the proportions of the image.</returns>
    public ImagePreview CreatePreview(int maxWidth, int maxHeight)
    {
        var scale = Math.Min(1, Math.Min(maxWidth / (double)Width, maxHeight / (double)Height));
        var width = Math.Max((int)Math.Round(Width * scale), 1);
        var height = Math.Max((int)Math.Round(Height * scale), 1);

        return new ImagePreview { MediaType = "image/png", Content = PngFile.Create(width, height, GetColor) };
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "Width" => Width,
            "Height" => Height,
            _ => null
        };
    }

    private static uint GetColor(double x, double y)
    {
        var row = (int)(y * RowCount);
        var column = x * BricksInRow + (row % 2) / 2d;
        var isJoint = y * RowCount - row < JointPart || (column - Math.Floor(column)) * RowCount / BricksInRow < JointPart;

        return isJoint ? JointColor : BrickColor;
    }
}
