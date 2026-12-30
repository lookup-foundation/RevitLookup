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

using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Menus;

namespace RevitLookup.Desktop.Settings.Shortcuts;

/// <summary>
///     Represents the page with the keys of the window.
/// </summary>
internal sealed class ShortcutsPageViewModel : SettingsPageViewModel
{
    /// <inheritdoc />
    public override string Name => "Shortcuts";

    /// <inheritdoc />
    public override Symbol Icon => Symbol.Keyboard;

    /// <inheritdoc />
    public override bool HasDefaults => false;

    /// <summary>
    ///     Gets the actions with their keys.
    /// </summary>
    /// <remarks>The add-in assigns the key of the group Revit. The window responds to all other keys.</remarks>
    public IReadOnlyList<ShortcutGroup> Groups { get; } =
    [
        new("Revit",
        [
            new Shortcut("Inspect Selection", "F12", Symbol.Cursor)
        ]),
        new("Window",
        [
            new Shortcut("Go to Section", "Ctrl+1 to Ctrl+7"),
            new Shortcut("Search in Tree", "Ctrl+K", Symbol.Search),
            new Shortcut("Search on Page", "Ctrl+F", Symbol.Search),
            new Shortcut(MenuCommand.ExternalDocumentation),
            new Shortcut("Show/Hide Details", "F4", Symbol.PanelRight),
            new Shortcut(MenuCommand.OpenInNewWindow),
            new Shortcut("Edit Revit.ini Value", "F2"),
            new Shortcut("Cancel", "Esc")
        ]),
        new("Members",
        [
            new Shortcut("Open or Evaluate", "Enter"),
            new Shortcut("Open Value in New Window", "Ctrl+Click"),
            new Shortcut(MenuCommand.Edit),
            new Shortcut("Go Back", "Backspace"),
            new Shortcut(MenuCommand.Refresh),
            new Shortcut(MenuCommand.EvaluateAgain),
            new Shortcut(MenuCommand.EvaluateInTransaction),
            new Shortcut("Copy Value", "Ctrl+C"),
            new Shortcut("Select All", "Ctrl+A")
        ]),
        new("Elements",
        [
            new Shortcut(MenuCommand.SelectInRevit),
            new Shortcut(MenuCommand.ZoomToSelection),
            new Shortcut(MenuCommand.Delete)
        ]),
        new("Tree",
        [
            new Shortcut("Copy ID", "Ctrl+C"),
            new Shortcut("Select Multiple Objects", "Ctrl+Click"),
            new Shortcut("Expand/Collapse", "Right and Left")
        ])
    ];
}
