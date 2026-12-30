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
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Inspection;
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Desktop.Inspector.Editing;
using StreamJsonRpc;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="ValueEditorView" /> and of <see cref="PreviousValuePanel" />.
/// </summary>
internal sealed partial class ValueEditorPageViewModel : ObservableObject
{
    /// <summary>
    ///     The width where the value itself fits only in part.
    /// </summary>
    public const double MinimumWidth = 96;

    /// <summary>
    ///     The width where the value and the previous value fit.
    /// </summary>
    public const double MaximumWidth = 312;

    private static readonly string[] LocationLines = ["Wall Centerline", "Core Centerline", "Finish Face: Exterior", "Finish Face: Interior", "Core Face: Exterior", "Core Face: Interior"];

    /// <summary>
    ///     Gets the results of a write operation.
    /// </summary>
    public static IReadOnlyList<WriteResult> Results { get; } = Enum.GetValues<WriteResult>();

    /// <summary>
    ///     Gets or sets the width of the row with the value.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = MaximumWidth;

    /// <summary>
    ///     Gets or sets a value indicating whether the editor shows a list of values in place of a text field.
    /// </summary>
    [ObservableProperty]
    public partial bool HasOptions { get; set; }

    /// <summary>
    ///     Gets or sets the result of the next write operation.
    /// </summary>
    [ObservableProperty]
    public partial WriteResult Result { get; set; }

    /// <summary>
    ///     Gets the value.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Content))]
    public partial string Value { get; private set; } = LocationLines[3];

    /// <summary>
    ///     Gets the value before the last write operation, or <see langword="null" /> if the value didn't change.
    /// </summary>
    [ObservableProperty]
    public partial string? PreviousValue { get; private set; } = LocationLines[2];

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
    ///     Gets the XAML of the row with the selected width.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("editing:PreviousValuePanel",
        [("Width", $"{Width}")],
        XamlSnippet.WriteElement("editing:ValueEditorView", [("DataContext", "{Binding Editor}")]),
        XamlSnippet.WriteElement("ui:Badge", [("Content", "{Binding PreviousValue}")]));

    [RelayCommand]
    private void Edit()
    {
        var editor = new ValueEditor(WriteAsync)
        {
            Name = "Location Line",
            InitialText = Value,
            Options = HasOptions ? LocationLines : null,
            Placeholder = null
        };

        editor.Closed += (_, _) => Editor = null;
        Editor = editor;
    }

    private async Task WriteAsync(string text, CancellationToken cancellationToken)
    {
        switch (Result)
        {
            case WriteResult.Delayed:
                await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                break;
            case WriteResult.Rejected:
                throw new RemoteInvocationException($"The value \"{text}\" is not valid for the parameter \"Location Line\".", errorCode: 0, errorData: null);
        }

        (PreviousValue, Value) = (Value, text);
    }
}

/// <summary>
///     Specifies the result of a write operation.
/// </summary>
internal enum WriteResult
{
    /// <summary>
    ///     Revit writes the value at once.
    /// </summary>
    Written,

    /// <summary>
    ///     Revit writes the value after 3 seconds.
    /// </summary>
    Delayed,

    /// <summary>
    ///     Revit rejects the value and returns the reason.
    /// </summary>
    Rejected
}
