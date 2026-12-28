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
using Avalonia.Controls;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Represents the list of the members in which a person selects the columns of the table.
/// </summary>
internal sealed partial class ColumnListView : UserControl
{
    private ComparisonStep? _step;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ColumnListView" /> class.
    /// </summary>
    public ColumnListView()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        _step?.PropertyChanged -= OnStepPropertyChanged;
        _step = DataContext as ComparisonStep;
        _step?.PropertyChanged += OnStepPropertyChanged;
        ShowMembers();
    }

    private void ShowMembers()
    {
        var searchText = SearchBox.Text ?? string.Empty;
        Members.ItemsSource = _step?.AvailableColumns.Where(member => member.Name.Contains(searchText, StringComparison.CurrentCultureIgnoreCase)).ToArray();
    }

    private void OnSearchBoxTextChanged(object? sender, TextChangedEventArgs eventArgs)
    {
        ShowMembers();
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(ComparisonStep.AvailableColumns))
        {
            ShowMembers();
        }
    }
}
