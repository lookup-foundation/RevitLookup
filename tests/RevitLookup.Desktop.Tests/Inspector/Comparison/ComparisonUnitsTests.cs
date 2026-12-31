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

using System.Text.RegularExpressions;
using Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed partial class ComparisonUnitsTests
{
    /// <summary>
    ///     The number of the walls that the emulated Revit evaluates within <see cref="InspectorViewModel.ReplacementDelay" />.
    /// </summary>
    private const int ObjectCount = 3;

    /// <summary>
    ///     The number of the walls whose lengths a histogram shows.
    /// </summary>
    private const int HistogramObjectCount = 20;

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(ComparisonLayout.List, 0)]
    [Arguments(ComparisonLayout.List, 1)]
    [Arguments(ComparisonLayout.List, 10)]
    [Arguments(ComparisonLayout.List, 50)]
    [Arguments(ComparisonLayout.Table, 0)]
    [Arguments(ComparisonLayout.Table, 10)]
    [Arguments(ComparisonLayout.Table, 50)]
    [Arguments(ComparisonLayout.Charts, 0)]
    [Arguments(ComparisonLayout.Charts, 10)]
    [Arguments(ComparisonLayout.Charts, 50)]
    public async Task UnitSystem_Change_ReplacesQuantitiesTogether(ComparisonLayout layout, int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, layout, cancellationToken);
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(responseMilliseconds);
        var recorder = new FrameRecorder<string>(_timeProvider, () => ReadContent(window));

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => SelectUnits(desktop, UnitSystem.Imperial));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames).Count().IsEqualTo(2);
            await Assert.That(recorder.Frames[0].Content).Matches(MetricNumber);
            await Assert.That(recorder.Frames[^1].Content).DoesNotMatch(MetricNumber).And.Matches(ImperialNumber);
            await Assert.That(recorder.Frames[^1].Content).DoesNotContain("Feet and fractional inches");
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(InspectorViewModel.ReplacementDelay);
        }
    }

    [Test]
    public async Task UnitSystem_Change_ConvertsRangesAveragesAndSums(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, ComparisonLayout.Charts, cancellationToken, HistogramObjectCount);
        var metricChart = GetChart(window, "Length");
        var metricSum = window.Comparison.Comparison.Members.Single(static member => member.Declaration.Name == "Length").Shares.Sum(static share => share.Number!.Value * share.ObjectCount);

        // Act
        SelectUnits(desktop, UnitSystem.Imperial);
        await window.WaitForSetAsync(HistogramObjectCount, cancellationToken);

        // Assert
        var chart = GetChart(window, "Length");
        using (Assert.Multiple())
        {
            await Assert.That([metricChart.Average!, metricChart.Sum!, metricChart.Content.StartText!, metricChart.Content.EndText!, metricChart.Content.Bars[0].Name]).All(static text => text.EndsWith(" mm", StringComparison.Ordinal));
            await Assert.That([chart.Average!, chart.Sum!, chart.Content.StartText!, chart.Content.EndText!, chart.Content.Bars[0].Name]).All(static text => text.Contains("' - ", StringComparison.Ordinal) && text.EndsWith('"'));
            await Assert.That(chart.Sum).IsEqualTo(FeetInchText.Format(metricSum / 304.8, denominator: 32));
            await Assert.That(chart.Content.Bars.Sum(static bar => bar.Value)).IsEqualTo(metricSum / 304.8).Within(0.001);
        }
    }

    [Test]
    [Arguments(null, HistogramObjectCount, 0)]
    [Arguments("Length", ObjectCount, 0)]
    [Arguments("Length", ObjectCount, 10)]
    public async Task UnitSystem_Change_ReplacesDetailsOnce(string? memberName, int objectCount, int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, ComparisonLayout.List, cancellationToken, objectCount);
        window.Comparison.SelectedRow = window.Comparison.Rows.OfType<ComparedRow>().FirstOrDefault(member => member.Name == memberName);
        _timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(responseMilliseconds);
        var recorder = new FrameRecorder<string>(_timeProvider, () => ReadDetails(window));

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => SelectUnits(desktop, UnitSystem.Imperial));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames).Count().IsEqualTo(2);
            await Assert.That(recorder.Frames[0].Content).Matches(MetricNumber);
            await Assert.That(recorder.Frames[^1].Content).DoesNotMatch(MetricNumber).And.Matches(ImperialNumber);
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(InspectorViewModel.ReplacementDelay);
        }
    }

    [Test]
    [Arguments(UnitSystem.Project, true)]
    [Arguments(UnitSystem.Metric, false)]
    public async Task UnitsOfProject_Change_AppliesOnlyToProjectUnits(UnitSystem unitSystem, bool isImperial, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectUnits(desktop, unitSystem);
        var window = await OpenAsync(desktop, ComparisonLayout.List, cancellationToken);

        // Act
        await desktop.ChangeUnitsAsync(ProjectUnits.Imperial, cancellationToken);
        await window.WaitAsync(() => window.Comparison.IsOutdated, cancellationToken);
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        await Assert.That(ImperialNumber.IsMatch(ReadContent(window))).IsEqualTo(isImperial);
        await Assert.That(MetricNumber.IsMatch(ReadContent(window))).IsEqualTo(!isImperial);
    }

    [Test]
    public async Task UnitsOfProject_WallsOfTwoProjects_ShowsUnitsOfEach(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var metricWall = desktop.Addin.Revit.Session.ActiveDocument!.Walls[0];
        var imperialWall = desktop.Addin.Revit.OpenDocument(ModelSize.Medium).Walls[0];
        await desktop.ChangeUnitsAsync(ProjectUnits.Imperial, cancellationToken);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, metricWall, imperialWall);
        window.Resize(width: 1400, height: 1000);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        PinQuantities(window);
        var content = ReadContent(window);
        var members = window.Comparison.Comparison.Members;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Single(static member => member.Declaration.Name == "Id").Shares.Select(static share => share.Text!)).IsEquivalentTo([$"{metricWall.Id}"]);

            foreach (var name in new[] { "Length", "Area", "Volume" })
            {
                var texts = members.Single(member => member.Declaration.Name == name).Shares.Select(static share => share.Text!).ToArray();
                await Assert.That(texts).Count().IsEqualTo(2);
                await Assert.That(texts[0]).Matches(MetricNumber);
                await Assert.That(texts[1]).Matches(ImperialNumber);
                await Assert.That(content).Contains(texts[0]).And.Contains(texts[1]);
            }
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(50)]
    public async Task GoBack_UnitsChanged_NeverShowsPreviousUnits(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, ComparisonLayout.List, cancellationToken);
        var share = window.Comparison.Rows.OfType<ComparedRow>().First(static member => member.Shares is [{ Values.ObjectCount: > 1 }, ..]).Shares[0];
        share.FilterCommand.Execute(share.Values);
        await WaitForSetAsync(window, share.Values.ObjectCount, cancellationToken);
        SelectUnits(desktop, UnitSystem.Imperial);
        await WaitForSetAsync(window, share.Values.ObjectCount, cancellationToken);
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(responseMilliseconds);
        var recorder = new FrameRecorder<(int StepCount, string List)>(_timeProvider, () => (window.Inspector.Path.Count, ReadContent(window)));

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => window.Inspector.GoBackCommand.Execute(null));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames.Select(static frame => frame.Content.StepCount)).IsEquivalentTo([2, 1], CollectionOrdering.Matching);
            await Assert.That(recorder.Frames.Select(static frame => frame.Content.List)).ContainsOnly(static list => !MetricNumber.IsMatch(list));
            await Assert.That(recorder.Frames[^1].Content.List).Matches(ImperialNumber);
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(InspectorViewModel.ReplacementDelay);
        }
    }

    [Test]
    public async Task OpenNewWindow_UnitsOfFilteredSetChanged_ShowsCurrentUnits(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, ComparisonLayout.List, cancellationToken);
        var share = window.Comparison.Rows.OfType<ComparedRow>().First(static member => member.Shares is [{ Values.ObjectCount: > 1 }, ..]).Shares[0];
        share.FilterCommand.Execute(share.Values);
        await window.WaitForSetAsync(share.Values.ObjectCount, cancellationToken);
        SelectUnits(desktop, UnitSystem.Imperial);
        await window.WaitForSetAsync(share.Values.ObjectCount, cancellationToken);

        // Act
        window.ViewModel.OpenNewWindowCommand.Execute(null);
        await window.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        var newWindow = desktop.Windows[1];
        await newWindow.WaitForSetAsync(share.Values.ObjectCount, cancellationToken);
        newWindow.Inspector.GoBackCommand.Execute(null);
        await newWindow.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        await Assert.That(ReadContent(newWindow)).DoesNotMatch(MetricNumber).And.Matches(ImperialNumber);
    }

    [Test]
    public async Task UnitSystem_ChangeTwiceAfterCancellation_ReadsOnlySameObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        desktop.AfterNextObjects(() => desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(100));
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls]);
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(100));

            return window.Inspector.CurrentStep is ComparisonStep { Comparison.ReadCount: > 0 };
        }, cancellationToken);
        window.Inspector.CancelCommand.Execute(null);
        Advance();
        var readCount = window.Comparison.Comparison.ReadCount;
        var previousComparison = window.Comparison.Comparison;

        // Act
        SelectUnits(desktop, UnitSystem.Imperial);
        Advance();
        SelectUnits(desktop, UnitSystem.Metric);
        await window.WaitAsync(() =>
        {
            Advance();

            return !window.Comparison.IsReading;
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Comparison.Comparison).IsNotEqualTo(previousComparison);
            await Assert.That(window.Comparison.Comparison.ReadCount).IsEqualTo(readCount).And.IsLessThan(desktop.Walls.Count);
            await Assert.That(window.Comparison.CanReadAll).IsTrue();
        }
    }

    [Test]
    public async Task UnitSystem_ChangeForSetWithoutQuantities_SendsNoRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var materials = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Materials");
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. materials.Take(3)]);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
        var comparison = window.Comparison.Comparison;
        var hasQuantities = comparison.HasQuantities;
        var requestCount = desktop.Requests!.Count("inspection/readMembers");

        // Act
        SelectUnits(desktop, UnitSystem.Imperial);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(hasQuantities).IsFalse();
        await Assert.That(window.Comparison.Comparison).IsEqualTo(comparison);
        await Assert.That(desktop.Requests.Count("inspection/readMembers")).IsEqualTo(requestCount);
    }

    private static async Task<MainWindow> OpenAsync(ConnectedDesktop desktop, ComparisonLayout layout, CancellationToken cancellationToken, int objectCount = ObjectCount)
    {
        var walls = desktop.Walls.GroupBy(wall => wall.Parameters.Count).MaxBy(group => group.Count())!.Take(objectCount);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. walls]);
        window.Resize(width: 1400, height: 1000);
        await window.WaitForSetAsync(objectCount, cancellationToken);

        PinQuantities(window);
        window.Inspector.Comparison.Layout = layout;
        window.Comparison.Charts.SelectedMeasure = window.Comparison.Charts.Measures.FirstOrDefault(static measure => measure.Name == "Length") ?? ChartMeasure.ObjectCount;
        ConnectedDesktop.Settle();

        return window;
    }

    // The pinned members are first in the list and in the table
    private static void PinQuantities(MainWindow window)
    {
        foreach (var member in window.Comparison.Rows.OfType<ComparedRow>().Where(static member => member.Name is "Length" or "Area" or "Volume").ToArray())
        {
            member.TogglePinCommand.Execute(null);
        }

        ConnectedDesktop.Settle();
    }

    private async Task WaitForSetAsync(MainWindow window, int objectCount, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() =>
        {
            Advance();

            return window is { IsReplacing: false, Inspector.CurrentStep: ComparisonStep { IsReading: false } step } && step.Comparison.ReadCount == objectCount;
        }, cancellationToken);
    }

    private void Advance()
    {
        for (var tick = 0; tick < 5; tick++)
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            ConnectedDesktop.Settle();
        }
    }

    private static void SelectUnits(ConnectedDesktop desktop, UnitSystem unitSystem)
    {
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { UnitSystem = unitSystem });
    }

    private static ChartSummary GetChart(MainWindow window, string name)
    {
        return window.Comparison.Rows.OfType<ChartCard>().First(card => card.Name == name).Summary;
    }

    private static string ReadContent(MainWindow window)
    {
        return window.Inspector.Comparison.Layout switch
        {
            ComparisonLayout.Table => string.Join("; ", window.FindVisible<ObjectTableView>().SelectMany(table => window.FindVisible<TextBlock>().Where(text => window.GetPlace(table).Contains(window.GetPlace(text).Center))).Select(text => text.VisibleText)),
            ComparisonLayout.Charts => string.Join("; ", window.FindVisible<ChartCardView>().Select(view => ((ChartCard)view.DataContext!).Summary).SelectMany(ReadCard)),
            _ => string.Join("; ", window.RowList.FindVisible<TextBlock>().Select(text => text.VisibleText))
        };
    }

    private static string ReadDetails(MainWindow window)
    {
        var charts = window.FindVisible<DetailsView>().Single().FindVisible<ChartCardView>().SelectMany(view => ReadCard(((ChartCard)view.DataContext!).Summary));
        var chart = window.FindVisible<DetailsView>().Single().FindVisible<DistributionChart>().Select(chart => chart.ChartContent).SelectMany(ReadChart);

        return string.Join("; ", [.. window.DetailsTexts, .. charts, .. chart]);
    }

    private static IEnumerable<string?> ReadCard(ChartSummary summary)
    {
        return [summary.CountText, summary.Average, summary.Sum, .. ReadChart(summary.Content)];
    }

    private static IEnumerable<string?> ReadChart(ChartContent? content)
    {
        return content is null ? [] : [content.StartText, content.EndText, .. content.Bars.Select(bar => $"{bar.Name}: {content.Format(bar.Value)}")];
    }

    [GeneratedRegex(@"\d;? (mm|m²|m³)(?!\w)")]
    private static partial Regex MetricNumber { get; }

    [GeneratedRegex("""\d' - \d|\d;? (SF|CF)(?!\w)""")]
    private static partial Regex ImperialNumber { get; }
}
