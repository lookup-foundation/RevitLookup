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

using Autodesk.Windows;

namespace RevitLookup.Playground.Revit.Model.Registries;

/// <summary>
///     Creates the ribbon of the emulated Revit.
/// </summary>
internal static class SampleRibbon
{
    private static readonly TabContent[] Content =
    [
        new("Architecture", [new PanelContent("Build", ["Wall", "Door", "Window", "Component", "Column", "Roof", "Ceiling", "Floor", "Curtain System", "Curtain Grid", "Mullion"]), new PanelContent("Circulation", ["Railing", "Ramp", "Stair"]), new PanelContent("Model", ["Model Text", "Model Line", "Model Group"]), new PanelContent("Room & Area", ["Room", "Room Separator", "Tag Room", "Area", "Area Boundary", "Tag Area"]), new PanelContent("Opening", ["By Face", "Shaft", "Wall", "Vertical", "Dormer"]), new PanelContent("Datum", ["Level", "Grid"]), new PanelContent("Work Plane", ["Set", "Show", "Ref Plane", "Viewer"])]),
        new("Structure", [new PanelContent("Structure", ["Beam", "Wall", "Column", "Floor", "Truss", "Brace", "Beam System"]), new PanelContent("Foundation", ["Isolated", "Wall", "Slab"]), new PanelContent("Reinforcement", ["Rebar", "Area", "Path", "Fabric Area", "Cover"])]),
        new("Steel", [new PanelContent("Connection", ["Connection", "Connection Settings"]), new PanelContent("Fabrication Elements", ["Plate", "Bolts", "Welds"])]),
        new("Systems", [new PanelContent("HVAC", ["Duct", "Duct Placeholder", "Duct Fitting", "Duct Accessory", "Flex Duct", "Air Terminal"]), new PanelContent("Plumbing & Piping", ["Pipe", "Pipe Fitting", "Flex Pipe", "Plumbing Fixture", "Sprinkler"]), new PanelContent("Electrical", ["Wire", "Cable Tray", "Conduit", "Device", "Lighting Fixture"])]),
        new("Insert", [new PanelContent("Link", ["Link Revit", "Link IFC", "Link CAD", "Point Cloud", "Manage Links"]), new PanelContent("Import", ["Import CAD", "Import gbXML", "Image"]), new PanelContent("Load from Library", ["Load Family", "Load Autodesk Family"])]),
        new("Annotate", [new PanelContent("Dimension", ["Aligned", "Linear", "Angular", "Radial", "Spot Elevation"]), new PanelContent("Detail", ["Detail Line", "Region", "Component", "Revision Cloud"]), new PanelContent("Text", ["Text", "Check Spelling", "Find/Replace"]), new PanelContent("Tag", ["Tag by Category", "Tag All", "Multi-Category", "Keynote"])]),
        new("View", [new PanelContent("Graphics", ["View Templates", "Visibility/Graphics", "Filters", "Thin Lines"]), new PanelContent("Create", ["3D View", "Section", "Callout", "Plan Views", "Elevation", "Schedules", "Duplicate View"]), new PanelContent("Windows", ["Switch Windows", "Close Inactive", "Tile Views", "User Interface"])]),
        new("Manage", [new PanelContent("Settings", ["Materials", "Object Styles", "Snaps", "Project Information", "Project Parameters", "Shared Parameters", "Global Parameters", "Project Units"]), new PanelContent("Inquiry", ["IDs of Selection", "Select by ID", "Warnings"]), new PanelContent("Macros", ["Macro Manager", "Macro Security"])]),
        new("Add-Ins", [new PanelContent("Revit Lookup", ["RevitLookup"])]),
        new("Modify", [new PanelContent("Clipboard", ["Paste", "Copy to Clipboard", "Match Type"]), new PanelContent("Geometry", ["Cope", "Cut", "Join", "Split Face", "Paint", "Demolish"]), new PanelContent("Modify", ["Align", "Offset", "Mirror", "Move", "Copy", "Rotate", "Trim", "Split", "Array", "Scale", "Pin", "Delete"])])
    ];

    /// <summary>
    ///     Creates the tabs with their panels and buttons.
    /// </summary>
    /// <returns>The tabs.</returns>
    public static IReadOnlyList<RibbonTab> CreateTabs()
    {
        return [.. Content.Select(static tab => new RibbonTab(tab.Title, [.. tab.Panels.Select(static panel => new RibbonPanel(new RibbonPanelSource(panel.Title, [.. panel.Buttons.Select(static title => new RibbonButton(title))])))]))];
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

    private sealed record TabContent(string Title, IReadOnlyList<PanelContent> Panels);

    private sealed record PanelContent(string Title, IReadOnlyList<string> Buttons);
}
