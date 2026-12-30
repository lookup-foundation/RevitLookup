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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="ValueSummaryView" /> and <see cref="ObjectTableView" />.
/// </summary>
internal sealed partial class ValueSummaryPageViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The width of the values beside the names in the narrowest list.
    /// </summary>
    public const double MinimumWidth = 80;

    private readonly EmulatedInspector _inspector;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ValueSummaryPageViewModel" /> class.
    /// </summary>
    /// <param name="inspector">The comparison with a row for each member.</param>
    /// <param name="table">The comparison with a column for each member.</param>
    public ValueSummaryPageViewModel(EmulatedInspector inspector, EmulatedInspector table)
    {
        Table = table;
        _inspector = inspector;
        _inspector.PropertyChanged += OnInspectorPropertyChanged;
    }

    /// <summary>
    ///     Gets the names of the categories.
    /// </summary>
    public IReadOnlyList<string> Categories => _inspector.Categories;

    /// <summary>
    ///     Gets or sets the category whose elements the page compares.
    /// </summary>
    [ObservableProperty]
    public partial string Category { get; set; } = "Walls";

    /// <summary>
    ///     Gets the members with different values.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ComparedRow> Members { get; private set; } = [];

    /// <summary>
    ///     Gets the comparison with a column for each member.
    /// </summary>
    public EmulatedInspector Table { get; }

    /// <summary>
    ///     Gets or sets the width of the values.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = ExampleWidth.Available;

    /// <summary>
    ///     Gets the XAML of the shares with the selected width.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("shares:ValueSummaryView", [("Width", $"{Width}"), ("DataContext", "{Binding Member}")]);

    /// <inheritdoc />
    public void Dispose()
    {
        _inspector.PropertyChanged -= OnInspectorPropertyChanged;
    }

    partial void OnCategoryChanged(string value)
    {
        LoadCommand.Execute(null);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task LoadAsync(CancellationToken cancellationToken)
    {
        return Task.WhenAll(_inspector.OpenCategoryAsync(Category, ComparisonLayout.List, cancellationToken), Table.OpenCategoryAsync(Category, ComparisonLayout.Table, cancellationToken));
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(EmulatedInspector.Rows))
        {
            Members = [.. _inspector.Rows.OfType<ComparedRow>()];
        }
    }
}
