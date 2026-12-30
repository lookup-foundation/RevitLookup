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
    ///     Initializes a new instance of the <see cref="ValueEditorPageViewModel" /> class.
    /// </summary>
    public ValueEditorPageViewModel()
    {
        Rows =
        [
            new EditedRow("Comments", "Fire-rated wall", previousValue: null, options: null, WriteAsync),
            new EditedRow("Location Line", "Finish Face: Interior", "Finish Face: Exterior", ["Wall Centerline", "Core Centerline", "Finish Face: Exterior", "Finish Face: Interior", "Core Face: Exterior", "Core Face: Interior"], WriteAsync),
            new EditedRow("Unconnected Height", "3000 mm", previousValue: null, options: null, WriteAsync)
        ];
        SelectedRow = Rows[0];
    }

    /// <summary>
    ///     Gets the results of a write operation.
    /// </summary>
    public static IReadOnlyList<WriteResult> Results { get; } = Enum.GetValues<WriteResult>();

    /// <summary>
    ///     Gets the XAML of a row.
    /// </summary>
    public static string Xaml { get; } = XamlSnippet.WriteElement("editing:PreviousValuePanel",
        [],
        XamlSnippet.WriteElement("editing:ValueEditorView", [("DataContext", "{Binding Editor}")]),
        XamlSnippet.WriteElement("ui:Badge", [("Content", "{Binding PreviousValue}")]));

    /// <summary>
    ///     Gets the rows with a value from a text field and from a list.
    /// </summary>
    public IReadOnlyList<EditedRow> Rows { get; }

    /// <summary>
    ///     Gets or sets the row that <see cref="EditCommand" /> changes, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand))]
    public partial EditedRow? SelectedRow { get; set; }

    /// <summary>
    ///     Gets or sets the result of the next write operation.
    /// </summary>
    [ObservableProperty]
    public partial WriteResult Result { get; set; }

    private bool CanEdit => SelectedRow is not null;

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Edit()
    {
        SelectedRow!.Edit();
    }

    private async Task WriteAsync(EditedRow row, string text, CancellationToken cancellationToken)
    {
        switch (Result)
        {
            case WriteResult.Delayed:
                await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                break;
            case WriteResult.Rejected:
                throw new RemoteInvocationException($"The value \"{text}\" is not valid for the parameter \"{row.Name}\".", errorCode: 0, errorData: null);
        }

        row.Show(text);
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
