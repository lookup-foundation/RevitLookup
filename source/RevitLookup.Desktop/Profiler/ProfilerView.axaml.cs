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
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace RevitLookup.Desktop.Profiler;

/// <summary>
///     Represents the time and the memory of the evaluated members.
/// </summary>
internal sealed partial class ProfilerView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ProfilerView" /> class.
    /// </summary>
    public ProfilerView()
    {
        InitializeComponent();

        // The view model sorts the members. A comparer without differences preserves their order, and a header with a comparer shows the direction.
        foreach (var column in Table.Columns)
        {
            column.CustomSortComparer = Comparer<object>.Create(static (_, _) => 0);
        }

        Table.AddHandler(KeyDownEvent, OnTableKeyDownPreview, RoutingStrategies.Tunnel);
    }

    private ProfilerViewModel? ViewModel => DataContext as ProfilerViewModel;

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);
        ShowSorting();
    }

    private void ShowSorting()
    {
        ListSortDirection? direction = ViewModel is { IsDescending: true } ? ListSortDirection.Descending : ListSortDirection.Ascending;

        foreach (var column in Table.Columns)
        {
            column.SortDirection = Equals(column.Tag, ViewModel?.SortColumn) ? direction : null;
        }
    }

    private void FindMember()
    {
        ViewModel?.FindCommand.Execute(null);
    }

    private void OnTableSorting(object? sender, DataGridColumnEventArgs eventArgs)
    {
        if (eventArgs.Column.Tag is ProfilerColumn column)
        {
            ViewModel?.Sort(column);
            ShowSorting();
            eventArgs.Handled = true;
        }
    }

    private void OnTableTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is Visual source && source.FindAncestorOfType<DataGridRow>(includeSelf: true) is not null)
        {
            FindMember();
        }
    }

    // The table selects the next row with Enter
    private void OnTableKeyDownPreview(object? sender, KeyEventArgs eventArgs)
    {
        if (eventArgs is { Key: Key.Enter, KeyModifiers: KeyModifiers.None })
        {
            FindMember();
            eventArgs.Handled = true;
        }
    }
}
