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
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows.Placement;

namespace RevitLookup.Desktop.Settings.Transfer;

/// <summary>
///     Converts the settings of RevitLookup with WPF windows.
/// </summary>
/// <remarks>A missing or unreadable value becomes the default. A number becomes the nearest value that a person can select.</remarks>
internal static class WpfSettingsConverter
{
    private const double MillimetersInInch = 25.4;

    private static readonly Color Cyan = Color.FromRgb(0x1E, 0xE3, 0xFF);
    private static readonly Color LightBlue = Color.FromRgb(0x1E, 0x90, 0xFF);
    private static readonly Color DarkBlue = Color.FromRgb(0x1E, 0x51, 0xFF);
    private static readonly Color Orange = Color.FromRgb(0xFF, 0x59, 0x1E);

    private static readonly Dictionary<string, WindowTheme> Themes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Unknown"] = WindowTheme.System,
        ["Auto"] = WindowTheme.System,
        ["HighContrast"] = WindowTheme.System,
        ["Light"] = WindowTheme.Light,
        ["Dark"] = WindowTheme.Dark
    };

    // The list of the effects shows Tabbed with the name Blur
    private static readonly Dictionary<string, WindowBackground> Backgrounds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["None"] = WindowBackground.Solid,
        ["Auto"] = WindowBackground.Solid,
        ["Tabbed"] = WindowBackground.Blur,
        ["Acrylic"] = WindowBackground.Acrylic,
        ["Mica"] = WindowBackground.Mica
    };

    private static readonly Dictionary<string, SizeSource> SizeSources = new()
    {
        [SizeDefinition.Transparency.Name] = new SizeSource("Transparency", Factor: 1),
        [SizeDefinition.Extrusion.Name] = new SizeSource("Extrusion", MillimetersInInch),
        [SizeDefinition.Diameter.Name] = new SizeSource("Diameter", MillimetersInInch),
        [SizeDefinition.AxisLength.Name] = new SizeSource("AxisLength", MillimetersInInch),
        [SizeDefinition.Scale.Name] = new SizeSource("Scale", Factor: 1)
    };

    private static readonly Dictionary<ShapeKind, ShapeSource> ShapeSources = new()
    {
        [ShapeKind.BoundingBox] = new ShapeSource("BoundingBoxSettings", new Dictionary<ShapePart, PartSource>
        {
            [ShapePart.Surface] = new("ShowSurface", "SurfaceColor", LightBlue),
            [ShapePart.Edges] = new("ShowEdge", "EdgeColor", DarkBlue),
            [ShapePart.Axes] = new("ShowAxis", "AxisColor", Orange)
        }),
        [ShapeKind.Face] = new ShapeSource("FaceSettings", new Dictionary<ShapePart, PartSource>
        {
            [ShapePart.Surface] = new("ShowSurface", "SurfaceColor", LightBlue),
            [ShapePart.Mesh] = new("ShowMeshGrid", "MeshColor", DarkBlue),
            [ShapePart.Normals] = new("ShowNormalVector", "NormalVectorColor", Orange)
        }),
        [ShapeKind.Mesh] = new ShapeSource("MeshSettings", new Dictionary<ShapePart, PartSource>
        {
            [ShapePart.Surface] = new("ShowSurface", "SurfaceColor", LightBlue),
            [ShapePart.Mesh] = new("ShowMeshGrid", "MeshColor", DarkBlue),
            [ShapePart.Normals] = new("ShowNormalVector", "NormalVectorColor", Orange)
        }),
        [ShapeKind.Solid] = new ShapeSource("SolidSettings", new Dictionary<ShapePart, PartSource>
        {
            [ShapePart.Surface] = new("ShowFace", "FaceColor", LightBlue),
            [ShapePart.Edges] = new("ShowEdge", "EdgeColor", DarkBlue)
        }),
        [ShapeKind.Curve] = new ShapeSource("PolylineSettings", new Dictionary<ShapePart, PartSource>
        {
            [ShapePart.Surface] = new("ShowSurface", "SurfaceColor", LightBlue),
            [ShapePart.Curve] = new("ShowCurve", "CurveColor", DarkBlue),
            [ShapePart.Direction] = new("ShowDirection", "DirectionColor", Orange)
        }),
        [ShapeKind.CurveLoop] = new ShapeSource("CurveLoopSettings", new Dictionary<ShapePart, PartSource>
        {
            [ShapePart.Surface] = new("ShowSurface", "SurfaceColor", LightBlue),
            [ShapePart.Curve] = new("ShowCurve", "CurveColor", DarkBlue),
            [ShapePart.Direction] = new("ShowDirection", "DirectionColor", Orange)
        }),
        [ShapeKind.Point] = new ShapeSource("XyzSettings", new Dictionary<ShapePart, PartSource>
        {
            [ShapePart.Planes] = new("ShowPlane", Color: null, DefaultColor: null),
            [ShapePart.XAxis] = new("ShowXAxis", "XColor", Cyan),
            [ShapePart.YAxis] = new("ShowYAxis", "YColor", LightBlue),
            [ShapePart.ZAxis] = new("ShowZAxis", "ZColor", DarkBlue)
        })
    };

    /// <summary>
    ///     Converts the theme, the background, and the switches.
    /// </summary>
    /// <param name="application">The file <c>Application.json</c>.</param>
    /// <returns>The settings of the page General.</returns>
    public static GeneralSettings ConvertGeneral(WpfSettingsFile application)
    {
        var defaults = new GeneralSettings();

        return defaults with
        {
            Theme = application.FindMember("Theme", Themes) ?? defaults.Theme,
            Background = application.FindMember("Background", Backgrounds) ?? defaults.Background,
            IsWindowSizeRemembered = application.FindSwitch("UseSizeRestoring") ?? defaults.IsWindowSizeRemembered,
            HasModifyTabButton = application.FindSwitch("UseModifyTab") ?? defaults.HasModifyTabButton
        };
    }

    /// <summary>
    ///     Converts the size of the window.
    /// </summary>
    /// <param name="application">The file <c>Application.json</c> with the switch <c>UseSizeRestoring</c> on.</param>
    /// <returns>The size in the center of a display, or <see langword="null" /> if the file has no size.</returns>
    /// <remarks>RevitLookup with WPF windows updates the size only while the switch is on. The size is 0 before the first update.</remarks>
    public static WindowPlacement? ConvertPlacement(WpfSettingsFile application)
    {
        if (application.FindNumber("WindowWidth") is { } width and > 0 && application.FindNumber("WindowHeight") is { } height and > 0)
        {
            return new WindowPlacement
            {
                Width = Math.Max(width, WindowPlacement.MinimumWidth),
                Height = Math.Max(height, WindowPlacement.MinimumHeight)
            };
        }

        return null;
    }

    /// <summary>
    ///     Converts the filter of the members.
    /// </summary>
    /// <param name="engine">The file <c>LookupEngine.json</c>.</param>
    /// <returns>The filter with the default order.</returns>
    /// <remarks>An unsupported member of RevitLookup with WPF windows is a method with parameters, a property with an index, or a property without a getter.</remarks>
    public static MemberListSettings ConvertMemberList(WpfSettingsFile engine)
    {
        var defaults = new MemberListSettings();

        return defaults with
        {
            HasFields = engine.FindSwitch("IncludeFields") ?? defaults.HasFields,
            HasRootMembers = engine.FindSwitch("IncludeRoot") ?? defaults.HasRootMembers,
            HasMethodsWithParameters = engine.FindSwitch("IncludeUnsupported") ?? defaults.HasMethodsWithParameters,
            HasPrivateMembers = engine.FindSwitch("IncludePrivate") ?? defaults.HasPrivateMembers,
            HasStaticMembers = engine.FindSwitch("IncludeStatic") ?? defaults.HasStaticMembers
        };
    }

    /// <summary>
    ///     Converts the looks of the shapes.
    /// </summary>
    /// <param name="visualization">The file <c>Visualization.json</c>.</param>
    /// <returns>The looks, which contain only the values that differ from the defaults.</returns>
    /// <remarks>
    ///     The file stores the lengths in inches and contains each default. A default color of RevitLookup with WPF windows becomes the default color of each set. A changed color applies to both sets.
    ///     The switch Axis of a bounding box in RevitLookup with WPF windows changes <c>ShowEdge</c>. The converted box has the parts that RevitLookup with WPF windows draws after a restart.
    /// </remarks>
    public static GeometrySettings ConvertGeometry(WpfSettingsFile visualization)
    {
        return ShapeDefinition.All.Aggregate(new GeometrySettings(), (settings, definition) => definition.Write(settings, ConvertShape(visualization, definition)));
    }

    private static ShapeSettings ConvertShape(WpfSettingsFile visualization, ShapeDefinition definition)
    {
        var source = ShapeSources[definition.Kind];
        var shape = new ShapeSettings();

        foreach (var size in definition.Sizes)
        {
            var sizeSource = SizeSources[size.Name];
            if (visualization.FindNumber($"{source.Name}.{sizeSource.Name}") is { } number && size.GetNearestValue(number * sizeSource.Factor) is var value && !value.Equals(size.DefaultValue))
            {
                shape = size.Write(shape, value);
            }
        }

        foreach (var part in definition.Parts)
        {
            var partSource = source.Parts[part.Part];
            var color = partSource.Color is null ? null : visualization.FindColor($"{source.Name}.{partSource.Color}");
            var changedColor = color is { } value && value != partSource.DefaultColor ? PartDefinition.Format(value) : null;
            var settings = new PartSettings
            {
                Part = part.Part,
                LightColor = changedColor,
                DarkColor = changedColor,
                IsVisible = visualization.FindSwitch($"{source.Name}.{partSource.Switch}") ?? true
            };

            if (settings != new PartSettings { Part = part.Part })
            {
                shape = shape.WithPart(settings);
            }
        }

        return shape;
    }

    /// <summary>
    ///     Represents the names of a kind of geometry in the file.
    /// </summary>
    /// <param name="Name">The name of the kind.</param>
    /// <param name="Parts">The names of the parts.</param>
    private sealed record ShapeSource(string Name, IReadOnlyDictionary<ShapePart, PartSource> Parts);

    /// <summary>
    ///     Represents the names of a part of a shape in the file.
    /// </summary>
    /// <param name="Switch">The name of the visibility.</param>
    /// <param name="Color">The name of the color, or <see langword="null" /> if other parts determine the color.</param>
    /// <param name="DefaultColor">The default color in RevitLookup with WPF windows, or <see langword="null" /> if other parts determine the color.</param>
    private sealed record PartSource(string Switch, string? Color, Color? DefaultColor);

    /// <summary>
    ///     Represents the name and the unit of a size in the file.
    /// </summary>
    /// <param name="Name">The name of the size.</param>
    /// <param name="Factor">The number of the current units in one unit of the file.</param>
    private sealed record SizeSource(string Name, double Factor);
}
