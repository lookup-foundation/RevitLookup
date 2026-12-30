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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using ProCharts;
using ProCharts.Avalonia;

namespace RevitLookup.Desktop.Inspector.Comparison.Charts;

/// <summary>
///     Represents a <see cref="ProChartView" /> whose columns and bars open their objects.
/// </summary>
internal sealed partial class DistributionChart : Decorator
{
    /// <summary>
    ///     The smallest capacity of a <see cref="StreamingChartDataSource" />.
    /// </summary>
    private const int MinCapacity = 2;

    private readonly ProChartView _chart = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="DistributionChart" /> class.
    /// </summary>
    public DistributionChart()
    {
        Child = _chart;
        _chart.ItemClicked += OnChartItemClicked;
    }

    /// <summary>
    ///     Gets or sets the data of the chart.
    /// </summary>
    [GeneratedStyledProperty]
    public partial ChartContent? ChartContent { get; set; }

    /// <summary>
    ///     Gets or sets the height of the columns with their texts.
    /// </summary>
    [GeneratedStyledProperty]
    public partial double ColumnHeight { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ChartContentProperty || change.Property == ColumnHeightProperty)
        {
            Update();
        }
    }

    private void Update()
    {
        var previousModel = _chart.ChartModel;
        _chart.Height = ChartContent is { HasColumns: true } ? ColumnHeight : double.NaN;
        _chart.StartText = ChartContent?.StartText;
        _chart.EndText = ChartContent?.EndText;
        _chart.IsItemClickEnabled = ChartContent?.Bars.Any(static bar => bar.Open is not null) is true;
        _chart.ChartModel = ChartContent is null ? null : CreateModel(ChartContent);
        previousModel?.Dispose();
    }

    private static ChartModel CreateModel(ChartContent content)
    {
        var source = new StreamingChartDataSource(Math.Max(content.Bars.Count, MinCapacity), kind: content.HasColumns ? ChartSeriesKind.Column : ChartSeriesKind.Bar);
        source.AppendRange([..content.Bars.Select((bar, index) => new ChartSample(index, bar.Value, bar.Name))]);

        var model = new ChartModel { DataSource = source };
        model.Legend.IsVisible = false;
        model.CategoryAxis.IsVisible = !content.HasColumns || content.HasColumnNames;
        model.ValueAxis.IsVisible = false;
        model.ValueAxis.Maximum = content.Maximum;
        model.ValueAxis.LabelFormatter = content.Format;

        return model;
    }

    private void OnChartItemClicked(object? sender, ChartItemClickedEventArgs eventArgs)
    {
        if (ChartContent is { } content && eventArgs.Hit.PointIndex < content.Bars.Count && content.Bars[eventArgs.Hit.PointIndex].Value > 0)
        {
            content.Bars[eventArgs.Hit.PointIndex].Open?.Invoke(eventArgs.KeyModifiers is KeyModifiers.Control);
        }
    }
}
