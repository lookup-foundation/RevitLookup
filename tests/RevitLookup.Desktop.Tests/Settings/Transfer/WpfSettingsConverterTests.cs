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

using Avalonia.Media;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Settings.Transfer;
using RevitLookup.Desktop.Windows.Placement;

namespace RevitLookup.Desktop.Tests.Settings.Transfer;

internal sealed class WpfSettingsConverterTests : IDisposable
{
    private readonly WpfFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Test]
    [Arguments("Auto", WindowTheme.System)]
    [Arguments("Unknown", WindowTheme.System)]
    [Arguments("HighContrast", WindowTheme.System)]
    [Arguments("Light", WindowTheme.Light)]
    [Arguments("Dark", WindowTheme.Dark)]
    [Arguments("dark", WindowTheme.Dark)]
    [Arguments("Sepia", WindowTheme.System)]
    public async Task ConvertGeneral_Theme_ReturnsCurrentTheme(string theme, WindowTheme expectedTheme)
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeneral(Read($$"""{ "Theme": "{{theme}}" }"""));

        // Assert
        await Assert.That(settings).IsEqualTo(new GeneralSettings { Theme = expectedTheme });
    }

    [Test]
    [Arguments("None", WindowBackground.Solid)]
    [Arguments("Auto", WindowBackground.Solid)]
    [Arguments("Tabbed", WindowBackground.Blur)]
    [Arguments("Acrylic", WindowBackground.Acrylic)]
    [Arguments("Mica", WindowBackground.Mica)]
    public async Task ConvertGeneral_Background_ReturnsCurrentBackground(string background, WindowBackground expectedBackground)
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeneral(Read($$"""{ "Background": "{{background}}" }"""));

        // Assert
        await Assert.That(settings).IsEqualTo(new GeneralSettings { Background = expectedBackground });
    }

    [Test]
    [Arguments("true", true)]
    [Arguments("false", false)]
    public async Task ConvertGeneral_Switches_ReturnsTheirStates(string state, bool expectedState)
    {
        // Act
        var restoring = WpfSettingsConverter.ConvertGeneral(Read($$"""{ "UseSizeRestoring": {{state}} }"""));
        var modifyTab = WpfSettingsConverter.ConvertGeneral(Read($$"""{ "UseModifyTab": {{state}} }"""));

        // Assert
        await Assert.That(restoring).IsEqualTo(new GeneralSettings { IsWindowSizeRemembered = expectedState });
        await Assert.That(modifyTab).IsEqualTo(new GeneralSettings { HasModifyTabButton = expectedState });
    }

    [Test]
    public async Task ConvertGeneral_ValuesWithoutSuccessor_ReturnsDefaults()
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeneral(Read("""{ "Transition": "SlideLeft", "UseHardwareRendering": false }"""));

        // Assert
        await Assert.That(settings).IsEqualTo(new GeneralSettings());
    }

    [Test]
    [Arguments("true", true)]
    [Arguments("false", false)]
    public async Task ConvertMemberList_Options_ReturnsTheirStates(string state, bool expectedState)
    {
        // Act
        var fields = ConvertOption("IncludeFields");
        var rootMembers = ConvertOption("IncludeRoot");
        var unsupportedMembers = ConvertOption("IncludeUnsupported");
        var privateMembers = ConvertOption("IncludePrivate");
        var staticMembers = ConvertOption("IncludeStatic");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(fields).IsEqualTo(new MemberListSettings { HasFields = expectedState });
            await Assert.That(rootMembers).IsEqualTo(new MemberListSettings { HasRootMembers = expectedState });
            await Assert.That(unsupportedMembers).IsEqualTo(new MemberListSettings { HasMethodsWithParameters = expectedState });
            await Assert.That(privateMembers).IsEqualTo(new MemberListSettings { HasPrivateMembers = expectedState });
            await Assert.That(staticMembers).IsEqualTo(new MemberListSettings { HasStaticMembers = expectedState });
        }

        MemberListSettings ConvertOption(string name)
        {
            return WpfSettingsConverter.ConvertMemberList(Read($$"""{ "{{name}}": {{state}} }"""));
        }
    }

    [Test]
    [Arguments("{}")]
    [Arguments("""{ "IncludeFields": "yes", "IncludeStatic": null }""")]
    [Arguments("""{ "IncludeEvents": true, "IncludeExtensions": true, "ShowTimeColumn": true, "ShowMemoryColumn": true }""")]
    [Arguments("""{ "IncludeEvents": false, "IncludeExtensions": false, "ShowTimeColumn": false, "ShowMemoryColumn": false }""")]
    public async Task ConvertMemberList_NoEquivalentOption_ReturnsDefaults(string text)
    {
        // Act
        var settings = WpfSettingsConverter.ConvertMemberList(Read(text));

        // Assert
        await Assert.That(settings).IsEqualTo(new MemberListSettings());
    }

    [Test]
    [Arguments(812, 456, 812, 560)]
    [Arguments(1310.4, 742.4, 1310.4, 742.4)]
    [Arguments(640, 480, 800, 560)]
    public async Task ConvertPlacement_Size_ReturnsPermittedSizeWithoutPlace(double width, double height, double expectedWidth, double expectedHeight)
    {
        // Act
        var placement = WpfSettingsConverter.ConvertPlacement(Read(FormattableString.Invariant($$"""{ "WindowWidth": {{width}}, "WindowHeight": {{height}} }""")));

        // Assert
        await Assert.That(placement).IsEqualTo(new WindowPlacement { Width = expectedWidth, Height = expectedHeight });
    }

    [Test]
    [Arguments("""{ "WindowWidth": 0, "WindowHeight": 0 }""")]
    [Arguments("""{ "WindowWidth": 1200 }""")]
    [Arguments("{}")]
    public async Task ConvertPlacement_NoSize_ReturnsNull(string text)
    {
        // Act
        var placement = WpfSettingsConverter.ConvertPlacement(Read(text));

        // Assert
        await Assert.That(placement).IsNull();
    }

    [Test]
    [Arguments("BoundingBoxSettings", "Transparency", 60, ShapeKind.BoundingBox, 60)]
    [Arguments("BoundingBoxSettings", "Transparency", 30, ShapeKind.BoundingBox, 30)]
    [Arguments("FaceSettings", "Transparency", 100, ShapeKind.Face, 100)]
    [Arguments("FaceSettings", "Extrusion", 0.006280599354, ShapeKind.Face, 0)]
    [Arguments("FaceSettings", "Extrusion", 2.006280599354, ShapeKind.Face, 50)]
    [Arguments("FaceSettings", "Extrusion", 24, ShapeKind.Face, 600)]
    [Arguments("MeshSettings", "Transparency", 0, ShapeKind.Mesh, 0)]
    [Arguments("MeshSettings", "Extrusion", 12.006280599354, ShapeKind.Mesh, 300)]
    [Arguments("PolylineSettings", "Transparency", 20, ShapeKind.Curve, 20)]
    [Arguments("PolylineSettings", "Diameter", 0.1, ShapeKind.Curve, 5)]
    [Arguments("PolylineSettings", "Diameter", 2, ShapeKind.Curve, 50)]
    [Arguments("PolylineSettings", "Diameter", 6, ShapeKind.Curve, 150)]
    [Arguments("CurveLoopSettings", "Transparency", 90, ShapeKind.CurveLoop, 90)]
    [Arguments("CurveLoopSettings", "Diameter", 4.1, ShapeKind.CurveLoop, 105)]
    [Arguments("SolidSettings", "Transparency", 10, ShapeKind.Solid, 10)]
    [Arguments("SolidSettings", "Scale", 100, ShapeKind.Solid, 100)]
    [Arguments("SolidSettings", "Scale", 175, ShapeKind.Solid, 175)]
    [Arguments("SolidSettings", "Scale", 400, ShapeKind.Solid, 400)]
    [Arguments("XyzSettings", "Transparency", 0, ShapeKind.Point, 0)]
    [Arguments("XyzSettings", "Transparency", 40, ShapeKind.Point, 40)]
    [Arguments("XyzSettings", "AxisLength", 0.1, ShapeKind.Point, 50)]
    [Arguments("XyzSettings", "AxisLength", 6, ShapeKind.Point, 150)]
    [Arguments("XyzSettings", "AxisLength", 24, ShapeKind.Point, 600)]
    public async Task ConvertGeometry_Size_ReturnsNearestValueOfSlider(string section, string name, double value, ShapeKind kind, double expectedValue)
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeometry(Read(FormattableString.Invariant($$"""{ "{{section}}": { "{{name}}": {{value}} } }""")));

        // Assert
        await AssertSizeAsync(settings, kind, name, expectedValue);
    }

    [Test]
    [Arguments("FaceSettings", "Transparency", "-20", ShapeKind.Face, 0)]
    [Arguments("FaceSettings", "Transparency", "44", ShapeKind.Face, 40)]
    [Arguments("FaceSettings", "Transparency", "45", ShapeKind.Face, 50)]
    [Arguments("FaceSettings", "Transparency", "1e300", ShapeKind.Face, 100)]
    [Arguments("FaceSettings", "Extrusion", "-1", ShapeKind.Face, 0)]
    [Arguments("FaceSettings", "Extrusion", "25", ShapeKind.Face, 600)]
    [Arguments("PolylineSettings", "Diameter", "0", ShapeKind.Curve, 5)]
    [Arguments("PolylineSettings", "Diameter", "7", ShapeKind.Curve, 150)]
    [Arguments("SolidSettings", "Scale", "1", ShapeKind.Solid, 100)]
    [Arguments("SolidSettings", "Scale", "1000", ShapeKind.Solid, 400)]
    [Arguments("XyzSettings", "AxisLength", "0", ShapeKind.Point, 50)]
    [Arguments("XyzSettings", "AxisLength", "100", ShapeKind.Point, 600)]
    public async Task ConvertGeometry_SizeOutsideRange_ReturnsNearestPermittedValue(string section, string name, string value, ShapeKind kind, double expectedValue)
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeometry(Read($$"""{ "{{section}}": { "{{name}}": {{value}} } }"""));

        // Assert
        await AssertSizeAsync(settings, kind, name, expectedValue);
    }

    [Test]
    [Arguments("BoundingBoxSettings", "ShowSurface", "SurfaceColor", ShapeKind.BoundingBox, ShapePart.Surface)]
    [Arguments("BoundingBoxSettings", "ShowEdge", "EdgeColor", ShapeKind.BoundingBox, ShapePart.Edges)]
    [Arguments("BoundingBoxSettings", "ShowAxis", "AxisColor", ShapeKind.BoundingBox, ShapePart.Axes)]
    [Arguments("FaceSettings", "ShowSurface", "SurfaceColor", ShapeKind.Face, ShapePart.Surface)]
    [Arguments("FaceSettings", "ShowMeshGrid", "MeshColor", ShapeKind.Face, ShapePart.Mesh)]
    [Arguments("FaceSettings", "ShowNormalVector", "NormalVectorColor", ShapeKind.Face, ShapePart.Normals)]
    [Arguments("MeshSettings", "ShowSurface", "SurfaceColor", ShapeKind.Mesh, ShapePart.Surface)]
    [Arguments("MeshSettings", "ShowMeshGrid", "MeshColor", ShapeKind.Mesh, ShapePart.Mesh)]
    [Arguments("MeshSettings", "ShowNormalVector", "NormalVectorColor", ShapeKind.Mesh, ShapePart.Normals)]
    [Arguments("PolylineSettings", "ShowSurface", "SurfaceColor", ShapeKind.Curve, ShapePart.Surface)]
    [Arguments("PolylineSettings", "ShowCurve", "CurveColor", ShapeKind.Curve, ShapePart.Curve)]
    [Arguments("PolylineSettings", "ShowDirection", "DirectionColor", ShapeKind.Curve, ShapePart.Direction)]
    [Arguments("CurveLoopSettings", "ShowSurface", "SurfaceColor", ShapeKind.CurveLoop, ShapePart.Surface)]
    [Arguments("CurveLoopSettings", "ShowCurve", "CurveColor", ShapeKind.CurveLoop, ShapePart.Curve)]
    [Arguments("CurveLoopSettings", "ShowDirection", "DirectionColor", ShapeKind.CurveLoop, ShapePart.Direction)]
    [Arguments("SolidSettings", "ShowFace", "FaceColor", ShapeKind.Solid, ShapePart.Surface)]
    [Arguments("SolidSettings", "ShowEdge", "EdgeColor", ShapeKind.Solid, ShapePart.Edges)]
    [Arguments("XyzSettings", "ShowPlane", null, ShapeKind.Point, ShapePart.Planes)]
    [Arguments("XyzSettings", "ShowXAxis", "XColor", ShapeKind.Point, ShapePart.XAxis)]
    [Arguments("XyzSettings", "ShowYAxis", "YColor", ShapeKind.Point, ShapePart.YAxis)]
    [Arguments("XyzSettings", "ShowZAxis", "ZColor", ShapeKind.Point, ShapePart.ZAxis)]
    public async Task ConvertGeometry_Part_ReturnsVisibilityAndColor(string section, string switchName, string? colorName, ShapeKind kind, ShapePart part)
    {
        // Act
        var hidden = WpfSettingsConverter.ConvertGeometry(Read($$"""{ "{{section}}": { "{{switchName}}": false } }"""));
        var colored = WpfSettingsConverter.ConvertGeometry(Read($$"""{ "{{section}}": { "{{colorName}}": { "A": 100, "R": 1, "G": 171, "B": 255, "ScA": 0.392156869 } } }"""));

        // Assert
        await Assert.That(hidden).IsEqualTo(CreateSettings(kind, new PartSettings { Part = part, IsVisible = false }));
        await Assert.That(colored).IsEqualTo(colorName is null ? new GeometrySettings() : CreateSettings(kind, new PartSettings { Part = part, LightColor = "#01ABFF", DarkColor = "#01ABFF" }));
    }

    [Test]
    [Arguments("BoundingBoxSettings", "SurfaceColor", "#1E90FF")]
    [Arguments("BoundingBoxSettings", "EdgeColor", "#1E51FF")]
    [Arguments("BoundingBoxSettings", "AxisColor", "#FF591E")]
    [Arguments("FaceSettings", "SurfaceColor", "#1E90FF")]
    [Arguments("FaceSettings", "MeshColor", "#1E51FF")]
    [Arguments("FaceSettings", "NormalVectorColor", "#FF591E")]
    [Arguments("MeshSettings", "SurfaceColor", "#1E90FF")]
    [Arguments("MeshSettings", "MeshColor", "#1E51FF")]
    [Arguments("MeshSettings", "NormalVectorColor", "#FF591E")]
    [Arguments("PolylineSettings", "SurfaceColor", "#1E90FF")]
    [Arguments("PolylineSettings", "CurveColor", "#1E51FF")]
    [Arguments("PolylineSettings", "DirectionColor", "#FF591E")]
    [Arguments("CurveLoopSettings", "SurfaceColor", "#1E90FF")]
    [Arguments("CurveLoopSettings", "CurveColor", "#1E51FF")]
    [Arguments("CurveLoopSettings", "DirectionColor", "#FF591E")]
    [Arguments("SolidSettings", "FaceColor", "#1E90FF")]
    [Arguments("SolidSettings", "EdgeColor", "#1E51FF")]
    [Arguments("XyzSettings", "XColor", "#1EE3FF")]
    [Arguments("XyzSettings", "YColor", "#1E90FF")]
    [Arguments("XyzSettings", "ZColor", "#1E51FF")]
    public async Task ConvertGeometry_DefaultColor_ReturnsNewDefault(string section, string name, string defaultColor)
    {
        // Arrange
        var color = Color.Parse(defaultColor);

        // Act
        var settings = WpfSettingsConverter.ConvertGeometry(Read($$"""{ "{{section}}": { "{{name}}": { "R": {{color.R}}, "G": {{color.G}}, "B": {{color.B}} } } }"""));

        // Assert
        await Assert.That(settings).IsEqualTo(new GeometrySettings());
    }

    [Test]
    public async Task ConvertGeometry_DefaultColorOfAnotherPart_ReturnsChangedColor()
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeometry(Read("""{ "FaceSettings": { "SurfaceColor": { "R": 30, "G": 81, "B": 255 } } }"""));

        // Assert
        await Assert.That(settings).IsEqualTo(CreateSettings(ShapeKind.Face, new PartSettings { Part = ShapePart.Surface, LightColor = "#1E51FF", DarkColor = "#1E51FF" }));
    }

    [Test]
    [Arguments("""{ "R": 1, "G": 2 }""", null)]
    [Arguments("""{ "R": 1, "G": "green", "B": 3 }""", null)]
    [Arguments(""" "#010203" """, null)]
    [Arguments("""{ "R": -1, "G": 300, "B": 3 }""", "#00FF03")]
    public async Task ConvertGeometry_DamagedColor_ReturnsDefaultOrNearestColor(string color, string? expectedColor)
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeometry(Read($$"""{ "FaceSettings": { "SurfaceColor": {{color}} } }"""));

        // Assert
        await Assert.That(settings.Face.GetPart(ShapePart.Surface)).Member(static part => part.LightColor, color => color.IsEqualTo(expectedColor)).And.Member(static part => part.DarkColor, color => color.IsEqualTo(expectedColor));
    }

    [Test]
    public async Task ConvertGeometry_AxisSwitchedOff_HidesEdgesAsAfterRestart()
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeometry(Read("""{ "BoundingBoxSettings": { "ShowSurface": true, "ShowEdge": false, "ShowAxis": true } }"""));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(settings.BoundingBox.GetPart(ShapePart.Edges).IsVisible).IsFalse();
            await Assert.That(settings.BoundingBox.GetPart(ShapePart.Axes).IsVisible).IsTrue();
        }
    }

    [Test]
    public async Task Convert_DefaultFilesOfRevit2027_ReturnsDefaults()
    {
        // Act
        var general = WpfSettingsConverter.ConvertGeneral(ReadSample(2027, "Application.json"));
        var geometry = WpfSettingsConverter.ConvertGeometry(ReadSample(2027, "Visualization.json"));

        // Assert
        await Assert.That(general).IsEqualTo(new GeneralSettings());
        await Assert.That(geometry).IsEqualTo(new GeometrySettings());
    }

    [Test]
    public async Task Convert_ChangedFilesOfRevit2026_ReturnsEachChange()
    {
        // Act
        var general = WpfSettingsConverter.ConvertGeneral(ReadSample(2026, "Application.json"));
        var placement = WpfSettingsConverter.ConvertPlacement(ReadSample(2026, "Application.json"));
        var geometry = WpfSettingsConverter.ConvertGeometry(ReadSample(2026, "Visualization.json"));

        // Assert
        await Assert.That(general).IsEqualTo(new GeneralSettings { Theme = WindowTheme.Dark, Background = WindowBackground.Blur, IsWindowSizeRemembered = true, HasModifyTabButton = true });
        await Assert.That(placement).IsEqualTo(new WindowPlacement { Width = 1310.4, Height = 742.4 });
        await Assert.That(geometry).IsEqualTo(new GeometrySettings
        {
            BoundingBox = new ShapeSettings
            {
                TransparencyPercent = 30,
                Parts =
                [
                    new PartSettings { Part = ShapePart.Surface, LightColor = "#FF8000", DarkColor = "#FF8000" },
                    new PartSettings { Part = ShapePart.Edges, LightColor = "#008000", DarkColor = "#008000", IsVisible = false },
                    new PartSettings { Part = ShapePart.Axes, LightColor = "#800080", DarkColor = "#800080" }
                ]
            },
            Face = new ShapeSettings
            {
                TransparencyPercent = 50,
                ExtrusionMillimeters = 100,
                Parts =
                [
                    new PartSettings { Part = ShapePart.Surface, LightColor = "#0A141E", DarkColor = "#0A141E" },
                    new PartSettings { Part = ShapePart.Mesh, LightColor = "#28323C", DarkColor = "#28323C", IsVisible = false },
                    new PartSettings { Part = ShapePart.Normals, LightColor = "#46505A", DarkColor = "#46505A" }
                ]
            },
            Mesh = new ShapeSettings
            {
                TransparencyPercent = 100,
                ExtrusionMillimeters = 300,
                Parts =
                [
                    new PartSettings { Part = ShapePart.Surface, LightColor = "#0B151F", DarkColor = "#0B151F", IsVisible = false },
                    new PartSettings { Part = ShapePart.Mesh, LightColor = "#29333D", DarkColor = "#29333D" },
                    new PartSettings { Part = ShapePart.Normals, LightColor = "#47515B", DarkColor = "#47515B", IsVisible = false }
                ]
            },
            Curve = new ShapeSettings
            {
                TransparencyPercent = 0,
                DiameterMillimeters = 30,
                Parts =
                [
                    new PartSettings { Part = ShapePart.Surface, LightColor = "#0C1620", DarkColor = "#0C1620" },
                    new PartSettings { Part = ShapePart.Curve, LightColor = "#2A343E", DarkColor = "#2A343E" },
                    new PartSettings { Part = ShapePart.Direction, LightColor = "#48525C", DarkColor = "#48525C", IsVisible = false }
                ]
            },
            CurveLoop = new ShapeSettings
            {
                TransparencyPercent = 70,
                DiameterMillimeters = 105,
                Parts =
                [
                    new PartSettings { Part = ShapePart.Surface, LightColor = "#0D1721", DarkColor = "#0D1721" },
                    new PartSettings { Part = ShapePart.Curve, LightColor = "#2B353F", DarkColor = "#2B353F", IsVisible = false },
                    new PartSettings { Part = ShapePart.Direction, LightColor = "#49535D", DarkColor = "#49535D" }
                ]
            },
            Solid = new ShapeSettings
            {
                TransparencyPercent = 10,
                ScalePercent = 175,
                Parts =
                [
                    new PartSettings { Part = ShapePart.Surface, LightColor = "#0E1822", DarkColor = "#0E1822", IsVisible = false },
                    new PartSettings { Part = ShapePart.Edges, LightColor = "#2C3640", DarkColor = "#2C3640" }
                ]
            },
            Point = new ShapeSettings
            {
                TransparencyPercent = 40,
                AxisLengthMillimeters = 300,
                Parts =
                [
                    new PartSettings { Part = ShapePart.Planes, IsVisible = false },
                    new PartSettings { Part = ShapePart.XAxis, LightColor = "#0F1923", DarkColor = "#0F1923" },
                    new PartSettings { Part = ShapePart.YAxis, LightColor = "#2D3741", DarkColor = "#2D3741", IsVisible = false },
                    new PartSettings { Part = ShapePart.ZAxis, LightColor = "#4B555F", DarkColor = "#4B555F" }
                ]
            }
        });
    }

    [Test]
    public async Task Convert_FilesOfNetFrameworkInRevit2023_ReturnsEachChange()
    {
        // Act
        var general = WpfSettingsConverter.ConvertGeneral(ReadSample(2023, "Application.json"));
        var geometry = WpfSettingsConverter.ConvertGeometry(ReadSample(2023, "Visualization.json"));

        // Assert
        await Assert.That(general).IsEqualTo(new GeneralSettings { Theme = WindowTheme.Light, Background = WindowBackground.Acrylic });
        await Assert.That(geometry).IsEqualTo(new GeometrySettings
        {
            Face = new ShapeSettings { ExtrusionMillimeters = 600 },
            Curve = new ShapeSettings { DiameterMillimeters = 5 },
            CurveLoop = new ShapeSettings { DiameterMillimeters = 150, Parts = [new PartSettings { Part = ShapePart.Curve, LightColor = "#C86432", DarkColor = "#C86432" }] },
            Solid = new ShapeSettings { ScalePercent = 400 },
            Point = new ShapeSettings { AxisLengthMillimeters = 50 }
        });
    }

    private WpfSettingsFile Read(string text)
    {
        return WpfSettingsFile.Read(_folder.Write(2027, "Test.json", text), NullLogger.Instance);
    }

    private WpfSettingsFile ReadSample(int revitVersion, string fileName)
    {
        return Read(WpfFolder.ReadSample(revitVersion, fileName));
    }

    private static GeometrySettings CreateSettings(ShapeKind kind, PartSettings part)
    {
        return ShapeDefinition.All.Single(definition => definition.Kind == kind).Write(new GeometrySettings(), new ShapeSettings { Parts = [part] });
    }

    private static async Task AssertSizeAsync(GeometrySettings settings, ShapeKind kind, string name, double expectedValue)
    {
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == kind);
        var size = definition.Sizes.Single(size => size.Name.Replace(" ", "").Equals(name, StringComparison.OrdinalIgnoreCase));
        var expectedShape = expectedValue.Equals(size.DefaultValue) ? new ShapeSettings() : size.Write(new ShapeSettings(), expectedValue);

        await Assert.That(size.GetValue(definition.Read(settings))).IsEqualTo(expectedValue);
        await Assert.That(settings).IsEqualTo(definition.Write(new GeometrySettings(), expectedShape));
    }
}
