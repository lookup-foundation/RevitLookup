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

using Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Controls;
using ProCharts.Avalonia;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison.Charts;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ChartsViewTests
{
    [Test]
    public async Task Click_Bar_OpensObjectsOfBar(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenChartsAsync(desktop, cancellationToken);
        var step = window.Comparison;
        var card = window.FindCard("Flipped");
        var bar = ((ChartCard)card.DataContext!).Summary.Content.Bars[0];

        // Act
        window.Click(card.FindVisible<DistributionChart>().Single(), horizontalPart: 0.1, verticalPart: 0.2);
        await window.WaitForSetAsync((int)bar.Value, cancellationToken);
        var filteredStep = window.Comparison;
        window.Inspector.GoBackCommand.Execute(null);
        await window.WaitForSetAsync(desktop.Walls.Count, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(filteredStep.Target.Name).IsEqualTo($"Flipped: {bar.Name} ({bar.Value})");
            await Assert.That(filteredStep.Comparison.Members.Single(member => member.Declaration.Name == "Flipped").Frequencies.Select(frequency => frequency.Text!)).IsEquivalentTo([bar.Name]);
            await Assert.That(window.Comparison).IsEqualTo(step);
            await Assert.That(window.FindCard("Flipped")).IsNotNull();
        }
    }

    [Test]
    public async Task Click_BarWithCompleteSet_PreservesPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenChartsAsync(desktop, cancellationToken);
        var bar = ClickFirstEmptyParameter();
        await window.WaitForSetAsync((int)bar.Value, cancellationToken);
        var path = window.Inspector.Path;

        // Act
        var nextBar = ClickFirstEmptyParameter();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(bar.Value).IsLessThan(desktop.Walls.Count);
            await Assert.That(nextBar.Value).IsEqualTo(bar.Value);
            await Assert.That(window.Inspector.RequestedPath).IsEquivalentTo(path, CollectionOrdering.Matching);
        }

        ChartBar ClickFirstEmptyParameter()
        {
            var card = window.FindCard("Empty parameters");
            window.Click(card.FindVisible<DistributionChart>().Single(), horizontalPart: 0.05, verticalPart: 0.05);

            return ((ChartCard)card.DataContext!).Summary.Content.Bars[0];
        }
    }

    [Test]
    public async Task Click_BranchInContents_SelectsBranchOfTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenChartsAsync(desktop, cancellationToken);
        var card = window.FindCard("Contents");
        var bar = ((ChartCard)card.DataContext!).Summary.Content.Bars[0];

        // Act
        window.Click(card.FindVisible<DistributionChart>().Single(), horizontalPart: 0.1, verticalPart: 0.05);
        await window.WaitForSetAsync((int)bar.Value, cancellationToken);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows is [{ Name: var name }] && name == bar.Name, cancellationToken);

        // Assert
        await Assert.That(window.Comparison.Target.Name).IsEqualTo($"{bar.Name} ({bar.Value})");
        await Assert.That(window.Inspector.Path).HasSingleItem();
    }

    [Test]
    public async Task Click_OtherBranchesInContents_OpensTheirObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenChartsAsync(desktop, cancellationToken);
        var card = window.FindCard("Contents");
        var bars = ((ChartCard)card.DataContext!).Summary.Content.Bars;

        // Act
        window.Click(card.FindVisible<DistributionChart>().Single(), horizontalPart: 0.1, verticalPart: 0.95);
        await window.WaitForSetAsync((int)bars[^1].Value, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(bars.Sum(bar => bar.Value)).IsEqualTo(desktop.Walls.Count);
            await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo([$"Walls ({desktop.Walls.Count})", $"{bars[^1].Name} ({bars[^1].Value})"], CollectionOrdering.Matching);
            await Assert.That(window.Comparison.Comparison.Members.Single(member => member.Declaration.Name == "Name").Frequencies.Select(frequency => frequency.Text)).DoesNotContain(bars[0].Name);
        }
    }

    [Test]
    public async Task Open_Walls_SelectsChartByKindOfValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenChartsAsync(desktop, cancellationToken);

        // Assert
        var cards = window.Comparison.Rows.OfType<ChartCard>().DistinctBy(card => card.Name).ToDictionary(card => card.Name);
        using (Assert.Multiple())
        {
            await Assert.That(window.Comparison.Rows[0].Name).IsEqualTo("Contents");
            await Assert.That(window.Comparison.Rows[^1].Name).IsEqualTo("Empty parameters");
            await Assert.That(cards["Length"].Summary.Content).IsNotNull().And.Member(content => content.HasColumns, hasColumns => hasColumns.IsTrue()).And.Member(content => content.HasColumnNames, hasNames => hasNames.IsFalse());
            await Assert.That(cards["Orientation"].Summary.Content.Bars.Select(bar => bar.Name)).IsEquivalentTo(["N", "NE", "E", "SE", "S", "SW", "W", "NW"], CollectionOrdering.Matching);
            await Assert.That(cards["Flipped"].Summary.Content.HasColumns).IsFalse();
            await Assert.That(cards.Keys).DoesNotContain("UniqueId").And.DoesNotContain("Document");
        }
    }

    [Test]
    public async Task SelectMeasure_Area_ShowsSumsOfBars(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenChartsAsync(desktop, cancellationToken);
        var step = window.Comparison;
        var area = step.Comparison.Members.Single(member => member.Declaration.Name == "Area");

        // Act
        step.Charts.SelectedMeasure = step.Charts.Measures.Single(measure => measure.Member == area);
        ConnectedDesktop.Settle();

        // Assert
        var content = ((ChartCard)window.FindCard("Contents").DataContext!).Summary.Content;
        var sum = Enumerable.Range(0, step.Comparison.ObjectCount).Sum(index => area.Frequencies[area.GetValueIndex(index)].Number ?? 0);
        await Assert.That(content.Maximum!.Value).IsEqualTo(sum).Within(0.001);
        await Assert.That(content.Format(1)).EndsWith(" m²");
    }

    [Test]
    public async Task Click_TitleOfCard_ShowsMemberInDetails(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenChartsAsync(desktop, cancellationToken);

        // Act
        window.Click(window.FindCard("Area").FindVisible<Button>().Single());
        await window.WaitAsync(() => window.Inspector.Details.Content?.Title == "Area", cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.DetailsValues.Keys).Contains("Minimum").And.Contains("Maximum").And.Contains("Average").And.Contains("Sum");
    }

    [Test]
    public async Task Open_TwoObjectsWithoutGroups_ShowsEmptyState(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var levels = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels");
        var window = await desktop.RequestWindowAsync(cancellationToken, levels[0], levels[1]);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        // Act
        window.Inspector.Comparison.Layout = ComparisonLayout.Charts;
        window.Comparison.SearchText = "Orientation";
        await window.WaitAsync(() => window.Comparison.IsEmpty, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.FindVisible<EmptyState>().Select(state => state.Header)).IsEquivalentTo(new object?[] { "Nothing to show" });
    }

    [Test]
    public async Task Open_ObjectsWithOneEmptyParameter_ShowsChartWithOneBar(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var door = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[0];

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], door);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        var card = window.FindVisible<DetailsView>().Single().FindVisible<ChartCardView>().Single(static view => view.DataContext is ChartCard { Name: "Empty parameters" });
        var chart = card.FindVisible<DistributionChart>().Single();
        var bar = ((ChartCard)card.DataContext!).Summary.Content.Bars.Single();
        using (Assert.Multiple())
        {
            await Assert.That(chart.ChartContent?.Bars).IsEquivalentTo([bar]);
            await Assert.That(chart.FindVisible<ProChartView>().Single().ChartModel?.Snapshot.Series[0].Values).IsEquivalentTo(new double?[] { bar.Value });
        }
    }

    [Test]
    public async Task Open_PanelsOfRibbon_ComparesTheirValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Application);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("UI components"), cancellationToken);
        await window.ExpandAsync(window.FindRow("Architecture"), cancellationToken);
        var panels = window.FindRow("Architecture").Children;
        window.Inspector.Comparison.Layout = ComparisonLayout.Charts;

        // Act
        window.Explorer.Tree.Select(panels);
        await window.Explorer.OpenSelectedRowsCommand.ExecuteAsync(null);
        await window.WaitForSetAsync(panels.Length, cancellationToken);

        // Assert
        await Assert.That(window.Comparison.Rows.OfType<ChartCard>().Select(card => card.Name)).Contains("UID");
    }

    private static async Task<LookupWindow> OpenChartsAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 1800);
        window.Inspector.Comparison.Layout = ComparisonLayout.Charts;
        await window.OpenBranchAsync("Walls", desktop.Walls.Count, cancellationToken);

        return window;
    }
}
