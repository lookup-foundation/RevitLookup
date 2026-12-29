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
using Avalonia.Input;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Menus;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Menus;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class CommandMenuTests
{
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ShowAsync_FailedDescription_OpensMenuAndThrows(bool isFailedInTime, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var description = new TaskCompletionSource<IReadOnlyList<InspectedObject>>();
        if (isFailedInTime)
        {
            description.SetException(new InvalidOperationException("The description failed."));
        }

        // Act
        var showing = CommandMenu.ShowAsync(window, new ContextRequestedEventArgs(), description.Task, static _ => [[CommandMenu.CreateItem("Refresh", gesture: null, static () => { })]]);
        await window.WaitForMenuAsync(cancellationToken);
        description.TrySetException(new InvalidOperationException("The description failed."));

        // Assert
        await Assert.That(async () => await showing.WaitAsync(cancellationToken)).Throws<InvalidOperationException>().WithMessage("The description failed.");
        await Assert.That(window.MenuTexts).IsEquivalentTo(["Refresh"]);
    }

    [Test]
    public async Task ShowAsync_FailedDescriptionOfRowsWithoutCommands_Throws(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var description = Task.FromException<IReadOnlyList<InspectedObject>>(new InvalidOperationException("The description failed."));

        // Assert
        await Assert.That(async () => await CommandMenu.ShowAsync(window, new ContextRequestedEventArgs(), description, static _ => [])).Throws<InvalidOperationException>().WithMessage("The description failed.");
    }
}
