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
            new Shortcut("Open the selected elements in RevitLookup", "F12")
        ]),
        new("Window",
        [
            new Shortcut("Open a section", "Ctrl+1 to Ctrl+7"),
            new Shortcut("Search in the tree", "Ctrl+K"),
            new Shortcut("Search in the members or on the page", "Ctrl+F"),
            new Shortcut("Open the external documentation", "F1"),
            new Shortcut("Show or hide the details", "F4"),
            new Shortcut("Open the selected object in a new window", "Shift+Enter"),
            new Shortcut("Open a value in a new window", "Ctrl+Click"),
            new Shortcut("Edit a value of Revit.ini", "F2"),
            new Shortcut("Cancel the reading, the copying, or the pick in Revit", "Esc")
        ]),
        new("Members",
        [
            new Shortcut("Open the value or evaluate the method", "Enter"),
            new Shortcut("Edit the value", "F2"),
            new Shortcut("Go back to the previous object", "Backspace"),
            new Shortcut("Read the values again", "F5"),
            new Shortcut("Evaluate the selected member again", "F8"),
            new Shortcut("Evaluate the selected member in a transaction", "Alt+F8"),
            new Shortcut("Copy the value", "Ctrl+C"),
            new Shortcut("Select all rows", "Ctrl+A")
        ]),
        new("Elements",
        [
            new Shortcut("Select the element in Revit", "F6"),
            new Shortcut("Zoom to the element in Revit", "F7"),
            new Shortcut("Delete the element", "Delete"),
            new Shortcut("Copy the ID in the tree", "Ctrl+C"),
            new Shortcut("Select several objects in the tree", "Ctrl+Click"),
            new Shortcut("Expand and collapse a branch", "Right and Left")
        ])
    ];
}
