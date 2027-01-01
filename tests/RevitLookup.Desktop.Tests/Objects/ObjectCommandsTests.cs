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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.Workspace;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Objects;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ObjectCommandsTests
{
    [Test]
    public async Task Runner_TreesAndListsOfWindow_ShowSeparateMessages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        using var scope = desktop.GetService<IServiceScopeFactory>().CreateScope();

        // Act
        WorkspaceViewModel[] workspaces = [..scope.ServiceProvider.GetServices<SectionViewModel>().OfType<WorkspaceViewModel>()];

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(workspaces.Select(static workspace => workspace.Section)).IsEquivalentTo([Section.Model, Section.Application]);
            await Assert.That(workspaces.SelectMany(static workspace => new[] { workspace.Explorer.Runner, workspace.Inspector.Runner, workspace.Inspector.Details.Runner }).Distinct()).Count().IsEqualTo(6);

            foreach (var workspace in workspaces)
            {
                await Assert.That(scope.ServiceProvider.GetRequiredKeyedService<RequestRunner>(workspace.Section)).IsSameReferenceAs(workspace.Explorer.Runner);
                await Assert.That(scope.ServiceProvider.GetRequiredKeyedService<ObjectCommands>(workspace.Section).Runner).IsSameReferenceAs(workspace.Explorer.Runner);
            }
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task RunAction_OpenDialog_ShowsWaitWhereCommandRuns(bool isTree, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var targetedAction = new TargetedAction(window.Inspector.ObjectIds.Single(), window.OpenedObject!.Actions.Single(static action => action.Id == "select"));
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        var command = isTree ? window.Explorer.RunActionCommand : window.Inspector.RunActionCommand;
        var running = command.ExecuteAsync(targetedAction);
        await desktop.ReportWaitAsync(cancellationToken);
        var isWaiting = (window.Explorer.IsWaiting, window.Inspector.IsWaiting);
        desktop.Addin.Revit.IsDialogOpen = false;
        await running;

        // Assert
        await Assert.That(isWaiting).IsEqualTo((isTree, !isTree));
        await Assert.That((window.Explorer.IsWaiting, window.Inspector.IsWaiting)).IsEqualTo((false, false));
    }
}
