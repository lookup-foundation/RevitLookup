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

using System.Collections;
using CommunityToolkit.Mvvm.ComponentModel;

namespace RevitLookup.Desktop.Sections.RevitIni.Entries;

/// <summary>
///     Represents an entry in the table of one window.
/// </summary>
/// <param name="state">The entry.</param>
/// <remarks>A change of the entry replaces only its state. The table preserves the selection and the scroll position.</remarks>
internal sealed partial class EntryRow(SettingState state) : ObservableObject
{
    /// <summary>
    ///     Gets the comparer that puts the enabled entries first.
    /// </summary>
    public static IComparer EnabledComparer { get; } = Comparer<EntryRow>.Create(static (left, right) => right.State.IsEnabled.CompareTo(left.State.IsEnabled));

    /// <summary>
    ///     Gets the comparer of the sections.
    /// </summary>
    public static IComparer SectionComparer { get; } = Comparer<EntryRow>.Create(static (left, right) => string.Compare(left.State.Key.Section, right.State.Key.Section, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    ///     Gets the comparer of the names.
    /// </summary>
    public static IComparer NameComparer { get; } = Comparer<EntryRow>.Create(static (left, right) => string.Compare(left.State.Key.Name, right.State.Key.Name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    ///     Gets the comparer of the values.
    /// </summary>
    public static IComparer ValueComparer { get; } = Comparer<EntryRow>.Create(static (left, right) => string.Compare(left.State.Value, right.State.Value, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    ///     Gets the comparer of the default values.
    /// </summary>
    public static IComparer DefaultValueComparer { get; } = Comparer<EntryRow>.Create(static (left, right) => string.Compare(left.State.DefaultValue, right.State.DefaultValue, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    ///     Gets or sets the entry.
    /// </summary>
    [ObservableProperty]
    public partial SettingState State { get; set; } = state;

    /// <summary>
    ///     Checks whether the section, the name, or the value contains a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true" /> if one of them contains the text; otherwise, <see langword="false" />.</returns>
    public bool Matches(string text)
    {
        return State.Key.Section.Contains(text, StringComparison.OrdinalIgnoreCase) || State.Key.Name.Contains(text, StringComparison.OrdinalIgnoreCase) || State.Value.Contains(text, StringComparison.OrdinalIgnoreCase);
    }
}
