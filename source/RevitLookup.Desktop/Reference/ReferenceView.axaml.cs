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

using System.ComponentModel;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Menus;
using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Reference;

/// <summary>
///     Represents the view of the section with the identifiers of the Revit API.
/// </summary>
internal sealed partial class ReferenceView : UserControl
{
    // The longest number of BuiltInCategory is 71 wide, and the padding of a cell is 24
    private DataGridLength _hiddenValueWidth = new(95);
    private bool _hasNumberWidth;
    private DataGridCollectionView _rows = new(Array.Empty<IdentifierRow>());

    /// <summary>
    ///     Initializes a new instance of the <see cref="ReferenceView" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public ReferenceView()
    {
        InitializeComponent();
        Table.AddHandler(KeyDownEvent, OnTableKeyDownPreview, RoutingStrategies.Tunnel);
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ReferenceView" /> class.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public ReferenceView(ReferenceViewModel viewModel) : this()
    {
        DataContext = viewModel;

        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        viewModel.LabelsRead += OnViewModelLabelsRead;
        ShowRows();
        ShowSearch();
    }

    private IdentifierRow[] SelectedRows => [..Table.SelectedItems.OfType<IdentifierRow>()];

    private ReferenceViewModel ViewModel => (ReferenceViewModel)DataContext!;

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnAttachedToVisualTree(eventArgs);
        ViewModel.LoadCommand.Execute(null);
    }

    private void ShowRows()
    {
        var sortDescriptions = _rows.SortDescriptions.ToArray();

        _rows = new DataGridCollectionView(ViewModel.Rows);
        _rows.SortDescriptions.AddRange(sortDescriptions);
        Table.ItemsSource = _rows;
        UpdateValueWidth();
    }

    // The numbers and the type IDs have separate widths, and each one remains after a person changes it
    private void UpdateValueWidth()
    {
        if (_hasNumberWidth == ViewModel.HasOnlyNumbers)
        {
            return;
        }

        var column = Table.Columns[^1];
        _hasNumberWidth = ViewModel.HasOnlyNumbers;
        (_hiddenValueWidth, column.Width) = (column.Width, _hiddenValueWidth);
    }

    private void ShowSearch()
    {
        Layout.SearchBox = ViewModel.IsInspecting ? MemberTools.SearchBox : SearchBox;
    }

    private void FocusContent()
    {
        InputElement? content = ViewModel switch
        {
            { HasMembers: true } => Members.FindDescendantOfType<ListBox>(),
            { IsInspecting: true } => RetryButton,
            _ => Table
        };

        content?.Focus();
    }

    private bool OpenSelectedRow()
    {
        if (ViewModel.SelectedRow is not { } row)
        {
            return false;
        }

        ViewModel.OpenMembersCommand.Execute(row);

        return true;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(ReferenceViewModel.Rows):
                ShowRows();
                break;
            case nameof(ReferenceViewModel.OpenIdentifier) when Layout.FocusedPart is not SectionPart.LeftPane:
                // The focused control hides after this event, and the next one is visible after the layout
                Dispatcher.UIThread.Post(FocusContent, DispatcherPriority.Loaded);
                break;
            case nameof(ReferenceViewModel.IsInspecting):
                ShowSearch();
                break;
        }
    }

    private void OnViewModelLabelsRead(object? sender, EventArgs eventArgs)
    {
        if (_rows.SortDescriptions.Count > 0)
        {
            _rows.Refresh();
        }
    }

    // The table moves the selection to the next row after Enter and copies the whole row after Ctrl+C
    private void OnTableKeyDownPreview(object? sender, KeyEventArgs eventArgs)
    {
        switch (eventArgs.KeyModifiers, eventArgs.Key)
        {
            case (KeyModifiers.None, Key.Enter):
                eventArgs.Handled = OpenSelectedRow();
                break;
            case (KeyModifiers.Control, Key.C):
                eventArgs.Handled = true;
                Copy(CopyText.Join(SelectedRows.Select(static row => row.Name)));
                break;
        }
    }

    private async void OnTableContextRequested(object? sender, ContextRequestedEventArgs eventArgs)
    {
        var isRow = eventArgs.Source is Visual source && source.FindAncestorOfType<DataGridRow>(includeSelf: true) is not null;

        // The keyboard opens the menu of the table for the selected rows
        if ((isRow || eventArgs.Source == Table) && SelectedRows is { Length: > 0 } rows)
        {
            eventArgs.Handled = true;
            await CommandMenu.ShowAsync(Table, eventArgs, CommandMenu.NoObjects, _ => CreateMenuGroups(rows));
        }
    }

    private IEnumerable<IReadOnlyList<Control>> CreateMenuGroups(IReadOnlyList<IdentifierRow> rows)
    {
        return
        [
            rows.Count == 1 ? [CommandMenu.CreateItem("Open Members", new KeyGesture(Key.Enter), () => OpenSelectedRow())] : [],
            IdentifierMenu.CreateCopyItems(rows, Copy),
            CommandMenu.CreateDocumentationItems(rows.Count == 1 ? ViewModel.FindDocumentation(SectionPart.Content) : null, this.OpenPage)
        ];
    }

    // The application logs an exception of the clipboard
    private async void Copy(string text)
    {
        await this.CopyAsync(text);
    }

    private void OnTableDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is Visual source && source.FindAncestorOfType<DataGridRow>(includeSelf: true) is not null)
        {
            eventArgs.Handled = OpenSelectedRow();
        }
    }
}
