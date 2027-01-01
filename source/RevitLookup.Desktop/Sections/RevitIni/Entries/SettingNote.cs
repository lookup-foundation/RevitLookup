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

using RevitLookup.Desktop.Sections.RevitIni.Format;

namespace RevitLookup.Desktop.Sections.RevitIni.Entries;

/// <summary>
///     Represents the change of an entry in this session.
/// </summary>
/// <param name="Text">The text of the badge, for example <c>Previous: 2</c>.</param>
/// <param name="Detail">The text of the tip, for example <c>Previous value: 2</c>.</param>
internal sealed record SettingNote(string Text, string Detail)
{
    /// <summary>
    ///     Gets the note of an entry that a person added.
    /// </summary>
    public static SettingNote Added { get; } = new("new", "Added in this session");

    /// <summary>
    ///     Creates the note with the name before the change.
    /// </summary>
    /// <param name="key">The previous section and name.</param>
    /// <returns>The <see cref="SettingNote" />.</returns>
    public static SettingNote CreateName(EntryKey key)
    {
        return Create("name", $"{key.Section}, {key.Name}");
    }

    /// <summary>
    ///     Creates the note with the value before the change.
    /// </summary>
    /// <param name="value">The previous value.</param>
    /// <returns>The <see cref="SettingNote" />.</returns>
    public static SettingNote CreateValue(string value)
    {
        return Create("value", value.Length == 0 ? "empty" : value);
    }

    /// <summary>
    ///     Creates the note with the state before the change.
    /// </summary>
    /// <param name="isEnabled"><see langword="true" /> if Revit read the entry from the file; otherwise, <see langword="false" />.</param>
    /// <returns>The <see cref="SettingNote" />.</returns>
    public static SettingNote CreateState(bool isEnabled)
    {
        return Create("state", isEnabled ? "enabled" : "disabled");
    }

    private static SettingNote Create(string subject, string text)
    {
        return new SettingNote($"Previous: {text}", $"Previous {subject}: {text}");
    }
}
