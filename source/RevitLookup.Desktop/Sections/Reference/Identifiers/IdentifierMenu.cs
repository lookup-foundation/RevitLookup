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

using Avalonia.Controls;
using Avalonia.Input;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Objects.Menus;

namespace RevitLookup.Desktop.Sections.Reference.Identifiers;

/// <summary>
///     Creates the commands that copy the identifiers.
/// </summary>
internal static class IdentifierMenu
{
    /// <summary>
    ///     Creates the commands of the selected identifiers.
    /// </summary>
    /// <param name="identifiers">The identifiers.</param>
    /// <param name="copy">The function that copies a text.</param>
    /// <returns>The items. A menu contains the label and the value only if an identifier has them.</returns>
    public static IReadOnlyList<Control> CreateCopyItems(IReadOnlyList<IdentifierRow> identifiers, Action<string> copy)
    {
        return
        [
            ..CreateItem("Copy Name", new KeyGesture(Key.C, KeyModifiers.Control), static identifier => identifier.Name),
            ..CreateItem("Copy Label", gesture: null, static identifier => identifier.Label),
            ..CreateItem("Copy Value", gesture: null, static identifier => identifier.Value),
            ..CreateItem("Copy C# Expression", gesture: null, static identifier => identifier.Code)
        ];

        IReadOnlyList<Control> CreateItem(string header, KeyGesture? gesture, Func<IdentifierRow, string?> getText)
        {
            var text = CopyText.Join(identifiers.Select(getText));

            return text.Length == 0 ? [] : [CommandMenu.CreateItem(identifiers.Count == 1 ? header : $"{header}s", gesture, () => copy(text))];
        }
    }
}
