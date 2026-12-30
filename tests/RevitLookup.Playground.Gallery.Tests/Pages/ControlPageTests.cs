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
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Inspection;
using LookupFoundation.UI.Avalonia.Markdown;
using LookupFoundation.UI.Avalonia.Playground.Controls;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Tests;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;
using RevitLookup.Playground.Gallery.Views.Pages.Controls;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Gallery.Tests.Pages;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ControlPageTests
{
    [Test]
    public async Task Members_Values_CoverTypesOfWindow()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();

        // Act
        var viewModel = (ValuesPageViewModel)(await gallery.OpenAsync<ValuesPage>()).DataContext!;
        var types = viewModel.Members.Select(member => ValueFormatter.Format(member).GetType()).Distinct();

        // Assert
        await Assert.That(types).IsEquivalentTo(typeof(FlagValue).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(FormattedValue)))).Because("the page shows each value that only RevitLookup has");
    }

    [Test]
    public async Task Kind_Shapes_CoverKindsOfWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var viewModel = (GeometryPreviewPageViewModel)(await gallery.OpenAsync<GeometryPreviewPage>()).DataContext!;

        foreach (var kind in GeometryPreviewPageViewModel.Kinds)
        {
            // Act
            viewModel.Kind = kind;
            await GalleryWindow.WaitAsync(() => viewModel.Shape?.Picture.Kind == kind, cancellationToken);

            // Assert
            await Assert.That(viewModel.Shape!.Options.Options.Kind).IsEqualTo(kind);
        }

        await Assert.That(GeometryPreviewPageViewModel.Kinds).IsEquivalentTo(gallery.Services.GetRequiredService<EmulatedDesktop>().Services.GetRequiredService<GeometryOptions>().Shapes.Select(shape => shape.Kind));
    }

    [Test]
    public async Task ShowInRevit_Page_HasCompleteBackground(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<GeometryPreviewPage>();
        var viewModel = (GeometryPreviewPageViewModel)page.DataContext!;

        // Act
        await GalleryWindow.WaitAsync(() => viewModel.Shape is not null, cancellationToken);

        // Assert
        var preview = page.GetVisualDescendants().OfType<GeometryPreview>().First();
        foreach (var button in preview.GetVisualDescendants().OfType<Button>().Where(static button => button.IsEffectivelyVisible))
        {
            var place = new Rect(button.Bounds.Size).TransformToAABB(button.TransformToVisual(preview)!.Value);
            await Assert.That(new Rect(preview.Bounds.Size).Contains(place)).IsTrue().Because($"{place} is inside {preview.Bounds.Size}");
        }
    }

    [Test]
    public async Task Construction_EachConstruction_ShowsRowForEachLayer(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<CompoundStructurePage>();
        var viewModel = (CompoundStructurePageViewModel)page.DataContext!;

        var layerCounts = CompoundStructurePageViewModel.Constructions.Select(static construction => WallStructure.GetLayers(construction).Count).ToArray();
        await Assert.That(layerCounts).IsInDescendingOrder().And.HasDistinctItems();

        foreach (var construction in CompoundStructurePageViewModel.Constructions.Reverse())
        {
            var previousPicture = viewModel.Picture;

            // Act
            viewModel.Construction = construction;
            await GalleryWindow.WaitAsync(() => viewModel.Picture != previousPicture, cancellationToken);

            // Assert
            await Assert.That(page.GetVisualDescendants().OfType<CompoundStructureView>().First().GetVisualDescendants().OfType<Button>().Count(static button => button.DataContext is LayerItem)).IsEqualTo(WallStructure.GetLayers(construction).Count).Because(construction);
        }
    }

    [Test]
    [Arguments(nameof(WriteResult.Written), "Core Centerline", "Finish Face: Interior")]
    [Arguments(nameof(WriteResult.Delayed), "Core Centerline", "Finish Face: Interior")]
    [Arguments(nameof(WriteResult.Rejected), "Finish Face: Interior", "Finish Face: Exterior")]
    public async Task Edit_WriteResult_ShowsValueAndPreviousValue(string resultName, string expectedValue, string expectedPreviousValue, CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var viewModel = (ValueEditorPageViewModel)(await gallery.OpenAsync<ValueEditorPage>()).DataContext!;
        viewModel.Result = Enum.Parse<WriteResult>(resultName);
        var row = viewModel.SelectedRow = viewModel.Rows[1];

        // Act
        viewModel.EditCommand.Execute(null);
        var editor = row.Editor!;
        editor.Text = "Core Centerline";
        await editor.CommitAsync().WaitAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(row.Value).IsEqualTo(expectedValue);
            await Assert.That(row.PreviousValue).IsEqualTo(expectedPreviousValue);
            await Assert.That(editor.HasErrors).IsEqualTo(resultName is nameof(WriteResult.Rejected));
        }
    }

    [Test]
    public async Task Release_EachRelease_ShowsItsNotes()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<ChangelogPage>();
        var viewModel = (ChangelogPageViewModel)page.DataContext!;

        foreach (var release in ChangelogPageViewModel.Releases)
        {
            // Act
            viewModel.Release = release;
            GalleryWindow.Settle();

            // Assert
            await Assert.That(page.GetVisualDescendants().OfType<MarkdownView>().Single().Markdown).IsEqualTo(release.Body);
        }
    }

    [Test]
    [Arguments("Bars", false, false, 4)]
    [Arguments("Ranges of numbers", true, false, 7)]
    [Arguments("Directions", true, true, 8)]
    [Arguments("Long names", false, false, 4)]
    [Arguments("Many values", false, false, 7)]
    [Arguments("One value", false, false, 1)]
    public async Task Form_EachForm_ShowsItsChart(string formName, bool hasColumns, bool hasColumnNames, int barCount)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<ChartCardPage>();
        var viewModel = (ChartCardPageViewModel)page.DataContext!;

        // Act
        viewModel.Form = ChartCardPageViewModel.Forms.Single(form => form.Name == formName);
        GalleryWindow.Settle();

        // Assert
        var chart = page.GetVisualDescendants().OfType<DistributionChart>().First().ChartContent!;
        using (Assert.Multiple())
        {
            await Assert.That((chart.HasColumns, chart.HasColumnNames)).IsEqualTo((hasColumns, hasColumnNames));
            await Assert.That(chart.Bars.Count).IsEqualTo(barCount);
        }
    }

    [Test]
    public async Task CreateStep_SampleWalls_ReadsNothingFromRevit()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var desktop = gallery.Services.GetRequiredService<EmulatedDesktop>();
        await desktop.ConnectAsync();

        // Act
        using var step = ChartForm.CreateStep(desktop.Services, ComparisonLayout.Charts);

        // Assert
        await Assert.That(step.CanCancel).IsFalse().Because("the emulated Revit has no object with the identifier of a sample wall");
    }

    [Test]
    public async Task HeaderChart_MemberWithNewValues_ShowsNewValues()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<ChartCardPage>();
        var viewModel = (ChartCardPageViewModel)page.DataContext!;
        var member = viewModel.Card!.Member!;
        var previousBars = member.HeaderChart!.Bars.Select(static bar => bar.Value).ToArray();

        // Act
        member.Show(member.Values.CreateSubset(objectIndexes: [0, 1, 2], readPositions: [0, 1, 2]));

        // Assert
        var chart = page.GetVisualDescendants().OfType<DistributionChart>().Last();
        var bars = member.HeaderChart!.Bars.Select(static bar => bar.Value).ToArray();
        await Assert.That(bars).IsNotEquivalentTo(previousBars);
        await Assert.That(chart.ChartContent!.Bars.Select(static bar => bar.Value)).IsEquivalentTo(bars, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Open_ValueSummaryPage_ShowsEachSummaryAndTable(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();

        // Act
        var page = await gallery.OpenAsync<ValueSummaryPage>();
        await GalleryWindow.WaitAsync(() => page.GetVisualDescendants().OfType<ComparedCell>().Any(static cell => cell.Value is not null), cancellationToken);

        // Assert
        var rows = page.GetVisualDescendants().OfType<ValueSummaryView>().Select(static view => (ComparedRow)view.DataContext!).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(rows).Contains(static row => row.Shares.Count > 0);
            await Assert.That(rows).Contains(static row => row.Range is not null);
            await Assert.That(rows).Contains(static row => row.Range is null && row.Summary.Length > 0);
        }
    }

    [Test]
    [Arguments(nameof(ChartCardPage), "Function")]
    [Arguments(nameof(ValueSummaryPage), "Exterior (24)")]
    public async Task States_PointerOver_ChangesColorOfText(string pageName, string text)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync(gallery.Menu.MenuItems.SelectMany(static item => item.Children).Single(item => item.PageType?.Name == pageName));

        // Act
        page.GetVisualDescendants().OfType<TabControl>().First().SelectedIndex = 1;
        GalleryWindow.Settle();

        // Assert
        var matrix = page.GetVisualDescendants().OfType<StateMatrix>().Single();
        var brushes = matrix.States.Select(state => matrix.FindCellControl(matrix.Rows[0], state)!.GetVisualDescendants().OfType<TextBlock>().Single(block => block.IsEffectivelyVisible && block.Text == text).Foreground);
        await Assert.That(brushes).HasDistinctItems();
    }

    [Test]
    public async Task Evaluate_SampleMethod_ShowsResult(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<MemberEvaluationPage>();
        var viewModel = (MemberEvaluationPageViewModel)page.DataContext!;
        await GalleryWindow.WaitAsync(() => viewModel.Member is { HasArguments: true }, cancellationToken);
        var arguments = viewModel.Member!.Call!.Arguments;
        arguments[0].Text = "Wall";
        arguments[1].Text = "3";

        // Act
        await viewModel.Member.Call.EvaluateCommand.ExecuteAsync(null);
        GalleryWindow.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(viewModel.Member.Name).IsEqualTo("Repeat(string, int, bool)");
            await Assert.That(page.GetVisualDescendants().OfType<TextBlock>()).Contains(static text => text.Text is "WallWallWall");
            await Assert.That(viewModel.Members).Contains(static member => member.Call!.Arguments.Any(static argument => !argument.IsSupported)).And.Contains(static member => member.Call!.Arguments.Count == 0);
        }
    }

    [Test]
    public async Task SearchText_NameOfCategory_FiltersTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var viewModel = (TreeSearchPageViewModel)(await gallery.OpenAsync<TreeSearchPage>()).DataContext!;
        await GalleryWindow.WaitAsync(() => viewModel.Explorer is { HasDocument: true }, cancellationToken);

        // Act
        viewModel.Explorer!.SearchText = "Name without a match";
        await GalleryWindow.WaitAsync(() => viewModel.Explorer.HasNoMatches, cancellationToken);

        // Assert
        await Assert.That(viewModel.Explorer.HasRows).IsFalse();
    }
}
