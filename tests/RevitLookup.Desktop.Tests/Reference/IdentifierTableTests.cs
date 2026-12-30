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
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Reference;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Menus;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Reference;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class IdentifierTableTests
{
    [Test]
    public async Task Search_LabelMark_FindsAllModelMark(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Press(PhysicalKey.F, RawInputModifiers.Control);

        // Act
        window.KeyTextInput("Mark");
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Reference.Rows.Where(static row => row.Label == "Mark").Select(static row => row.Code)).Contains("BuiltInParameter.ALL_MODEL_MARK").And.Contains("BuiltInParameter.DOOR_NUMBER");
        await Assert.That(window.TableNames).Contains("ALL_MODEL_MARK");
    }

    [Test]
    [Arguments("ALL_MODEL_MARK, OST_Walls", "ALL_MODEL_MARK", "OST_Walls")]
    [Arguments("-1001203", "DOOR_NUMBER", "ALL_MODEL_MARK")]
    [Arguments("builtincategory.ost_walls", "OST_Walls", "OST_WallsAnalyticalGeometry")]
    public async Task Search_NameOrValueOrCode_FindsIdentifiers(string text, string firstName, string secondName, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Reference.SearchText = text;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.TableNames).Contains(firstName).And.Contains(secondName);
    }

    [Test]
    public async Task Search_UnknownText_ShowsEmptyStateThatClearsSearch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Reference.SearchText = "missing identifier";
        ConnectedDesktop.Settle();
        var emptyState = window.FindVisible<EmptyState>().Single();
        window.FindVisible<Button>().Single(static button => button.Content is "Clear Search").Command!.Execute(null);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(emptyState.Header).IsEqualTo("No identifiers found");
        await Assert.That(window.Reference.CountText).IsEqualTo("9,910 identifiers");
        await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
    }

    [Test]
    public async Task Open_BlockedRevit_ShowsNamesBeforeLabels(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(1200, 800);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Open(Section.Reference);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Reference is { Rows.Count: > 0, IsWaiting: true }, cancellationToken);
        window.Reference.SearchText = "ALL_MODEL_MARK, YesNo, Mark";
        ConnectedDesktop.Settle();
        var names = window.TableNames;
        var skeletonCount = window.FindTableRow("ALL_MODEL_MARK").FindVisible<Skeleton>().Count();
        var textsUnderBars = window.FindTextsUnderBars();
        var titles = window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title).ToArray();

        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => window.Reference.Rows.All(static row => row.IsRead), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(names).Contains("ALL_MODEL_MARK").And.DoesNotContain("DOOR_NUMBER").Because("only the label of the door number contains the text");
            await Assert.That(skeletonCount).IsEqualTo(1);
            await Assert.That(textsUnderBars).IsEmpty();
            await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
            await Assert.That(window.TableNames).Contains("DOOR_NUMBER").Because("the search finds the labels after their reading");
            await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
            await Assert.That(window.Table.FindVisible<Skeleton>()).IsEmpty();
        }
    }

    [Test]
    public async Task Details_RefusedLabel_ShowsOtherLabels(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Reference.SearchText = "BuiltInParameter.INVALID";
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Reference.Values.Select(static namedValue => (namedValue.Name, namedValue.Text))).IsEquivalentTo(new (string, string?)[] { ("Label", "No label"), ("Value", "-1"), ("Code", "BuiltInParameter.INVALID") }, CollectionOrdering.Matching);
        await Assert.That(window.GetIdentifier("BuiltInParameter.ALL_MODEL_MARK").Label).IsEqualTo("Mark");
        await Assert.That(window.Reference.ErrorMessage).IsNull();
    }

    [Test]
    public async Task Sort_Values_ComparesNumbersBeforeTexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Reference.SearchText = "ALL_MODEL_MARK, INVALID, OST_Walls, YesNo";
        ConnectedDesktop.Settle();

        // Act
        window.Table.Columns[^1].Sort(ListSortDirection.Ascending);
        ConnectedDesktop.Settle();

        // Assert
        var values = window.TableNames.Select(name => window.Reference.Rows.First(row => row.Name == name).Value!).ToArray();
        var numberCount = values.TakeWhile(static value => long.TryParse(value, CultureInfo.InvariantCulture, out _)).Count();
        await Assert.That(values.Take(numberCount).Select(static value => long.Parse(value, CultureInfo.InvariantCulture))).IsInOrder();
        await Assert.That(values.Skip(numberCount)).IsNotEmpty().And.All(static value => value.StartsWith("autodesk.", StringComparison.Ordinal));
    }

    [Test]
    public async Task Sort_EachColumn_RemainsAfterSearchAndAnotherClass(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        var rows = window.Reference.Rows;

        foreach (var column in window.Table.Columns)
        {
            // Act
            window.Reference.SearchText = string.Empty;
            column.Sort(ListSortDirection.Descending);
            window.Reference.SearchText = "wall";
            ConnectedDesktop.Settle();

            // Assert
            var expectedNames = rows.Where(static row => $"{row.Name} {row.Label} {row.Value}".Contains("wall", StringComparison.OrdinalIgnoreCase)).OrderDescending(Comparer<IdentifierRow>.Create(column.CustomSortComparer.Compare)).Select(static row => row.Name);
            await Assert.That(window.TableNames).IsEquivalentTo(expectedNames, CollectionOrdering.Matching).Because($"the column is {column.Header}");
        }

        window.ClickNode("BuiltInCategory");
        await Assert.That(window.Table.Columns.Where(static column => column.IsVisible).Select(static column => (string)column.Header)).IsEquivalentTo(["Name", "Label", "Value"]);
        await Assert.That(window.TableNames.Select(name => long.Parse(window.GetIdentifier($"BuiltInCategory.{name}").Value!, CultureInfo.InvariantCulture))).IsInDescendingOrder();
    }

    [Test]
    public async Task Menu_TwoRows_CopiesTextsInOrderOfTable(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Reference.SearchText = "-1001203";
        ConnectedDesktop.Settle();
        window.ClickTableRow("ALL_MODEL_MARK");
        window.ClickTableRow("DOOR_NUMBER", RawInputModifiers.Control);

        // Act
        await window.OpenMenuAsync(window.FindTableRow("ALL_MODEL_MARK"), cancellationToken);
        var texts = window.MenuTexts;
        var code = await window.CopyAsync(() => window.ClickMenu("Copy C# Expressions"), cancellationToken);
        window.Table.Focus();
        var names = await window.CopyAsync(() => window.Press(PhysicalKey.C, RawInputModifiers.Control), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEquivalentTo(["Copy Names (Ctrl+C)", "Copy Labels", "Copy Values", "Copy C# Expressions"], CollectionOrdering.Matching);
            await Assert.That(code).IsEqualTo($"BuiltInParameter.DOOR_NUMBER{Environment.NewLine}BuiltInParameter.ALL_MODEL_MARK");
            await Assert.That(names).IsEqualTo($"DOOR_NUMBER{Environment.NewLine}ALL_MODEL_MARK");
        }
    }

    [Test]
    public async Task Menu_RowWithoutLabel_ContainsOnlyItsTexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindTableRow("INVALID"), cancellationToken);

        // Assert
        await Assert.That(window.MenuTexts).IsEquivalentTo(["Open Members (Enter)", "", "Copy Name (Ctrl+C)", "Copy Value", "Copy C# Expression", "", "External Documentation (F1)"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("BuiltInParameter.ALL_MODEL_MARK", "https://www.revitapidocs.com/2027/")]
    [Arguments("SpecTypeId.Boolean.YesNo", "https://www.revitapidocs.com/2027/")]
    public async Task FindDocumentation_Identifier_ReturnsPageOfClass(string code, string expectedStart, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        var pageOfTree = window.Reference.FindDocumentation(SectionPart.LeftPane);

        // Act
        window.Reference.SelectedRow = window.GetIdentifier(code);
        var page = window.Reference.FindDocumentation(SectionPart.Content);
        window.ClickNode(code.Split('.')[0]);

        // Assert
        await Assert.That(page!.AbsoluteUri).StartsWith(expectedStart);
        await Assert.That(pageOfTree).IsNull().Because("the row All identifiers has several classes");
        await Assert.That(window.Reference.FindDocumentation(SectionPart.LeftPane)).IsEqualTo(page);
    }

    [Test]
    public async Task OpenNewWindow_SearchAndSelection_ShowsSameIdentifiers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.ClickNode("BuiltInCategory");
        window.Reference.SearchText = "wall";
        window.Reference.SelectedRow = window.Reference.Rows[2];
        window.Table.Focus();

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        await window.WaitAsync(() => desktop.Windows is [_, { IsVisible: true }], cancellationToken);
        var newWindow = desktop.Windows[1];

        // Assert
        await Assert.That(newWindow.TableNames).IsEquivalentTo(window.TableNames, CollectionOrdering.Matching);
        await Assert.That(newWindow.Reference.SelectedRow).IsEqualTo(window.Reference.SelectedRow);
        await Assert.That(newWindow.Reference.Tree.Tree.SelectedNode!.Name).IsEqualTo("BuiltInCategory");
        await Assert.That(desktop.Requests!.Count("tools/getIdentifiers")).IsEqualTo(1).Because("all windows share the identifiers");
    }

    [Test]
    [Arguments(800, false)]
    [Arguments(900, false)]
    [Arguments(1200, true)]
    public async Task Table_Width_FitsHeadersAndNumbers(int width, bool isRightPaneVisible, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Resize(width, 800);
        window.Table.Columns[^1].Sort(ListSortDirection.Descending);
        window.Reference.SearchText = "-1001203";
        ConnectedDesktop.Settle();
        var headers = window.FindVisible<DataGridColumnHeader>().SelectMany(static header => header.FindVisible<TextBlock>());
        var values = window.FindVisible<DataGridRow>().SelectMany(static row => row.FindVisible<TextBlock>()).Where(static text => text.Text == "-1001203");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Layout.IsRightPaneVisible).IsEqualTo(isRightPaneVisible);
            await Assert.That(headers.Concat(values).Where(static text => text.TextLayout.TextLines.Any(static line => line.HasCollapsed)).Select(static text => text.Text)).IsEmpty();
            await Assert.That(window.FindVisible<ScrollBar>().Where(static scrollBar => scrollBar.Orientation is Orientation.Horizontal)).IsEmpty();
        }
    }

    [Test]
    [Arguments("DisciplineTypeId")]
    [Arguments("SymbolTypeId")]
    [Arguments("BuiltInCategory")]
    public async Task Table_WideWindow_ShowsCompleteTexts(string className, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Resize(width: 1920, height: 800);
        window.ClickNode(className);

        // Assert
        var trimmedTexts = window.FindVisible<DataGridRow>().SelectMany(static row => row.FindVisible<TextBlock>()).Where(static text => text.TextLayout.TextLines.Any(static line => line.HasCollapsed)).Select(static text => text.Text);

        await Assert.That(window.FindVisible<DataGridRow>()).IsNotEmpty();
        await Assert.That(trimmedTexts).IsEmpty();
    }

    [Test]
    public async Task ClickNode_NumbersAndTypeIds_PreservesChosenWidths(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Resize(width: 1600, height: 800);
        window.ClickNode("DisciplineTypeId");
        var column = window.Table.Columns[^1];
        var typeIdWidth = column.ActualWidth;

        // Act
        window.ClickNode("BuiltInCategory");
        var numberWidth = column.ActualWidth;
        column.Width = new DataGridLength(120);
        window.ClickNode("SpecTypeId");
        var nextTypeIdWidth = column.ActualWidth;
        window.ClickNode("BuiltInParameter");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(numberWidth).IsLessThan(typeIdWidth);
            await Assert.That(nextTypeIdWidth).IsEqualTo(typeIdWidth);
            await Assert.That(column.ActualWidth).IsEqualTo(120);
            await Assert.That(window.Table.Columns.Where(static tableColumn => tableColumn.IsVisible).Sum(static tableColumn => tableColumn.ActualWidth)).IsEqualTo(window.Table.Bounds.Width);
        }
    }

    [Test]
    public async Task Table_NarrowWindow_HasTipsForTrimmedTexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Resize(width: 800, height: 560);

        // Assert
        var trimmedTexts = window.FindVisible<DataGridRow>().SelectMany(static row => row.FindVisible<TextBlock>()).Where(static text => text.TextLayout.TextLines.Any(static line => line.HasCollapsed)).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(trimmedTexts).IsNotEmpty();
            await Assert.That(trimmedTexts.Where(static text => ToolTip.GetTip(text) as string != text.Text).Select(static text => text.Text)).IsEmpty();
        }
    }

    [Test]
    [Arguments(WindowTheme.Light)]
    [Arguments(WindowTheme.Dark)]
    public async Task Section_Theme_HasReadableTexts(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(current => current with { Theme = theme });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        var tableTexts = TextContrast.Measure(window);
        await window.OpenMembersAsync("BuiltInCategory.OST_Walls", cancellationToken);
        var memberTexts = TextContrast.Measure(window);

        // Assert
        await Assert.That(tableTexts.Concat(memberTexts).Where(static text => text.Ratio < (text.IsIcon ? 3 : 4.5))).IsEmpty();
    }

    [Test]
    public async Task Load_ClosedConnection_ShowsNoError(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var lifetime = desktop.GetService<IHostApplicationLifetime>();
        var catalog = desktop.GetService<IdentifierCatalog>();
        desktop.CloseRevit();
        await ConnectedDesktop.WaitAsync(() => lifetime.ApplicationStopping.IsCancellationRequested, cancellationToken);

        // Act
        await catalog.LoadAsync();

        // Assert
        await Assert.That(catalog.Classes).IsEmpty();
        await Assert.That(catalog.ErrorMessage).IsNull();
    }
}
