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
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Geometry.Options;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class GeometryOptionsTests
{
    [Test]
    [Arguments(ShapeKind.BoundingBox, "Surface #0078D4, Edges #002642, Axes #FF591E", "Surface #005A9E, Edges #A6D8FF, Axes #FF591E", "Transparency 60 %")]
    [Arguments(ShapeKind.Face, "Surface #0078D4, Mesh #002642, Normal #FF591E", "Surface #005A9E, Mesh #A6D8FF, Normal #FF591E", "Transparency 20 %, Extrusion 0 mm")]
    [Arguments(ShapeKind.Mesh, "Surface #0078D4, Mesh #002642, Normals #FF591E", "Surface #005A9E, Mesh #A6D8FF, Normals #FF591E", "Transparency 20 %, Extrusion 0 mm")]
    [Arguments(ShapeKind.Solid, "Faces #0078D4, Edges #002642", "Faces #005A9E, Edges #A6D8FF", "Transparency 20 %, Scale 100 %")]
    [Arguments(ShapeKind.Curve, "Surface #0078D4, Curve #002642, Direction #FF591E", "Surface #005A9E, Curve #A6D8FF, Direction #FF591E", "Transparency 20 %, Diameter 50 mm")]
    [Arguments(ShapeKind.CurveLoop, "Surface #0078D4, Curves #002642, Direction #FF591E", "Surface #005A9E, Curves #A6D8FF, Direction #FF591E", "Transparency 20 %, Diameter 50 mm")]
    [Arguments(ShapeKind.Point, "Planes, X axis #D7494C, Y axis #218C21, Z axis #0078D4", "Planes, X axis #D7494C, Y axis #218C21, Z axis #0078D4", "Transparency 0 %, Axis length 150 mm")]
    public async Task Find_FirstStart_HasDefaultsOfDesign(ShapeKind kind, string expectedLightParts, string expectedDarkParts, string expectedSizes, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var options = desktop.GetOptions(kind);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(DescribeParts(options.GetColors(ColorSet.Light))).IsEqualTo(expectedLightParts);
            await Assert.That(DescribeParts(options.GetColors(ColorSet.Dark))).IsEqualTo(expectedDarkParts);
            await Assert.That(string.Join(", ", options.Sizes.Select(static size => $"{size.Definition.Name} {size.Text}"))).IsEqualTo(expectedSizes);
            await Assert.That(ColorSet.All.SelectMany(set => options.GetColors(set).Parts)).All(static part => part.IsVisible);
            await Assert.That(options.HasChanges).IsFalse();
        }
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
    [Arguments(0)]
    [Arguments(1)]
    public async Task Reset_OneSet_PreservesOtherSetAndOtherKinds(int setIndex, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (solid, curve) = (desktop.GetOptions(ShapeKind.Solid), desktop.GetOptions(ShapeKind.Curve));
        var (colors, otherColors) = (solid.GetColors(ColorSet.All[setIndex]), solid.GetColors(ColorSet.All[1 - setIndex]));
        colors.Parts[0].Color = Color.Parse("#112233");
        otherColors.Parts[0].Color = Color.Parse("#445566");
        colors.Parts[1].IsVisible = false;
        solid.Sizes[0].Value = 40;
        curve.Sizes[0].Value = 40;

        // Act
        colors.ResetCommand.Execute(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(colors.HasChanges).IsFalse();
            await Assert.That(otherColors.Parts[0].Color).IsEqualTo(Color.Parse("#445566"));
            await Assert.That(otherColors.Parts[1].IsVisible).IsTrue();
            await Assert.That(solid.Sizes[0].Value).IsEqualTo(20);
            await Assert.That(curve.Sizes[0].Value).IsEqualTo(40);
        }
    }

    [Test]
    public async Task ResetCommand_ChangedValue_IsAvailableForItsSet(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var geometry = desktop.GetService<GeometryOptions>();
        var solid = desktop.GetOptions(ShapeKind.Solid);
        var (light, dark) = (solid.GetColors(ColorSet.Light), solid.GetColors(ColorSet.Dark));
        var (surface, defaultColor) = (light.Parts[0], light.Parts[0].Color);

        // Act
        var states = new List<(string Change, bool Light, bool Dark, bool Geometry)>();
        AddState("none", static () => { });
        AddState("light color", () => surface.Color = Color.Parse("#112233"));
        AddState("default light color", () => surface.Color = defaultColor);
        AddState("dark color", () => dark.Parts[0].Color = Color.Parse("#112233"));
        AddState("defaults of the dark set", () => dark.ResetCommand.Execute(null));
        AddState("visibility", () => surface.IsVisible = false);
        AddState("defaults of the light set", () => light.ResetCommand.Execute(null));
        AddState("size", () => solid.Sizes[0].Value = 40);
        AddState("all defaults", () => geometry.ResetCommand.Execute(null));

        // Assert
        await Assert.That(states).IsEquivalentTo(
        [
            ("none", false, false, false),
            ("light color", true, false, true),
            ("default light color", false, false, false),
            ("dark color", false, true, true),
            ("defaults of the dark set", false, false, false),
            ("visibility", true, true, true),
            ("defaults of the light set", false, false, false),
            ("size", true, true, true),
            ("all defaults", false, false, false)
        ], CollectionOrdering.Matching);

        void AddState(string name, Action change)
        {
            change();
            states.Add((name, light.ResetCommand.CanExecute(null), dark.ResetCommand.CanExecute(null), geometry.ResetCommand.CanExecute(null)));
        }
    }

    [Test]
    public async Task Style_ColorOfOtherSet_IsSame(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var solid = desktop.GetOptions(ShapeKind.Solid);
        var style = solid.GetColors(ColorSet.Light).Style;

        // Act
        solid.GetColors(ColorSet.Dark).Parts[0].Color = Color.Parse("#112233");

        // Assert
        await Assert.That(solid.GetColors(ColorSet.Light).Style).IsSameReferenceAs(style);
    }

    [Test]
    public async Task Settings_NextStart_AreSame(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var options = desktop.GetOptions(ShapeKind.Face);
        options.GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        options.GetColors(ColorSet.Dark).Parts[0].Color = Color.Parse("#445566");
        options.GetColors(ColorSet.Light).Parts[2].IsVisible = false;
        options.Sizes[1].Value = 150;

        // Act
        var text = await File.ReadAllTextAsync(GetPath(desktop), cancellationToken);
        var settings = JsonSerializer.Deserialize(text, SettingsJsonContext.Default.GeometrySettings)!;

        // Assert
        await Assert.That(settings.Face.Parts).IsEquivalentTo([new PartSettings { Part = ShapePart.Surface, LightColor = "#112233", DarkColor = "#445566" }, new PartSettings { Part = ShapePart.Normals, IsVisible = false }]);
        await Assert.That(settings.Face).IsEqualTo(options.Settings);
        await Assert.That(settings).IsEqualTo(new GeometrySettings { Face = options.Settings });
    }

    [Test]
    public async Task Style_InvalidValuesInFile_HasDefaultsAndLimits(CancellationToken cancellationToken)
    {
        // Arrange
        const string text = """{ "face": { "transparencyPercent": 500, "extrusionMillimeters": -10, "parts": [{ "part": "surface", "lightColor": "abc", "darkColor": "", "isVisible": true }] } }""";

        // Act
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetPath(desktop))!);
            File.WriteAllText(GetPath(desktop), text);
        });

        // Assert
        var style = desktop.GetOptions(ShapeKind.Face).GetColors(ColorSet.Light).Style;

        using (Assert.Multiple())
        {
            await Assert.That(style.TransparencyPercent).IsEqualTo(100);
            await Assert.That(style.ExtrusionMillimeters).IsEqualTo(0);
            await Assert.That(style.Parts![0].Color).IsEqualTo("#0078D4");
            await Assert.That(desktop.GetOptions(ShapeKind.Face).GetColors(ColorSet.Dark).Style.Parts![0].Color).IsEqualTo("#005A9E");
        }
    }

    private static string GetPath(ConnectedDesktop desktop)
    {
        return Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings", "Geometry.json");
    }

    private static string DescribeParts(ShapeColors colors)
    {
        return string.Join(", ", colors.Parts.Select(static part => part.HasColor ? $"{part.Name} {PartDefinition.Format(part.Color)}" : part.Name));
    }

    private static IEnumerable<(string Name, Action Change)> CreateChanges(ShapeOptions shape)
    {
        foreach (var part in shape.GetColors(ColorSet.Light).Parts)
        {
            yield return ($"{shape.Name}, visibility of {part.Name}", () => part.IsVisible = false);
        }

        foreach (var set in ColorSet.All)
        {
            foreach (var part in shape.GetColors(set).Parts.Where(static part => part.HasColor))
            {
                yield return ($"{shape.Name}, {set.Theme} color of {part.Name}", () => part.Color = Color.Parse("#112233"));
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
            ..options.Shapes.SelectMany(static shape => shape.GetColors(ColorSet.Light).Parts.Select(part => ($"{shape.Name}, visibility of {part.Name}", (object)part.IsVisible))),
            ..options.Shapes.SelectMany(static shape => ColorSet.All.SelectMany(set => shape.GetColors(set).Parts.Where(static part => part.HasColor).Select(part => ($"{shape.Name}, {set.Theme} color of {part.Name}", (object)part.Color)))),
            ..options.Shapes.SelectMany(static shape => shape.Sizes.Select(size => ($"{shape.Name}, {size.Definition.Name}", (object)size.Value)))
        ];
    }
}
