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

using Autodesk.Revit.DB;
using Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Registries;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DetailsCommandTests
{
    [Test]
    public async Task RunAction_ReleasedObject_ShowsSameMessageAsList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, targetedAction) = await OpenRuleAsync(desktop, cancellationToken);
        await desktop.GetService<IInspection>().ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [targetedAction.ObjectId] }, cancellationToken);

        // Act
        window.Click(window.Details.FindVisible<Button>().Single(static button => button.Content is "Check the Model"));
        await window.WaitAsync(() => window.Details.FindVisible<InfoBar>().Any(), cancellationToken);
        await window.Inspector.RunActionCommand.ExecuteAsync(targetedAction);

        // Assert
        var message = window.Details.FindVisible<InfoBar>().Single().Message;
        await Assert.That(message).IsEqualTo("\"Check the Model\" is not available. Select the object again.");
        await Assert.That(message).IsEqualTo(window.Inspector.Runner.ErrorMessage);
    }

    [Test]
    public async Task RunAction_OtherObjectBeforeFailure_ShowsNoMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, targetedAction) = await OpenRuleAsync(desktop, cancellationToken);
        var details = window.Inspector.Details;
        await desktop.GetService<IInspection>().ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [targetedAction.ObjectId] }, cancellationToken);

        // Act
        var running = details.RunActionCommand.ExecuteAsync(targetedAction.Action);
        window.Inspector.Open([]);
        await running;

        // Assert
        await Assert.That(details.Runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task RunAction_ClosedConnection_ShowsNoMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, targetedAction) = await OpenRuleAsync(desktop, cancellationToken);
        var details = window.Inspector.Details;

        // Act
        desktop.CloseRevit();
        await details.RunActionCommand.ExecuteAsync(targetedAction.Action);

        // Assert
        await Assert.That(details.Runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task Click_LayerWithDeletedMaterial_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0].Object, cancellationToken);
        var layerButton = window.Details.FindVisible<Button>().First(static button => button.DataContext is LayerItem);
        var document = desktop.Addin.Revit.Session.ActiveDocument!;
        ModelCommands.Delete(desktop.Addin.Revit, [document.FindMaterial(((LayerItem)layerButton.DataContext!).Material)!]);

        // Act
        window.Click(layerButton);
        await window.WaitAsync(() => window.Details.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        await Assert.That(window.Details.FindVisible<InfoBar>().Single().Message).IsEqualTo("Select the object again.");
    }

    private static async Task<(LookupWindow Window, TargetedAction Action)> OpenRuleAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var rule = SamplePerformanceRules.All.Single(static rule => rule.Name == "Overlapping walls");
        var window = await OpenAsync(desktop, new PerformanceAdviserRuleId(rule.Guid), cancellationToken);
        var content = window.Inspector.Details.Content!;

        return (window, new TargetedAction(content.ObjectId!, content.Actions.Single()));
    }

    private static async Task<LookupWindow> OpenAsync(ConnectedDesktop desktop, object item, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, item);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        return window;
    }
}
