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
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace RevitLookup.Desktop.Inspector.Editing;

/// <summary>
///     Represents a text that a person enters or selects together with the reason why it is wrong.
/// </summary>
internal abstract partial class TextInput : ObservableObject, INotifyDataErrorInfo
{
    /// <inheritdoc />
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>
    ///     Gets the name of the value.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the names that a person selects, or <see langword="null" /> if the value is a text.
    /// </summary>
    [ObservableProperty]
    public required partial IReadOnlyList<string>? Options { get; set; }

    /// <summary>
    ///     Gets the text of the empty field.
    /// </summary>
    public required string? Placeholder { get; init; }

    /// <summary>
    ///     Gets or sets the text.
    /// </summary>
    [ObservableProperty]
    public partial string? Text { get; set; }

    /// <summary>
    ///     Gets the reason why the text is wrong, or <see langword="null" />.
    /// </summary>
    public string? Error { get; private set; }

    /// <inheritdoc />
    public bool HasErrors => Error is not null;

    /// <inheritdoc />
    public IEnumerable GetErrors(string? propertyName)
    {
        return Error is not null && propertyName is null or "" or nameof(Text) ? new[] { Error } : Array.Empty<string>();
    }

    /// <summary>
    ///     Shows the reason why the text is wrong until a person changes the text.
    /// </summary>
    /// <param name="error">The reason, or <see langword="null" />.</param>
    protected void ShowError(string? error)
    {
        if (error != Error)
        {
            Error = error;
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Text)));
        }
    }

    partial void OnTextChanged(string? value)
    {
        ShowError(null);
    }
}
