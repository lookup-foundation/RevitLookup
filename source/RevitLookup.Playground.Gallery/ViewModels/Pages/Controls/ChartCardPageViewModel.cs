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
using LookupFoundation.UI.Avalonia.Playground.Markup;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="ChartCardView" /> and of <see cref="DistributionChart" />.
/// </summary>
/// <param name="desktop">The services of the window.</param>
internal sealed partial class ChartCardPageViewModel(EmulatedDesktop desktop) : ObservableObject, IDisposable
{
    /// <summary>
    ///     The height of the columns in the header of the table.
    /// </summary>
    public const double MinimumColumnHeight = 24;

    /// <summary>
    ///     The height of the columns in a card.
    /// </summary>
    public const double MaximumColumnHeight = 160;

    /// <summary>
    ///     Gets the forms of the charts.
    /// </summary>
    public static IReadOnlyList<ChartForm> Forms => ChartForm.All;

    /// <summary>
    ///     Gets or sets the form of the visible chart.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Card))]
    public partial ChartForm Form { get; set; } = Forms[0];

    /// <summary>
    ///     Gets the card with the visible chart, or <see langword="null" /> until the connection to Revit.
    /// </summary>
    public ChartCard? Card => Step?.Rows.OfType<ChartCard>().Single(card => card.Name == Form.CardName);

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
    public string ChartXaml => XamlSnippet.WriteElement("charts:DistributionChart", [("ColumnHeight", $"{ColumnHeight}"), ("ChartContent", "{Binding HeaderChart}")]);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Card))]
    private partial ComparisonStep? Step { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        Step?.Dispose();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await desktop.ConnectAsync();

        var options = ActivatorUtilities.CreateInstance<ComparisonOptions>(desktop.Services);
        options.Layout = ComparisonLayout.Charts;

        var step = ActivatorUtilities.CreateInstance<ComparisonStep>(desktop.Services, ChartForm.CreateTarget(), options, ActivatorUtilities.CreateInstance<MemberListOptions>(desktop.Services));
        step.Start();
        Step = step;
    }
}
