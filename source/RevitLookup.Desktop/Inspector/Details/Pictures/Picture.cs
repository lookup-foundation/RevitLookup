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
using Avalonia.Media;
using Avalonia.Media.Imaging;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Values;
using MaterialLayer = LookupFoundation.UI.Avalonia.Inspection.MaterialLayer;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents the picture of a value or an object.
/// </summary>
/// <remarks>The picture depends only on the kind of the value and the data of a descriptor.</remarks>
internal closed record Picture
{
    /// <summary>
    ///     The number of the characters that a line of the details shows.
    /// </summary>
    public const int MaxLineLength = 60;

    /// <summary>
    ///     The largest difference between two coordinates or two lengths that are equal.
    /// </summary>
    /// <remarks>The Revit API compares coordinates with the same tolerance.</remarks>
    protected const double CoordinateTolerance = 1e-9;

    /// <summary>
    ///     Creates a <see cref="Picture" /> from the value of a member.
    /// </summary>
    /// <param name="member">The member with its value.</param>
    /// <param name="fullText">The full text of the value, or <see langword="null" /> if the member contains it.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The <see cref="Picture" />, or <see langword="null" /> if a line of the details is sufficient for the value.</returns>
    public static Picture? Create(InspectedMember member, string? fullText, int? decimalDigitCount)
    {
        return member is { Value: { } value, Options: { Count: > 1 } options } && OptionsPicture.Create(options, value) is { } picture ? picture : Create(member.Value, fullText, decimalDigitCount);
    }

    /// <summary>
    ///     Creates a <see cref="Picture" /> from a value.
    /// </summary>
    /// <param name="value">The value, or <see langword="null" />.</param>
    /// <param name="fullText">The full text of the value, or <see langword="null" /> if the value contains it.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The <see cref="Picture" />, or <see langword="null" /> if a line of the details is sufficient for the value.</returns>
    public static Picture? Create(InspectedValue? value, string? fullText, int? decimalDigitCount)
    {
        return value switch
        {
            VectorValue vector when Math.Abs(Math.Sqrt(vector.X * vector.X + vector.Y * vector.Y + vector.Z * vector.Z) - 1) <= CoordinateTolerance => new DirectionPicture(new Vector3D(vector.X, vector.Y, vector.Z)),
            VectorValue { Quantities: { } coordinates } => PointPicture.Create(coordinates, decimalDigitCount),
            ColorValue colorValue when Color.TryParse(colorValue.Hex, out var color) => new ColorPicture(color),
            TextValue { IsLong: true } text => new TextPicture(fullText ?? (text.IsCut ? $"{text.Text}…" : text.Text)),
            _ => null
        };
    }

    /// <summary>
    ///     Creates a <see cref="Picture" /> from the data of a descriptor.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <param name="inspectedObject">The object that has the data.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The <see cref="Picture" />, or <see langword="null" /> if the data contains nothing to draw.</returns>
    public static Picture? Create(ObjectPreview preview, InspectedObject inspectedObject, int? decimalDigitCount)
    {
        return preview switch
        {
            CompoundStructurePreview { Layers.Count: > 0 } structure => LayersPicture.Create(structure, decimalDigitCount),
            RoomBoundaryPreview boundary => BoundaryPicture.Create(boundary),
            ShapePreview shape => ShapePicture.Create(shape, inspectedObject, decimalDigitCount),
            SheetPreview { WidthMillimeters: > 0, HeightMillimeters: > 0 } sheet => SheetPicture.Create(sheet),
            ColorPreview value when Color.TryParse(value.Color, out var color) => new ColorPicture(color),
            ImagePreview image => ImagePicture.Create(image),
            _ => null
        };
    }
}

/// <summary>
///     Represents the place of a picture that Revit hasn't returned.
/// </summary>
/// <param name="Kind">The kind of the picture.</param>
internal sealed record PendingPicture(PreviewKind Kind) : Picture
{
    private const double RowSpacing = 8;
    private const double CommandHeight = 32;

    /// <summary>
    ///     Gets the expected number of the layers below the picture.
    /// </summary>
    public int LayerCount { get; init; }

    /// <summary>
    ///     Gets the height of the frame around the picture.
    /// </summary>
    public double FrameHeight => Kind is PreviewKind.Shape or PreviewKind.RoomBoundary or PreviewKind.Sheet ? 208 : 160;

    /// <summary>
    ///     Gets the height of the frame and the rows below it: the commands of a geometry or the layers.
    /// </summary>
    public double Height => Kind switch
    {
        PreviewKind.Shape => FrameHeight + RowSpacing + CommandHeight,
        PreviewKind.CompoundStructure when LayerCount > 0 => FrameHeight + RowSpacing + LayerCount * LayersPicture.LayerHeight,
        _ => FrameHeight
    };
}

/// <summary>
///     Represents a unit vector.
/// </summary>
/// <param name="Direction">The vector.</param>
internal sealed record DirectionPicture(Vector3D Direction) : Picture;

/// <summary>
///     Represents a point.
/// </summary>
internal sealed record PointPicture : Picture
{
    /// <summary>
    ///     Gets the coordinates in the internal unit of Revit. A coordinate is zero within the tolerance of the Revit API.
    /// </summary>
    public required Vector3D Point { get; init; }

    /// <summary>
    ///     Gets the first coordinate with its unit in the selected units.
    /// </summary>
    public required string XText { get; init; }

    /// <summary>
    ///     Gets the second coordinate with its unit in the selected units.
    /// </summary>
    public required string YText { get; init; }

    /// <summary>
    ///     Gets the third coordinate with its unit in the selected units.
    /// </summary>
    public required string ZText { get; init; }

    /// <summary>
    ///     Creates a <see cref="PointPicture" /> from the coordinates of a point.
    /// </summary>
    /// <param name="coordinates">The three coordinates.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The <see cref="PointPicture" />.</returns>
    public static PointPicture Create(IReadOnlyList<QuantityValue> coordinates, int? decimalDigitCount)
    {
        return new PointPicture
        {
            Point = new Vector3D(GetNumber(coordinates[0]), GetNumber(coordinates[1]), GetNumber(coordinates[2])),
            XText = GetText(coordinates[0]),
            YText = GetText(coordinates[1]),
            ZText = GetText(coordinates[2])
        };

        static double GetNumber(QuantityValue coordinate)
        {
            return Math.Abs(coordinate.InternalValue) <= CoordinateTolerance ? 0 : coordinate.InternalValue;
        }

        string GetText(QuantityValue coordinate)
        {
            return NumberText.Round(coordinate, coordinate.Text, decimalDigitCount);
        }
    }
}

/// <summary>
///     Represents a color.
/// </summary>
/// <param name="Color">The color.</param>
internal sealed record ColorPicture(Color Color) : Picture;

/// <summary>
///     Represents a text that is longer than a line of the details.
/// </summary>
/// <param name="Text">The text.</param>
internal sealed record TextPicture(string Text) : Picture;

/// <summary>
///     Represents the layers of a wall, a floor, a roof, or a ceiling.
/// </summary>
internal sealed record LayersPicture : Picture
{
    /// <summary>
    ///     The height of the row of a layer.
    /// </summary>
    public const double LayerHeight = 30;

    /// <summary>
    ///     Gets the layers from the exterior side to the interior side.
    /// </summary>
    public required IReadOnlyList<LayerItem> Layers { get; init; }

    /// <summary>
    ///     Gets the thickness and the color of each layer for the cross section.
    /// </summary>
    public required IReadOnlyList<MaterialLayer> CrossSection { get; init; }

    /// <summary>
    ///     Gets the thickness of all layers with its unit.
    /// </summary>
    public required string Thickness { get; init; }

    /// <summary>
    ///     Creates a <see cref="LayersPicture" /> from the data of a descriptor.
    /// </summary>
    /// <param name="structure">The layers and their thickness.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The <see cref="LayersPicture" />.</returns>
    public static LayersPicture Create(CompoundStructurePreview structure, int? decimalDigitCount)
    {
        var layers = structure.Layers.Select(layer => LayerItem.Create(layer, decimalDigitCount)).ToArray();

        return new LayersPicture
        {
            Layers = layers,
            CrossSection = structure.Layers.Zip(layers, static (layer, item) => new MaterialLayer(layer.WidthMillimeters, item.Color)).ToArray(),
            Thickness = NumberText.Round(structure.Width, structure.Width.Text, decimalDigitCount)
        };
    }
}

/// <summary>
///     Represents a sheet and the views on it.
/// </summary>
/// <param name="Size">The size of the sheet in millimeters.</param>
/// <param name="Viewports">The places of the views in millimeters. The origin is the bottom left corner of the sheet.</param>
internal sealed record SheetPicture(Size Size, IReadOnlyList<Rect> Viewports) : Picture
{
    /// <summary>
    ///     Creates a <see cref="SheetPicture" /> from the data of a descriptor.
    /// </summary>
    /// <param name="preview">The size of the sheet and the places of the views.</param>
    /// <returns>The <see cref="SheetPicture" />.</returns>
    public static SheetPicture Create(SheetPreview preview)
    {
        var viewports = preview.Viewports.Select(static viewport => new Rect(viewport.XMillimeters, viewport.YMillimeters, viewport.WidthMillimeters, viewport.HeightMillimeters)).ToArray();

        return new SheetPicture(new Size(preview.WidthMillimeters, preview.HeightMillimeters), viewports);
    }
}

/// <summary>
///     Represents the pixels of an image.
/// </summary>
/// <param name="Bitmap">The image, which can have fewer pixels than the image in Revit.</param>
internal sealed record ImagePicture(Bitmap Bitmap) : Picture, IDisposable
{
    /// <summary>
    ///     Creates an <see cref="ImagePicture" /> from the bytes of a file.
    /// </summary>
    /// <param name="preview">The bytes.</param>
    /// <returns>The <see cref="ImagePicture" />.</returns>
    public static ImagePicture Create(ImagePreview preview)
    {
        using var content = new MemoryStream(preview.Content, writable: false);

        return new ImagePicture(new Bitmap(content));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Bitmap.Dispose();
    }
}

/// <summary>
///     Represents the values of a member of a set.
/// </summary>
/// <param name="Chart">The chart.</param>
internal sealed record DistributionPicture(ChartContent Chart) : Picture;
