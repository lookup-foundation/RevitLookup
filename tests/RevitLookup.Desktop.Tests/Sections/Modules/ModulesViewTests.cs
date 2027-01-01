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
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Hosting;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.Modules;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections.Modules;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ModulesViewTests
{
    [Test]
    public async Task Search_NameWithTwoVersions_ShowsBothRowsWithLoadContexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Press(PhysicalKey.F, RawInputModifiers.Control);

        // Act
        window.KeyTextInput("newtonsoft");
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(ReadRows(window).Select(static row => (row.Module.Version, row.Module.LoadContext))).IsEquivalentTo(
        [
            ("13.0.0.0", "Default"),
            ("13.0.0.0", "Dynamo"),
            ("13.0.0.0", "Office Tools"),
            ("12.0.0.0", "Batch Print")
        ]);

        await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
    }

    [Test]
    public async Task Search_UnknownName_ShowsEmptyStateThatClearsSearch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        var count = viewModel.Rows.Count;

        // Act
        viewModel.SearchText = "missing assembly";
        ConnectedDesktop.RunJobs();
        var emptyState = window.FindVisible<EmptyState>().Single();
        window.FindVisible<Button>().Single(static button => button.Content is "Clear Search").Command!.Execute(null);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(emptyState.Header).IsEqualTo("No modules found");
        await Assert.That(viewModel.Rows.Count).IsEqualTo(count);
        await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
    }

    [Test]
    public async Task Section_ErrorOfAddin_ShowsReasonUntilNextAttempt(CancellationToken cancellationToken)
    {
        // Arrange
        FailingModules? modules = null;
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Contracts = desktop.Contracts with { Modules = modules = new FailingModules(desktop.Contracts.Modules!) });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Modules);

        // Act
        await window.WaitAsync(() => window.FindVisible<InfoBar>().Any(), cancellationToken);
        var message = window.FindVisible<InfoBar>().Single();
        var texts = (message.Title, message.Message);
        modules!.IsFailing = false;
        window.Click(message.FindVisible<Button>().Single());
        await window.WaitAsync(() => window.FindVisible<DataGridRow>().Any(), cancellationToken);

        // Assert
        await Assert.That(texts).IsEqualTo(("Reading the modules failed", FailingModules.Message));
        await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
    }

    [Test]
    public async Task Filter_LoadContext_ShowsOnlyItsModules(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        var filter = viewModel.LoadContextFilters.Single(static filter => filter.LoadContext == "Dynamo");

        // Act
        window.FindVisible<ComboBox>().Single().SelectedItem = filter;
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(viewModel.Rows.Select(static row => row.Module.LoadContext).Distinct()).IsEquivalentTo(["Dynamo"]);
        await Assert.That(viewModel.Rows.Count).IsEqualTo(filter.Count);
        await Assert.That(viewModel.LoadContextFilters[0].Count).IsEqualTo(viewModel.LoadContextFilters.Skip(1).Sum(static context => context.Count));
    }

    [Test]
    public async Task Details_ModuleWithCopies_OpensHiddenCopy(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        viewModel.SearchText = "Newtonsoft";
        viewModel.SelectedFilter = viewModel.LoadContextFilters.Single(static filter => filter.LoadContext == "Dynamo");
        ConnectedDesktop.RunJobs();
        var texts = window.FindVisible<TextBlock>().Select(static text => DetailsConverters.RemoveLineBreaks(text.VisibleText ?? string.Empty)).ToArray();
        var copy = window.FindVisible<Button>().Single(static button => button.DataContext is ModuleRow { Module.LoadContext: "Batch Print" });

        // Act
        copy.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(texts).Contains("In other load contexts").And.Contains("Newtonsoft.Json, Version=13.0.0.0, Culture=neutral, PublicKeyToken=30ad4fe6b2a6aeed");
        await Assert.That(viewModel.SelectedRow!.Module.LoadContext).IsEqualTo("Batch Print");
        await Assert.That(window.FindVisible<DataGridRow>().Select(static row => row.DataContext)).Contains(viewModel.SelectedRow);
    }

    [Test]
    public async Task Sorting_VersionHeader_ComparesNumbers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var table = window.FindVisible<DataGrid>().Single();

        // Act
        table.Columns.Single(static column => column.Header is "Version").Sort(ListSortDirection.Ascending);
        ConnectedDesktop.RunJobs();

        // Assert
        var versions = ReadRows(window).Select(static row => Version.Parse(row.Module.Version)).ToArray();
        await Assert.That(versions).IsInOrder();
        await Assert.That(versions.Distinct().Count()).IsGreaterThan(1);
    }

    [Test]
    public async Task Sorting_PathHeader_SortsModules(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var header = window.FindVisible<DataGridColumnHeader>().Single(static header => header.Content is "Path");

        // Act
        window.Click(header);
        ConnectedDesktop.RunJobs();

        // Assert
        var rows = ReadRows(window).ToArray();
        await Assert.That(rows).IsEquivalentTo(rows.Order(Comparer<ModuleRow>.Create(ModuleRow.PathComparer.Compare)), CollectionOrdering.Matching);
        await Assert.That(rows.Select(static row => row.Module.Path).Distinct().Count()).IsGreaterThan(1);
    }

    [Test]
    public async Task OpenNewWindow_SearchAndSelection_ShowsSameModules(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        viewModel.SearchText = "Newtonsoft";
        viewModel.SelectedRow = viewModel.Rows[2];
        window.FindVisible<DataGrid>().Single().Focus();

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        await Polling.WaitUntilAsync(() => desktop.Windows is [_, { IsVisible: true }], cancellationToken);
        ConnectedDesktop.RunJobs();
        var secondViewModel = GetViewModel(desktop.Windows[1]);

        // Assert
        await Assert.That(secondViewModel.Rows).IsEquivalentTo(viewModel.Rows);
        await Assert.That(secondViewModel.SelectedRow).IsEqualTo(viewModel.SelectedRow);
    }

    [Test]
    [Arguments(2024, "Domain", false)]
    [Arguments(2025, "Load context", true)]
    public async Task Section_RevitVersion_NamesPlaceOfModules(int revitVersion, string header, bool hasFilter, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, revitVersion);

        // Act
        var window = await OpenSectionAsync(desktop, cancellationToken);

        // Assert
        await Assert.That(window.FindVisible<TextBlock>().Count(text => text.Text == header)).IsEqualTo(2);
        await Assert.That(window.FindVisible<ComboBox>().Any()).IsEqualTo(hasFilter);
    }

    [Test]
    public async Task Menu_SelectedRows_CopiesNamesInOrderOfLoading(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var table = window.FindVisible<DataGrid>().Single();
        var rows = GetViewModel(window).Rows;
        table.SelectedItems.Clear();
        table.SelectedItems.Add(rows[2]);
        table.SelectedItems.Add(rows[1]);

        // Act
        table.ContextMenu!.Items.OfType<MenuItem>().Single(static item => item.Header is "Copy Name").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo($"{rows[1].Module.Name}{Environment.NewLine}{rows[2].Module.Name}");
    }

    [Test]
    public async Task Refresh_ClosedConnection_ShowsNoRows(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var lifetime = desktop.GetService<IHostApplicationLifetime>();
        var viewModel = desktop.GetService<ModulesViewModel>();
        desktop.CloseRevit();
        await Polling.WaitUntilAsync(() => lifetime.ApplicationStopping.IsCancellationRequested, cancellationToken);

        // Act
        await viewModel.RefreshCommand.ExecuteAsync(null);

        // Assert
        await Assert.That(viewModel.Rows).IsEmpty();
    }

    private static async Task<LookupWindow> OpenSectionAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(1200, 800);
        window.Open(Section.Modules);
        await Polling.WaitUntilAsync(() => window.FindVisible<DataGridRow>().Any(), cancellationToken);

        return window;
    }

    private static ModulesViewModel GetViewModel(LookupWindow window)
    {
        return (ModulesViewModel)window.FindVisible<ModulesView>().Single().DataContext!;
    }

    private static IEnumerable<ModuleRow> ReadRows(LookupWindow window)
    {
        return window.FindVisible<DataGridRow>().OrderBy(static row => row.Index).Select(static row => (ModuleRow)row.DataContext!);
    }
}
