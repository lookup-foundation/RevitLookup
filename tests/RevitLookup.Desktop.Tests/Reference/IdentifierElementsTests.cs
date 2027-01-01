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
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Reference.Elements;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Documents;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Reference;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class IdentifierElementsTests
{
    [Test]
    public async Task Show_Category_OpensItsElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Doors");
        await window.WaitForElementsAsync(cancellationToken);
        var button = FindButton(window)!;

        // Act
        button.Command!.Execute(null);
        await window.WaitAsync(() => window.ViewModel.Section is Section.Model && window.Explorer.SelectedObjects.Count > 0, cancellationToken);

        // Assert
        var doors = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors");
        await Assert.That(button.Content).IsEqualTo($"Show {doors.Count:N0} Elements in the Model");
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(doors.Select(static door => (long?)door.Id));
    }

    [Test]
    public async Task Show_Parameter_OpensElementsThatHaveIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        await window.OpenMembersAsync("BuiltInParameter.WALL_USER_HEIGHT_PARAM", cancellationToken);
        await window.WaitForElementsAsync(cancellationToken);

        // Act
        var button = FindButton(window)!;
        button.Command!.Execute(null);
        await window.WaitAsync(() => window.ViewModel.Section is Section.Model && window.Explorer.SelectedObjects.Count > 0, cancellationToken);
        var types = window.Explorer.SelectedObjects.Select(static element => element.Type).Distinct().ToArray();
        window.Open(Section.Reference);

        // Assert
        await Assert.That(types).IsEquivalentTo(["Autodesk.Revit.DB.Wall"]);
        await Assert.That(window.Reference.OpenIdentifier!.Name).IsEqualTo("WALL_USER_HEIGHT_PARAM").Because("the section preserves the open identifier");
    }

    [Test]
    [Arguments("SpecTypeId.Boolean.YesNo")]
    [Arguments("BuiltInParameter.INVALID")]
    public async Task Count_IdentifierWithoutElements_HidesButton(string code, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Reference.SelectedRow = window.GetIdentifier(code);
        await window.WaitForElementsAsync(cancellationToken);

        // Assert
        await Assert.That(FindButton(window)).IsNull();
        await Assert.That(window.FindVisible<Button>().Any(static button => button.Content is "Open Members")).IsTrue();
    }

    [Test]
    public async Task Count_BlockedRevit_ShowsPlaceAndPermitsSelection(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var opening = window.OpenReferenceAsync(cancellationToken);
        await window.WaitAsync(() =>
        {
            timeProvider.Advance(DetailsViewModel.RequestDelay);

            return opening.IsCompleted;
        }, cancellationToken);
        await opening;
        window.Reference.SearchText = "OST_Walls, OST_Doors";
        ConnectedDesktop.Settle();
        var requestCount = desktop.Requests!.Count("search/find");
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.ClickTableRow("OST_Walls");
        window.ClickTableRow("OST_Doors");
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitAsync(() => desktop.Requests.Count("search/find") > requestCount, cancellationToken);
        var skeletonCount = window.FindVisible<ElementsView>().Single().FindVisible<Skeleton>().Count();
        var selectedName = window.Reference.SelectedRow!.Name;
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitForElementsAsync(cancellationToken);

        // Assert
        await Assert.That(skeletonCount).IsEqualTo(1);
        await Assert.That(selectedName).IsEqualTo("OST_Doors");
        await Assert.That(window.Reference.Elements.Count).IsEqualTo(desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Count);
        await Assert.That(desktop.Requests.Count("search/find")).IsEqualTo(requestCount + 1).Because("the selection of another row cancels the reading of the previous number");
    }

    [Test]
    public async Task Count_SameIdentifierAgain_RequiresNoRequestUntilRefresh(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Walls");
        await window.WaitForElementsAsync(cancellationToken);
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Doors");
        await window.WaitForElementsAsync(cancellationToken);
        var requestCount = desktop.Requests!.Count("search/find");

        // Act
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Walls");
        var knownCount = window.Reference.Elements.Count;
        await window.WaitForElementsAsync(cancellationToken);
        var requestCountOfKnownNumber = desktop.Requests.Count("search/find");
        window.Table.Focus();
        window.Press(PhysicalKey.F5);
        await window.WaitForElementsAsync(cancellationToken);

        // Assert
        await Assert.That(knownCount).IsNotNull();
        await Assert.That(requestCountOfKnownNumber).IsEqualTo(requestCount);
        await Assert.That(desktop.Requests.Count("search/find")).IsEqualTo(requestCount + 1);
    }

    [Test]
    public async Task Count_HiddenDetails_SendsNoRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Press(PhysicalKey.F4);
        var requestCount = desktop.Requests!.Count("search/find");

        // Act
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Walls");
        ConnectedDesktop.Settle();
        var isCountingWhileHidden = window.Reference.Elements.IsCounting;
        window.Press(PhysicalKey.F4);
        await window.WaitForElementsAsync(cancellationToken);

        // Assert
        await Assert.That(isCountingWhileHidden).IsFalse();
        await Assert.That(desktop.Requests.Count("search/find")).IsEqualTo(requestCount + 1);
        await Assert.That(FindButton(window)).IsNotNull();
    }

    [Test]
    public async Task Show_ClosedDocument_StatesReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Walls");
        await window.WaitForElementsAsync(cancellationToken);
        var button = FindButton(window)!;
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);

        // Act
        button.Command!.Execute(null);
        await window.WaitAsync(() => window.Reference.Elements.ErrorMessage is not null, cancellationToken);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Reference);
        await Assert.That(window.Reference.Elements.ErrorMessage).IsEqualTo("Open a project or a family in Revit and try again");
        await Assert.That(window.FindVisible<InfoBar>()).HasSingleItem();
    }

    [Test]
    public async Task Press_EscapeDuringShow_PreservesSection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Walls");
        await window.WaitForElementsAsync(cancellationToken);
        var objectCount = desktop.GetService<OpenObjects>().Count;
        desktop.Addin.Revit.IsDialogOpen = true;
        FindButton(window)!.Command!.Execute(null);

        // Act
        window.Press(PhysicalKey.Escape);
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => !window.Reference.Elements.ShowCommand.IsRunning, cancellationToken);
        window.Press(PhysicalKey.F5);
        await window.WaitForElementsAsync(cancellationToken);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Reference);
        await Assert.That(desktop.GetService<OpenObjects>().Count).IsEqualTo(objectCount);
        await Assert.That(window.Reference.Elements.ErrorMessage).IsNull();
    }

    [Test]
    public async Task Details_DocumentOpensAndCloses_FollowDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!));
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Doors");

        // Act
        var before = FindButton(window);
        desktop.Addin.Revit.OpenDocument(ModelSize.Medium);
        await window.WaitAsync(() => FindButton(window) is not null, cancellationToken);
        var content = FindButton(window)!.Content;
        var doorCount = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Count;
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        await window.WaitAsync(() => FindButton(window) is null, cancellationToken);

        // Assert
        await Assert.That(before).IsNull();
        await Assert.That(content).IsEqualTo($"Show {doorCount:N0} Elements in the Model");
    }

    private static Button? FindButton(MainWindow window)
    {
        return window.FindVisible<ElementsView>().SelectMany(static view => view.FindVisible<Button>()).SingleOrDefault();
    }
}
