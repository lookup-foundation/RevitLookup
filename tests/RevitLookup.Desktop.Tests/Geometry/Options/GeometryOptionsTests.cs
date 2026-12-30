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

using System.Text.Json;
using Avalonia.Media;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Settings;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Geometry.Options;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class GeometryOptionsTests
{
    [Test]
    [Arguments(ShapeKind.BoundingBox, "Surface #1E90FF, Edges #1E51FF, Axes #FF591E", "Transparency 60 %")]
    [Arguments(ShapeKind.Face, "Surface #1E90FF, Mesh #1E51FF, Normal #FF591E", "Transparency 20 %, Extrusion 0 mm")]
    [Arguments(ShapeKind.Mesh, "Surface #1E90FF, Mesh #1E51FF, Normals #FF591E", "Transparency 20 %, Extrusion 0 mm")]
    [Arguments(ShapeKind.Solid, "Faces #1E90FF, Edges #1E51FF", "Transparency 20 %, Scale 100 %")]
    [Arguments(ShapeKind.Curve, "Surface #1E90FF, Curve #1E51FF, Direction #FF591E", "Transparency 20 %, Diameter 50 mm")]
    [Arguments(ShapeKind.CurveLoop, "Surface #1E90FF, Curves #1E51FF, Direction #FF591E", "Transparency 20 %, Diameter 50 mm")]
    [Arguments(ShapeKind.Point, "Planes, X axis #D7494C, Y axis #218C21, Z axis #0078D4", "Transparency 0 %, Axis length 150 mm")]
    public async Task Find_FirstStart_HasDefaultsOfDesign(ShapeKind kind, string expectedParts, string expectedSizes, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var options = desktop.GetOptions(kind);

        // Assert
        await Assert.That(string.Join(", ", options.Parts.Select(static part => part.HasColor ? $"{part.Name} {PartDefinition.Format(part.Color)}" : part.Name))).IsEqualTo(expectedParts);
        await Assert.That(string.Join(", ", options.Sizes.Select(static size => $"{size.Definition.Name} {size.Text}"))).IsEqualTo(expectedSizes);
        await Assert.That(options.Parts).All(static part => part.IsVisible);
    }

    [Test]
    public async Task Update_EachOption_ChangesOnlyItself(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var options = desktop.GetService<GeometryOptions>();
        var changes = options.Shapes.SelectMany(CreateChanges).ToArray();

        using (Assert.Multiple())
        {
            foreach (var (name, change) in changes)
            {
                // Act
                options.Reset();
                var valuesBefore = ReadValues(options);
                change();
                var changedNames = ReadValues(options).Except(valuesBefore).Select(static value => value.Name);

                // Assert
                await Assert.That(changedNames).IsEquivalentTo([name]);
            }
        }

        await Assert.That(changes.Length).IsEqualTo(ReadValues(options).Length);
    }

    [Test]
    public async Task Reset_Kind_PreservesOtherKinds(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (solid, curve) = (desktop.GetOptions(ShapeKind.Solid), desktop.GetOptions(ShapeKind.Curve));
        solid.Sizes[0].Value = 40;
        curve.Sizes[0].Value = 40;

        // Act
        solid.Reset();

        // Assert
        await Assert.That(solid.Sizes[0].Value).IsEqualTo(20);
        await Assert.That(curve.Sizes[0].Value).IsEqualTo(40);
    }

    [Test]
    public async Task Settings_NextStart_AreSame(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var options = desktop.GetOptions(ShapeKind.Face);
        options.Parts[0].Color = Color.Parse("#112233");
        options.Parts[2].IsVisible = false;
        options.Sizes[1].Value = 150;

        // Act
        var text = await File.ReadAllTextAsync(GetPath(desktop), cancellationToken);
        var settings = JsonSerializer.Deserialize(text, SettingsJsonContext.Default.GeometrySettings)!;

        // Assert
        await Assert.That(settings.Face).IsEqualTo(options.Settings);
        await Assert.That(settings).IsEqualTo(new GeometrySettings { Face = options.Settings });
    }

    [Test]
    public async Task Style_InvalidValuesInFile_HasDefaultsAndLimits(CancellationToken cancellationToken)
    {
        // Arrange
        const string text = """{ "face": { "transparencyPercent": 500, "extrusionMillimeters": -10, "parts": [{ "part": "surface", "color": "abc", "isVisible": true }] } }""";

        // Act
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetPath(desktop))!);
            File.WriteAllText(GetPath(desktop), text);
        });

        // Assert
        var style = desktop.GetOptions(ShapeKind.Face).Style;

        using (Assert.Multiple())
        {
            await Assert.That(style.TransparencyPercent).IsEqualTo(100);
            await Assert.That(style.ExtrusionMillimeters).IsEqualTo(0);
            await Assert.That(style.Parts![0].Color).IsEqualTo("#1E90FF");
        }
    }

    private static string GetPath(ConnectedDesktop desktop)
    {
        return Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings", "Geometry.json");
    }

    private static IEnumerable<(string Name, Action Change)> CreateChanges(ShapeOptions shape)
    {
        foreach (var part in shape.Parts)
        {
            yield return ($"{shape.Name}, visibility of {part.Name}", () => part.IsVisible = false);

            if (part.HasColor)
            {
                yield return ($"{shape.Name}, color of {part.Name}", () => part.Color = Color.Parse("#112233"));
            }
        }

        foreach (var size in shape.Sizes)
        {
            yield return ($"{shape.Name}, {size.Definition.Name}", () => size.Value = size.Definition.Maximum);
        }
    }

    private static (string Name, object Value)[] ReadValues(GeometryOptions options)
    {
        return
        [
            ..options.Shapes.SelectMany(static shape => shape.Parts.Select(part => ($"{shape.Name}, visibility of {part.Name}", (object)part.IsVisible))),
            ..options.Shapes.SelectMany(static shape => shape.Parts.Where(static part => part.HasColor).Select(part => ($"{shape.Name}, color of {part.Name}", (object)part.Color))),
            ..options.Shapes.SelectMany(static shape => shape.Sizes.Select(size => ($"{shape.Name}, {size.Definition.Name}", (object)size.Value)))
        ];
    }
}
