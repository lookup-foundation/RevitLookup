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

using Bogus;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Creates the tabs, the panels, and the buttons of the ribbon in Revit.
/// </summary>
internal static class SampleRibbon
{
    /// <summary>
    ///     The <see href="https://help.autodesk.com/cloudhelp/2024/ENU/Revit-API/files/Revit_API_Developers_Guide/Introduction/Add_In_Integration/Revit_API_Revit_API_Developers_Guide_Introduction_Add_In_Integration_Ribbon_Panels_and_Controls_html.html">sizes of the images</see> on the buttons in pixels.
    /// </summary>
    private const int LargeImageSize = 32;

    private const int ImageSize = 16;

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

    /// <summary>
    ///     Finds the value of a member of the control that contains the tabs.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? FindControlValue(string memberName)
    {
        return memberName switch
        {
            "IsMainRibbon" or "IsItemTextVisible" or "HasPanelsInActiveTab" or "IsTabSwitchingEnabled" or "ShowPanelTitleInHorizontalRibbon" => true,
            "IsEmpty" or "IsDragging" or "IsTruncated" or "IsPopupPanelBarActive" or "IsPanelUpdateSuspended" => false,
            "CurrentActiveTabIndex" => 0,
            "Dock" => Enumeration("Top"),
            "ApplicationMenuButtonText" => "File",
            _ => default(SampleValue?)
        };
    }

    private static RibbonContainer CreateTab(TabContent tab, int tabIndex)
    {
        var key = $"Ribbon[\"{tab.Title}\"]";
        RibbonContainer? container = null;
        var panels = tab.Panels.Select(panel => CreatePanel(panel, key, () => container!)).ToArray();

        return container = new RibbonContainer("Autodesk.Windows.RibbonTab", tab.Title, panels)
        {
            Key = key,
            Values = memberName => memberName switch
            {
                "Title" or "Name" or "AutomationName" or "Id" => tab.Title,
                "IsActive" => tabIndex == 0,
                "IsVisible" or "IsEnabled" or "IsPanelEnabled" => true,
                "Panels" or "DockedPanels" => Collection(panels),
                "KeyTip" => CreateKeyTip(tab.Title),
                "IsContextualTab" => tab.Title == "Modify",
                "Highlight" => Enumeration("None"),
                "IsInitialized" => true,
                "IsAnonymous" or "IsMergedContextualTab" or "IsHighlightedForDrop" or "IsVisited" => false,
                _ => null
            }
        };
    }

    private static RibbonContainer CreatePanel(PanelContent panel, string tabKey, Func<SampleObject> getTab)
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
                "AutomationName" => panel.Title,
                "Id" => key,
                "Tab" => getTab(),
                "AnimationMode" => Enumeration("None"),
                "IsAnonymous" or "IsCollapsed" or "IsContextualPanel" or "IsDropIndicator" or "IsFloating" or "IsMergedContextualPanel" or "IsPinned" => false,
                _ => null
            }
        };

        SampleValue? GetSourceValue(string memberName)
        {
            return memberName switch
            {
                "Title" or "Name" or "AutomationName" => panel.Title,
                "Items" or "AllItems" or "MainPanelItems" => Collection(buttons),
                "Id" => key,
                "KeyTip" => CreateKeyTip(panel.Title),
                "IsSlideOutPanelVisible" or "HasSlideOutPanelRows" or "HasHwndOrWinFormItem" => false,
                _ => null
            };
        }
    }

    private static SampleObject CreateButton(string title, int index, string panelKey)
    {
        var isLarge = index < LargeButtonCount;
        var identifier = $"ID_{title.ToUpperInvariant().Replace(' ', '_')}";

        return new SampleObject("Autodesk.Windows.RibbonButton", title)
        {
            Key = $"{panelKey}[\"{title}\"]",
            Values = memberName => memberName switch
            {
                "Text" or "AutomationName" or "Name" => title,
                "Id" => identifier,
                "KeyTip" => CreateKeyTip(title),
                "Size" => Enumeration(isLarge ? "Large" : "Standard"),
                "Orientation" => Enumeration(isLarge ? "Vertical" : "Horizontal"),
                "Image" => Image(ImageType, 16, 16),
                "LargeImage" => Image(ImageType, 32, 32),
                "ShowText" => isLarge,
                "ShowImage" or "IsVisible" or "IsEnabled" or "IsToolTipEnabled" or "IsInitialized" => true,
                "IsActive" or "IsCheckable" or "IsChecked" or "IsSelectedForEditing" => false,
                "GroupLocation" => Enumeration("Single"),
                "Highlight" => Enumeration("None"),
                "Width" or "Height" or "MinWidth" or "MinHeight" or "MaxHeight" => isLarge ? LargeImageSize : ImageSize,
                "IsSelected" or "IsUsingDefaultToolTip" => false,
                "ToolTip" => CreateToolTip(title, identifier),
                _ => null
            }
        };
    }

    private static SampleObject CreateToolTip(string title, string command)
    {
        return new SampleObject("Autodesk.Windows.RibbonToolTip", title)
        {
            Values = memberName => memberName switch
            {
                "Title" => title,
                "Content" or "ResolvedContent" => $"Starts the command {title}.",
                "Command" => command,
                "Shortcut" => CreateShortcut(title),
                "IsHelpEnabled" => true,
                "IsProgressive" => false,
                _ => default(SampleValue?)
            }
        };
    }

    /// <summary>
    ///     Creates the letters that select a component of the ribbon after the ALT key.
    /// </summary>
    private static string CreateKeyTip(string title)
    {
        return string.Concat(title.Where(char.IsAsciiLetter).Take(2)).ToUpperInvariant();
    }

    /// <summary>
    ///     Creates the keyboard shortcut of a command. Revit assigns none to most commands.
    /// </summary>
    private static SampleValue CreateShortcut(string title)
    {
        var random = SampleRandom.Create($"Ribbon/{title}/Shortcut");

        return Text(CreateKeyTip(title).OrNull(random.Faker, 0.6f));
    }

    private sealed record TabContent(string Title, IReadOnlyList<PanelContent> Panels);

    private sealed record PanelContent(string Title, IReadOnlyList<string> Buttons);

    private sealed class RibbonContainer(string type, string name, IReadOnlyList<SampleObject> children) : SampleObject(type, name)
    {
        public IReadOnlyList<SampleObject> Children => children;
    }
}
