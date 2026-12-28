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

using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Session;

/// <summary>
///     Creates the tabs, the panels, and the buttons of the ribbon in Revit.
/// </summary>
internal static class SampleRibbon
{
    private const int LargeButtonCount = 3;
    private const string ImageType = "System.Windows.Media.Imaging.BitmapImage";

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
    public static IReadOnlyList<SampleObject> Create()
    {
        return Content.Select(CreateTab).ToArray();
    }

    /// <summary>
    ///     Selects a component of the ribbon with its descendants.
    /// </summary>
    /// <param name="component">The tab, the panel, or the button.</param>
    /// <returns>The component and its descendants.</returns>
    public static IEnumerable<SampleObject> GetComponents(SampleObject component)
    {
        return GetChildren(component).SelectMany(GetComponents).Prepend(component);
    }

    /// <summary>
    ///     Selects the panels of a tab or the buttons of a panel.
    /// </summary>
    /// <param name="component">The tab, the panel, or the button.</param>
    /// <returns>The children, or an empty list for a button.</returns>
    public static IReadOnlyList<SampleObject> GetChildren(SampleObject component)
    {
        return component is RibbonContainer container ? container.Children : [];
    }

    private static RibbonContainer CreateTab(TabContent tab, int tabIndex)
    {
        var key = $"Ribbon[\"{tab.Title}\"]";
        var panels = tab.Panels.Select(panel => CreatePanel(panel, key)).ToArray();

        return new RibbonContainer("Autodesk.Windows.RibbonTab", tab.Title, panels)
        {
            Key = key,
            Values = memberName => memberName switch
            {
                "Title" or "Name" or "AutomationName" or "Id" => tab.Title,
                "IsActive" => tabIndex == 0,
                "IsVisible" or "IsEnabled" => true,
                "Panels" => Collection(panels),
                _ => null
            }
        };
    }

    private static RibbonContainer CreatePanel(PanelContent panel, string tabKey)
    {
        var key = $"{tabKey}[\"{panel.Title}\"]";
        var buttons = panel.Buttons.Select((title, index) => CreateButton(title, index, key)).ToArray();

        return new RibbonContainer("Autodesk.Windows.RibbonPanel", panel.Title, buttons)
        {
            Key = key,
            Values = memberName => memberName switch
            {
                "Source" => new SampleObject("Autodesk.Windows.RibbonPanelSource", panel.Title) { Values = GetSourceValue },
                "IsVisible" or "IsEnabled" => true,
                _ => null
            }
        };

        SampleValue? GetSourceValue(string memberName)
        {
            return memberName switch
            {
                "Title" or "Name" or "AutomationName" => panel.Title,
                "Items" => Collection(buttons),
                _ => null
            };
        }
    }

    private static SampleObject CreateButton(string title, int index, string panelKey)
    {
        var isLarge = index < LargeButtonCount;

        return new SampleObject("Autodesk.Windows.RibbonButton", title)
        {
            Key = $"{panelKey}[\"{title}\"]",
            Values = memberName => memberName switch
            {
                "Text" or "AutomationName" => title,
                "Id" => $"ID_{title.ToUpperInvariant().Replace(' ', '_')}",
                "Size" => Enumeration(isLarge ? "Large" : "Standard"),
                "Orientation" => Enumeration(isLarge ? "Vertical" : "Horizontal"),
                "Image" => Image(ImageType, 16, 16),
                "LargeImage" => Image(ImageType, 32, 32),
                "ShowText" => isLarge,
                "ShowImage" or "IsVisible" or "IsEnabled" or "IsToolTipEnabled" => true,
                "ToolTip" => new SampleObject("Autodesk.Windows.RibbonToolTip", title),
                _ => null
            }
        };
    }

    private sealed record TabContent(string Title, IReadOnlyList<PanelContent> Panels);

    private sealed record PanelContent(string Title, IReadOnlyList<string> Buttons);

    private sealed class RibbonContainer(string type, string name, IReadOnlyList<SampleObject> children) : SampleObject(type, name)
    {
        public IReadOnlyList<SampleObject> Children => children;
    }
}
