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

using System.Collections.ObjectModel;
using Autodesk.Windows;
using Bogus;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Creates the ribbon of the emulated Revit.
/// </summary>
internal static class SampleRibbon
{
    private const int LargeButtonCount = 3;

    private static readonly TabContent[] Content =
    [
        new("Architecture", [new("Build", ["Wall", "Door", "Window", "Component", "Column", "Roof", "Ceiling", "Floor", "Curtain System", "Curtain Grid", "Mullion"]), new("Circulation", ["Railing", "Ramp", "Stair"]), new("Model", ["Model Text", "Model Line", "Model Group"]), new("Room & Area", ["Room", "Room Separator", "Tag Room", "Area", "Area Boundary", "Tag Area"]), new("Opening", ["By Face", "Shaft", "Wall", "Vertical", "Dormer"]), new("Datum", ["Level", "Grid"]), new("Work Plane", ["Set", "Show", "Ref Plane", "Viewer"])]),
        new("Structure", [new("Structure", ["Beam", "Wall", "Column", "Floor", "Truss", "Brace", "Beam System"]), new("Foundation", ["Isolated", "Wall", "Slab"]), new("Reinforcement", ["Rebar", "Area", "Path", "Fabric Area", "Cover"])]),
        new("Steel", [new("Connection", ["Connection", "Connection Settings"]), new("Fabrication Elements", ["Plate", "Bolts", "Welds"])]),
        new("Systems", [new("HVAC", ["Duct", "Duct Placeholder", "Duct Fitting", "Duct Accessory", "Flex Duct", "Air Terminal"]), new("Plumbing & Piping", ["Pipe", "Pipe Fitting", "Flex Pipe", "Plumbing Fixture", "Sprinkler"]), new("Electrical", ["Wire", "Cable Tray", "Conduit", "Device", "Lighting Fixture"])]),
        new("Insert", [new("Link", ["Link Revit", "Link IFC", "Link CAD", "Point Cloud", "Manage Links"]), new("Import", ["Import CAD", "Import gbXML", "Image"]), new("Load from Library", ["Load Family", "Load Autodesk Family"])]),
        new("Annotate", [new("Dimension", ["Aligned", "Linear", "Angular", "Radial", "Spot Elevation"]), new("Detail", ["Detail Line", "Region", "Component", "Revision Cloud"]), new("Text", ["Text", "Check Spelling", "Find/Replace"]), new("Tag", ["Tag by Category", "Tag All", "Multi-Category", "Keynote"])]),
        new("View", [new("Graphics", ["View Templates", "Visibility/Graphics", "Filters", "Thin Lines"]), new("Create", ["3D View", "Section", "Callout", "Plan Views", "Elevation", "Schedules", "Duplicate View"]), new("Windows", ["Switch Windows", "Close Inactive", "Tile Views", "User Interface"])]),
        new("Manage", [new("Settings", ["Materials", "Object Styles", "Snaps", "Project Information", "Project Parameters", "Shared Parameters", "Global Parameters", "Project Units"]), new("Inquiry", ["IDs of Selection", "Select by ID", "Warnings"]), new("Macros", ["Macro Manager", "Macro Security"])]),
        new("Add-Ins", [new("Revit Lookup", ["RevitLookup"])]),
        new("Modify", [new("Clipboard", ["Paste", "Copy to Clipboard", "Match Type"]), new("Geometry", ["Cope", "Cut", "Join", "Split Face", "Paint", "Demolish"]), new("Modify", ["Align", "Offset", "Mirror", "Move", "Copy", "Rotate", "Trim", "Split", "Array", "Scale", "Pin", "Delete"])])
    ];

    /// <summary>
    ///     Creates the tabs with their panels and buttons.
    /// </summary>
    /// <returns>The tabs.</returns>
    public static ReadOnlyCollection<RibbonTab> CreateTabs()
    {
        return [.. Content.Select(static tab => new RibbonTab(tab.Title, [.. tab.Panels.Select(static panel => new RibbonPanel(new RibbonPanelSource(panel.Title, CreateItems(panel.Buttons))))]))];
    }

    /// <summary>
    ///     Creates the identifier of a component.
    /// </summary>
    /// <param name="title">The title of the component.</param>
    /// <returns>The identifier.</returns>
    public static string CreateIdentifier(string title)
    {
        return $"ID_{title.ToUpperInvariant().Replace(' ', '_')}";
    }

    /// <summary>
    ///     Creates the letters that select a component after the key Alt.
    /// </summary>
    /// <param name="title">The title of the component.</param>
    /// <returns>The letters.</returns>
    public static string CreateKeyTip(string title)
    {
        return string.Concat(title.Where(char.IsAsciiLetter).Take(2)).ToUpperInvariant();
    }

    /// <summary>
    ///     Finds the keys of a button.
    /// </summary>
    /// <param name="title">The title of the button.</param>
    /// <returns>The keys, or <see langword="null" /> if the button has none.</returns>
    public static string? FindShortcut(string title)
    {
        var random = SampleRandom.Create($"Ribbon/{title}/Shortcut");

        return CreateKeyTip(title).OrNull(random.Faker, 0.6f);
    }

    /// <summary>
    ///     Selects the parts of a panel that ignore the width of the window.
    /// </summary>
    /// <param name="title">The title of the panel.</param>
    /// <returns>The parts. Most of the panels have none.</returns>
    public static RibbonResizeStyles GetResizeStyle(string title)
    {
        var random = SampleRandom.Create($"Ribbon/{title}/ResizeStyle");

        return random.Enum<RibbonResizeStyles>().OrDefault(random.Faker, 0.6f);
    }

    private static RibbonItem[] CreateItems(IReadOnlyList<string> buttons)
    {
        var largeButtons = buttons.Take(LargeButtonCount).Select(static title => new RibbonButton(title, isLarge: true));
        var smallButtons = buttons.Skip(LargeButtonCount).Select(static RibbonItem (title) => new RibbonButton(title, isLarge: false)).ToArray();

        return smallButtons.Length == 0 ? [.. largeButtons] : [.. largeButtons, new RibbonSeparator(), new RibbonRowPanel(smallButtons)];
    }

    private sealed record TabContent(string Title, IReadOnlyList<PanelContent> Panels);

    private sealed record PanelContent(string Title, IReadOnlyList<string> Buttons);
}
