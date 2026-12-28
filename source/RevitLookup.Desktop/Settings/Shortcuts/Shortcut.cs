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

namespace RevitLookup.Desktop.Settings.Shortcuts;

/// <summary>
///     Represents an action with its keys.
/// </summary>
/// <param name="Action">The action.</param>
/// <param name="Keys">The combinations, for example <c>Ctrl+1 to Ctrl+7</c>.</param>
internal sealed record Shortcut(string Action, string Keys)
{
    /// <summary>
    ///     Gets the keys and the words between the combinations.
    /// </summary>
    public IReadOnlyList<ShortcutPart> Parts { get; } =
    [
        .. Keys.Split(' ').SelectMany(static word => word is "to" or "and" ? [new ShortcutPart(word, IsKey: false)] : word.Split('+').Select(static key => new ShortcutPart(key, IsKey: true)))
    ];
}
