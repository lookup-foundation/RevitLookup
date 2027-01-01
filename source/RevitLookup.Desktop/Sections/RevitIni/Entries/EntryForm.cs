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

using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Desktop.Sections.RevitIni.Format;

namespace RevitLookup.Desktop.Sections.RevitIni.Entries;

/// <summary>
///     Represents the form that adds an entry or changes its section and name.
/// </summary>
/// <param name="editor">The file.</param>
/// <param name="editedEntry">The entry that the form changes, or <see langword="null" /> for a new one.</param>
/// <param name="sectionNames">The sections that the form suggests.</param>
internal sealed partial class EntryForm(RevitIniEditor editor, SettingState? editedEntry, IReadOnlyList<string> sectionNames) : ObservableObject
{
    /// <summary>
    ///     Gets the title of the form.
    /// </summary>
    public string Title => editedEntry is null ? "New Entry" : "Edit Entry";

    /// <summary>
    ///     Gets the text of the button that saves the entry.
    /// </summary>
    public string SaveText => editedEntry is null ? "Add" : "Save";

    /// <summary>
    ///     Gets the sections that the form suggests.
    /// </summary>
    public IReadOnlyList<string> SectionNames { get; } = sectionNames;

    /// <summary>
    ///     Gets or sets the section.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message), nameof(CanSave))]
    public partial string Section { get; set; } = editedEntry?.Key.Section ?? string.Empty;

    /// <summary>
    ///     Gets or sets the name.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message), nameof(CanSave))]
    public partial string Name { get; set; } = editedEntry?.Key.Name ?? string.Empty;

    /// <summary>
    ///     Gets or sets the value.
    /// </summary>
    [ObservableProperty]
    public partial string Value { get; set; } = editedEntry?.Value ?? string.Empty;

    /// <summary>
    ///     Gets or sets the reason why the entry is not in the file, or <see langword="null" /> before the first attempt.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message))]
    public partial string? SaveError { get; set; }

    /// <summary>
    ///     Gets the text about the problem and its solution, or <see langword="null" /> if there is no problem.
    /// </summary>
    public string? Message => FindProblem() ?? SaveError;

    /// <summary>
    ///     Gets a value indicating whether the form has a section and a name that the file can contain.
    /// </summary>
    public bool CanSave => !string.IsNullOrWhiteSpace(Section) && !string.IsNullOrWhiteSpace(Name) && FindProblem() is null;

    private EntryKey Key => new(Section.Trim(), Name.Trim());

    /// <summary>
    ///     Writes the entry to the file.
    /// </summary>
    /// <returns>The section and the name of the entry.</returns>
    /// <exception cref="IniFileException">The file is not available.</exception>
    /// <remarks>Another value enables a disabled entry.</remarks>
    public EntryKey Save()
    {
        var value = Value.Trim();
        var entry = new IniEntry(Key, value, editedEntry is null or { IsEnabled: true } || value != editedEntry.Value);
        if (editedEntry is not null && editedEntry.Key != entry.Key)
        {
            editor.Replace(editedEntry.Key, entry);
        }
        else
        {
            editor.Set(entry);
        }

        return entry.Key;
    }

    private string? FindProblem()
    {
        if (Section.AsSpan().ContainsAny('[', ']'))
        {
            return "Remove the characters [ and ] from the section.";
        }

        if (Name.Contains('=') || Name.TrimStart() is [';' or '[', ..])
        {
            return "Remove the characters = ; [ from the name.";
        }

        return Key != editedEntry?.Key && editor.Contains(Key) ? "This entry already exists. Change its value in the table." : null;
    }
}
