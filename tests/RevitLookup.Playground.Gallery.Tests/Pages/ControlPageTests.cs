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
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Inspection;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.About.Releases;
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
            await Assert.That(viewModel.Shape!.Options.Kind).IsEqualTo(kind);
        }

        await Assert.That(GeometryPreviewPageViewModel.Kinds).IsEquivalentTo(gallery.Services.GetRequiredService<EmulatedDesktop>().Services.GetRequiredService<GeometryOptions>().Shapes.Select(shape => shape.Kind));
    }

    [Test]
    public async Task Construction_EachConstruction_ShowsRowForEachLayer(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<CompoundStructurePage>();
        var viewModel = (CompoundStructurePageViewModel)page.DataContext!;

        foreach (var construction in CompoundStructurePageViewModel.Constructions.Reverse())
        {
            var previousPicture = viewModel.Picture;

            // Act
            viewModel.Construction = construction;
            await GalleryWindow.WaitAsync(() => viewModel.Picture != previousPicture, cancellationToken);

            // Assert
            await Assert.That(page.GetVisualDescendants().OfType<Button>().Count(static button => button.DataContext is LayerItem)).IsEqualTo(WallStructure.GetLayers(construction).Count).Because(construction);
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

        // Act
        viewModel.EditCommand.Execute(null);
        var editor = viewModel.Editor!;
        editor.Text = "Core Centerline";
        await editor.CommitAsync().WaitAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(viewModel.Value).IsEqualTo(expectedValue);
            await Assert.That(viewModel.PreviousValue).IsEqualTo(expectedPreviousValue);
            await Assert.That(editor.HasErrors).IsEqualTo(resultName is nameof(WriteResult.Rejected));
        }
    }

    [Test]
    public async Task Release_EachRelease_ShowsItsNotes()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<ReleaseNotesPage>();
        var viewModel = (ReleaseNotesPageViewModel)page.DataContext!;

        foreach (var release in ReleaseNotesPageViewModel.Releases)
        {
            // Act
            viewModel.Release = release;
            GalleryWindow.Settle();

            // Assert
            await Assert.That(((Release)page.GetVisualDescendants().OfType<ReleaseNotesView>().Single().DataContext!).Notes).IsEqualTo(release.Body);
        }
    }

    [Test]
    [Arguments("Bars", false, false, 4)]
    [Arguments("Ranges of numbers", true, false, 7)]
    [Arguments("Directions", true, true, 8)]
    [Arguments("Long names", false, false, 4)]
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
    public async Task HeaderChart_MemberWithNewValues_ShowsNewValues()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<ChartCardPage>();
        var viewModel = (ChartCardPageViewModel)page.DataContext!;
        var member = viewModel.Card!.Member!;
        viewModel.Form = ChartCardPageViewModel.Forms.Single(static form => form.Name is "Ranges of numbers");
        var numbers = viewModel.Card.Member!.Values;
        viewModel.Form = ChartCardPageViewModel.Forms[0];

        // Act
        member.Show(numbers);

        // Assert
        var chart = page.GetVisualDescendants().OfType<DistributionChart>().Last();
        await Assert.That(chart.ChartContent!.Bars.Select(static bar => bar.Value)).IsEquivalentTo(member.HeaderChart!.Bars.Select(static bar => bar.Value), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Open_ValueSummaryPage_ShowsValuesAndTable(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();

        // Act
        var page = await gallery.OpenAsync<ValueSummaryPage>();
        var viewModel = (ValueSummaryPageViewModel)page.DataContext!;
        await GalleryWindow.WaitAsync(() => viewModel.Members.Count > 0 && page.GetVisualDescendants().OfType<ComparedCell>().Any(static cell => cell.Value is not null), cancellationToken);

        // Assert
        var views = page.GetVisualDescendants().OfType<ValueSummaryView>().ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(views.Any(static view => view.DataContext is ComparedRow { Shares.Count: > 0 })).IsTrue();
            await Assert.That(views.Length).IsLessThan(viewModel.Members.Count).Because("each update of the comparison creates the visible rows again");
        }
    }

    [Test]
    public async Task Type_EachClass_SelectsMemberWithMostParameters(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var viewModel = (MemberCallPageViewModel)(await gallery.OpenAsync<MemberCallPage>()).DataContext!;

        foreach (var type in viewModel.Types.Reverse())
        {
            var previousMembers = viewModel.Members;

            // Act
            viewModel.Type = type;
            await GalleryWindow.WaitAsync(() => viewModel.Member is { HasArguments: true } member && !previousMembers.Contains(member), cancellationToken);

            // Assert
            await Assert.That(viewModel.Member!.Call!.Arguments.Count).IsEqualTo(viewModel.Members.Max(static member => member.Call!.Arguments.Count));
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
