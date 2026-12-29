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
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="ChartCardView" /> and of <see cref="DistributionChart" />.
/// </summary>
internal sealed partial class ChartCardPageViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The height of the columns in the header of the table.
    /// </summary>
    public const double MinimumColumnHeight = 24;

    /// <summary>
    ///     The height of the columns in a card.
    /// </summary>
    public const double MaximumColumnHeight = 160;

    private readonly EmulatedInspector _inspector;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ChartCardPageViewModel" /> class.
    /// </summary>
    /// <param name="inspector">The comparison of the elements.</param>
    public ChartCardPageViewModel(EmulatedInspector inspector)
    {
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
    ///     Gets the cards of the comparison.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChartCard> Cards { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the visible card.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeaderChart))]
    public partial ChartCard? Card { get; set; }

    /// <summary>
    ///     Gets the chart in the header of the table, or <see langword="null" /> if the header shows a text.
    /// </summary>
    public ChartContent? HeaderChart => Card?.Member?.HeaderChart;

    /// <summary>
    ///     Gets or sets the width of the card.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CardXaml))]
    public partial double Width { get; set; } = ExampleWidth.Available;

    /// <summary>
    ///     Gets or sets the height of the columns.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChartXaml))]
    public partial double ColumnHeight { get; set; } = MinimumColumnHeight;

    /// <summary>
    ///     Gets the XAML of the card with the selected width.
    /// </summary>
    public string CardXaml => XamlSnippet.WriteElement("charts:ChartCardView", [("Width", $"{Width}"), ("DataContext", "{Binding Card}")]);

    /// <summary>
    ///     Gets the XAML of the chart with the selected height.
    /// </summary>
    public string ChartXaml => XamlSnippet.WriteElement("charts:DistributionChart", [("ColumnHeight", $"{ColumnHeight}"), ("Content", "{Binding HeaderChart}")]);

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
        return _inspector.OpenCategoryAsync(Category, ComparisonLayout.Charts, cancellationToken);
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is not nameof(EmulatedInspector.Rows))
        {
            return;
        }

        var name = Card?.Name;
        Cards = [.. _inspector.Rows.OfType<ChartCard>()];
        Card = Cards.FirstOrDefault(card => card.Name == name) ?? Cards.FirstOrDefault();
    }
}
