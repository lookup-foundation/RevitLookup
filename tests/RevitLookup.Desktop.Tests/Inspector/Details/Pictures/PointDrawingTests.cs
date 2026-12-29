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
using Avalonia.Controls.Documents;
using Avalonia.Media;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class PointDrawingTests
{
    private const string WindowFont = "fonts:Inter#Inter";
    private const double PointRadius = 4;
    private const double Tolerance = 0.001;

    /// <summary>
    ///     The width in the narrowest pane.
    /// </summary>
    private const int NarrowWidth = 136;

    private const int DefaultWidth = 256;
    private const int Height = 160;

    private static readonly Vector3D PointWithAllDigits = new(-66.6160274779199, 95.1443569553806, -0.820209973753281);
    private static readonly double[] Feet = [-100, -9.6875, -0.1, 0, 0.1, 9.6875, 100];

    [Test]
    public async Task CreateLayout_AnyPoint_IsOnSideOfItsCoordinates()
    {
        foreach (var point in CreatePoints())
        {
            // Act
            var layout = CreateLayout(point, ProjectUnits.Metric, DefaultWidth);

            // Assert
            var origin = layout.Axes.Origin;
            var height = layout.Foot.Y - layout.Place.Y;
            using (Assert.Multiple())
            {
                await Assert.That(GetSign(layout.FirstCoordinate.X - origin.X)).IsEqualTo(Math.Sign(point.X)).Because($"{point} has the first axis to the right");
                await Assert.That(GetSign(layout.SecondCoordinate.X - origin.X)).IsEqualTo(Math.Sign(point.Y)).Because($"{point} has the second axis to the right");
                await Assert.That(GetSign(height)).IsEqualTo(Math.Sign(point.Z)).Because($"{point} has the third axis to the top");
                await Assert.That(Point.Distance(layout.Foot - layout.FirstCoordinate, layout.SecondCoordinate - origin)).IsLessThan(Tolerance).Because($"{point} has parallel lines to its coordinates");
                await Assert.That(layout.Place.X).IsEqualTo(layout.Foot.X).Within(Tolerance);
            }
        }

        static int GetSign(double distance) => Math.Abs(distance) < Tolerance ? 0 : Math.Sign(distance);
    }

    [Test]
    public async Task CreateLayout_AnyPoint_HasVisibleCoordinatesInTheirOrder()
    {
        foreach (var point in CreatePoints())
        {
            // Act
            var layout = CreateLayout(point, ProjectUnits.Metric, DefaultWidth);

            // Assert
            var origin = layout.Axes.Origin;
            (double Feet, double Length)[] coordinates =
            [
                (Math.Abs(point.X), Point.Distance(origin, layout.FirstCoordinate)),
                (Math.Abs(point.Y), Point.Distance(origin, layout.SecondCoordinate)),
                (Math.Abs(point.Z), Point.Distance(layout.Foot, layout.Place))
            ];
            using (Assert.Multiple())
            {
                await Assert.That(coordinates.Where(static coordinate => coordinate.Feet > 0)).All(static coordinate => coordinate.Length > 2 * PointRadius).Because($"each coordinate of {point} is visible beside the point");
                await Assert.That(coordinates.OrderBy(static coordinate => coordinate.Feet).Select(static coordinate => Math.Round(coordinate.Length, 3))).IsInOrder().Because($"{point} has one scale");
            }
        }
    }

    [Test]
    [Arguments(NarrowWidth)]
    [Arguments(DefaultWidth)]
    [Arguments(708)]
    public async Task CreateLayout_AnyPoint_HasLabelsBesideThePointAndEachOther(int width)
    {
        foreach (var (units, point) in new[] { ProjectUnits.Metric, ProjectUnits.Imperial }.SelectMany(static units => CreatePoints().Select(point => (units, point))))
        {
            // Act
            var layout = CreateLayout(point, units, width);

            // Assert
            var labels = layout.Labels.Select(static label => label.Bounds).ToArray();
            var frame = new Rect(0, 0, width, Height);
            var place = new Rect(layout.Place - new Point(PointRadius, PointRadius), new Size(2 * PointRadius, 2 * PointRadius));
            using (Assert.Multiple())
            {
                await Assert.That(labels).Count().IsEqualTo(6);
                await Assert.That(labels).All(label => frame.Contains(label.TopLeft) && frame.Contains(label.BottomRight)).Because($"{point} has its labels inside {width}");
                await Assert.That(labels).All(label => !label.Intersects(place)).Because($"{point} is beside its labels at {width}");
                await Assert.That(labels.Index().All(label => labels.Skip(label.Index + 1).All(next => !next.Intersects(label.Item)))).IsTrue().Because($"{point} has separate labels at {width}");
                await Assert.That(frame.Contains(place.TopLeft) && frame.Contains(place.BottomRight)).IsTrue();
            }
        }
    }

    [Test]
    public async Task CreateLayout_NarrowPane_HasCompleteValues()
    {
        // Arrange
        var point = new Vector3D(-100, -9.6875, 100);

        foreach (var units in new[] { ProjectUnits.Metric, ProjectUnits.Imperial })
        {
            // Act
            var narrowWidths = CreateLayout(point, units, NarrowWidth).Labels.Select(static label => label.Text.Width);
            var completeWidths = CreateLayout(point, units, DefaultWidth).Labels.Select(static label => label.Text.Width);

            // Assert
            await Assert.That(narrowWidths).IsEquivalentTo(completeWidths);
        }
    }

    [Test]
    public async Task CreateLayout_AllDigits_HasCompleteValuesInDefaultPane()
    {
        // Arrange
        var drawing = CreateDrawing(PointWithAllDigits, ProjectUnits.Metric, out var picture, decimalDigitCount: null);

        // Act
        var layout = drawing.CreateLayout(picture, new Size(DefaultWidth, Height));
        var wideLayout = drawing.CreateLayout(picture, new Size(2 * DefaultWidth, Height));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(layout.Labels.Select(static label => label.Text.Width)).IsEquivalentTo(wideLayout.Labels.Select(static label => label.Text.Width));
            await Assert.That(layout.Labels).All(static label => label.Bounds.X >= 0 && label.Bounds.Right <= DefaultWidth);
        }
    }

    [Test]
    public async Task CreateLayout_AllDigitsInNarrowPane_HasVisibleCoordinates()
    {
        // Act
        var layout = CreateDrawing(PointWithAllDigits, ProjectUnits.Metric, out var picture, decimalDigitCount: null).CreateLayout(picture, new Size(NarrowWidth, Height));

        // Assert
        var origin = layout.Axes.Origin;
        using (Assert.Multiple())
        {
            await Assert.That(new[] { Point.Distance(origin, layout.FirstCoordinate), Point.Distance(origin, layout.SecondCoordinate), Point.Distance(layout.Foot, layout.Place) }).All(static length => length > PointRadius);
            await Assert.That(layout.Labels).All(static label => label.Bounds.X >= 0 && label.Bounds.Right <= NarrowWidth);
        }
    }

    [Test]
    [Arguments(0, 0)]
    [Arguments(1, 1)]
    [Arguments(40, 160)]
    public async Task CreateLayout_SmallDrawing_HasFinitePlaces(int width, int height)
    {
        // Act
        var layout = CreateDrawing(new Vector3D(10, -2, 0.1), ProjectUnits.Metric, out var picture).CreateLayout(picture, new Size(width, height));

        // Assert
        await Assert.That(double.IsFinite(layout.Place.X) && double.IsFinite(layout.Place.Y)).IsTrue();
    }

    [Test]
    public async Task Render_ZeroPoint_DrawsPointAtOrigin()
    {
        // Act
        var layout = CreateLayout(default, ProjectUnits.Metric, DefaultWidth);
        var pixels = ReadPixels(default);

        // Assert
        var points = pixels.Index().Where(static pixel => pixel.Item == Colors.Red).Select(static pixel => new Point(pixel.Index % DefaultWidth + 0.5, pixel.Index / DefaultWidth + 0.5)).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(layout.Place).IsEqualTo(layout.Axes.Origin);
            await Assert.That(points).IsNotEmpty();
            await Assert.That(points).All(point => Point.Distance(point, layout.Axes.Origin) <= PointRadius);
        }
    }

    [Test]
    public async Task Render_NegativeCoordinate_AddsSideOfItsAxis()
    {
        // Arrange
        var directions = new[] { new Vector3D(1, 0, 0), new Vector3D(0, 1, 0), new Vector3D(0, 0, 1) };

        foreach (var direction in directions)
        {
            // Act
            var layout = CreateLayout(-direction * 10, ProjectUnits.Metric, DefaultWidth);
            var place = layout.Axes.Project(-direction * 0.95).ToPoint();
            var negativePixel = ReadPixels(-direction * 10)[(int)place.Y * DefaultWidth + (int)place.X];
            var positivePixel = ReadPixels(direction * 10)[(int)place.Y * DefaultWidth + (int)place.X];

            // Assert
            await Assert.That((negativePixel.A > 0, positivePixel.A > 0)).IsEqualTo((true, false)).Because($"only {-direction} requires the other side");
        }
    }

    private static IEnumerable<Vector3D> CreatePoints()
    {
        return Feet.SelectMany(static x => Feet.SelectMany(y => Feet.Select(z => new Vector3D(x, y, z))));
    }

    private static PointLayout CreateLayout(Vector3D point, ProjectUnits units, int width)
    {
        return CreateDrawing(point, units, out var picture).CreateLayout(picture, new Size(width, Height));
    }

    private static Color[] ReadPixels(Vector3D point)
    {
        return CreateDrawing(point, ProjectUnits.Metric, out _).ReadPixels(new PixelSize(DefaultWidth, Height));
    }

    private static PointDrawing CreateDrawing(Vector3D point, ProjectUnits units, out PointPicture picture, int? decimalDigitCount = 2)
    {
        var coordinates = new[] { point.X, point.Y, point.Z }.Select(feet => units.Convert(new SampleQuantity(feet, QuantityKind.Length))).ToArray();
        picture = PointPicture.Create(coordinates, decimalDigitCount);

        return new PointDrawing
        {
            Picture = picture,
            AccentBrush = Brushes.Red,
            LabelBrush = Brushes.Blue,
            [TextElement.FontFamilyProperty] = new FontFamily(WindowFont)
        };
    }
}
