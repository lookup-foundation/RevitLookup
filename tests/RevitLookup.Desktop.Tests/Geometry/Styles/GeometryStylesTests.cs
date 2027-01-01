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
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Geometry.Styles.Definitions;
using RevitLookup.Desktop.Settings;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Geometry.Styles;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class GeometryStylesTests
{
    [Test]
    public async Task Update_EachOption_ChangesOnlyItself(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var styles = desktop.GetService<GeometryStyles>();
        var changes = styles.Shapes.SelectMany(CreateChanges).ToArray();

        using (Assert.Multiple())
        {
            foreach (var (name, change) in changes)
            {
                // Act
                styles.Reset();
                var valuesBefore = ReadValues(styles);
                change();
                var changedNames = ReadValues(styles).Except(valuesBefore).Select(static value => value.Name);

                // Assert
                await Assert.That(changedNames).IsEquivalentTo([name]);
            }
        }

        await Assert.That(changes.Length).IsEqualTo(ReadValues(styles).Length);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task Reset_OneSet_PreservesOtherSetAndOtherKinds(int setIndex, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (solid, curve) = (desktop.GetKindStyle(ShapeKind.Solid), desktop.GetKindStyle(ShapeKind.Curve));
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
        var geometry = desktop.GetService<GeometryStyles>();
        var solid = desktop.GetKindStyle(ShapeKind.Solid);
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
    public async Task Settings_NextStart_AreSame(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var kindStyle = desktop.GetKindStyle(ShapeKind.Face);
        kindStyle.GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        kindStyle.GetColors(ColorSet.Dark).Parts[0].Color = Color.Parse("#445566");
        kindStyle.GetColors(ColorSet.Light).Parts[2].IsVisible = false;
        kindStyle.Sizes[1].Value = 150;

        // Act
        var text = await File.ReadAllTextAsync(GetPath(desktop), cancellationToken);
        var settings = JsonSerializer.Deserialize(text, SettingsJsonContext.Default.GeometrySettings)!;

        // Assert
        await Assert.That(settings.Face.Parts).IsEquivalentTo([new PartSettings { Part = ShapePart.Surface, LightColor = "#112233", DarkColor = "#445566" }, new PartSettings { Part = ShapePart.Normals, IsVisible = false }]);
        await Assert.That(settings.Face).IsEqualTo(kindStyle.Settings);
        await Assert.That(settings).IsEqualTo(new GeometrySettings { Face = kindStyle.Settings });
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
        var style = desktop.GetKindStyle(ShapeKind.Face).GetColors(ColorSet.Light).Style;

        using (Assert.Multiple())
        {
            await Assert.That(style.TransparencyPercent).IsEqualTo(100);
            await Assert.That(style.ExtrusionMillimeters).IsEqualTo(0);
            await Assert.That(style.Parts![0].Color).IsEqualTo("#0078D4");
            await Assert.That(desktop.GetKindStyle(ShapeKind.Face).GetColors(ColorSet.Dark).Style.Parts![0].Color).IsEqualTo("#005A9E");
        }
    }

    private static string GetPath(ConnectedDesktop desktop)
    {
        return Path.Combine(desktop.Folders.RoamingDataPath, "2027", "Settings", "Geometry.json");
    }

    private static IEnumerable<(string Name, Action Change)> CreateChanges(ShapeKindStyle shape)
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

    private static (string Name, object Value)[] ReadValues(GeometryStyles styles)
    {
        return
        [
            ..styles.Shapes.SelectMany(static shape => shape.GetColors(ColorSet.Light).Parts.Select(part => ($"{shape.Name}, visibility of {part.Name}", (object)part.IsVisible))),
            ..styles.Shapes.SelectMany(static shape => ColorSet.All.SelectMany(set => shape.GetColors(set).Parts.Where(static part => part.HasColor).Select(part => ($"{shape.Name}, {set.Theme} color of {part.Name}", (object)part.Color)))),
            ..styles.Shapes.SelectMany(static shape => shape.Sizes.Select(size => ($"{shape.Name}, {size.Definition.Name}", (object)size.Value)))
        ];
    }
}
