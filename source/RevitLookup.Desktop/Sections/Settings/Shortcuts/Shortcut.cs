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

using Avalonia.Input;
using Avalonia.Input.Platform;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Objects.Menus;

namespace RevitLookup.Desktop.Sections.Settings.Shortcuts;

/// <summary>
///     Represents an action with its keys.
/// </summary>
/// <param name="Name">The name of the action.</param>
/// <param name="Keys">The combinations, for example <c>Ctrl+1 to Ctrl+7</c>.</param>
/// <param name="Icon">The icon that the action has on a button, or the default value for an empty place.</param>
internal sealed record Shortcut(string Name, string Keys, Symbol Icon = default)
{
    // Enter and Return are one key in the enumeration, and its default name is Return
    private static readonly KeyGestureFormatInfo KeyNames = new(new Dictionary<Key, string> { [Key.Enter] = "Enter" });

    /// <summary>
    ///     Initializes a new instance of the <see cref="Shortcut" /> class for a command of the context menus.
    /// </summary>
    /// <param name="command">The command.</param>
    public Shortcut(MenuCommand command) : this(command.Name, command.Gesture.ToString("p", KeyNames), command.Icon ?? default)
    {
    }

    /// <summary>
    ///     Gets the keys and the words between the combinations.
    /// </summary>
    public IReadOnlyList<ShortcutPart> Parts { get; } =
    [
        .. Keys.Split(' ').SelectMany(static word => word is "to" or "and" ? [new ShortcutPart(word, IsKey: false)] : word.Split('+').Select(static key => new ShortcutPart(key, IsKey: true)))
    ];
}
