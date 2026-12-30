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
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Desktop.Inspector.Editing;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents a row with a value that a person changes.
/// </summary>
/// <param name="name">The name of the parameter.</param>
/// <param name="value">The value.</param>
/// <param name="previousValue">The value before the last write operation, or <see langword="null" />.</param>
/// <param name="options">The values of a list, or <see langword="null" /> for a text field.</param>
/// <param name="writeAsync">The function that writes a text into the row.</param>
internal sealed partial class EditedRow(string name, string value, string? previousValue, IReadOnlyList<string>? options, Func<EditedRow, string, CancellationToken, Task> writeAsync) : ObservableObject
{
    /// <summary>
    ///     Gets the name of the parameter.
    /// </summary>
    public string Name => name;

    /// <summary>
    ///     Gets the value.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Content))]
    public partial string Value { get; private set; } = value;

    /// <summary>
    ///     Gets the value before the last write operation, or <see langword="null" /> if the value didn't change.
    /// </summary>
    [ObservableProperty]
    public partial string? PreviousValue { get; private set; } = previousValue;

    /// <summary>
    ///     Gets the open editor, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Content))]
    public partial ValueEditor? Editor { get; private set; }

    /// <summary>
    ///     Gets the editor or the value.
    /// </summary>
    public object Content => Editor ?? (object)new TextValue(Value);

    /// <summary>
    ///     Replaces the value with the editor.
    /// </summary>
    public void Edit()
    {
        var editor = new ValueEditor((text, cancellationToken) => writeAsync(this, text, cancellationToken))
        {
            Name = Name,
            InitialText = Value,
            Options = options,
            Placeholder = null
        };

        editor.Closed += (_, _) => Editor = null;
        Editor = editor;
    }

    /// <summary>
    ///     Shows a new value with the previous one beside it.
    /// </summary>
    /// <param name="text">The new value.</param>
    public void Show(string text)
    {
        (PreviousValue, Value) = (Value, text);
    }
}
