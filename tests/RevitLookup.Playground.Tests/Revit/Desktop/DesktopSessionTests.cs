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

using Avalonia.Threading;
using RevitLookup.Desktop.Testing.Headless;
using RevitLookup.Playground.Revit.ControlPanel.Documents;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Testing.Timing;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Tests.Revit.Desktop;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DesktopSessionTests
{
    [Test]
    public async Task Restart_ChangeOfNextRevit_RaisesEventOnUserInterfaceThread(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = await EmulatorServices.StartAsync(cancellationToken);
        var session = emulator.Get<DesktopSession>();
        var documents = emulator.Get<DocumentsViewModel>();
        var threads = new List<bool>();
        documents.PropertyChanged += (_, _) => threads.Add(Dispatcher.UIThread.CheckAccess());

        // Act
        await session.RestartAsync(revitVersion: 2026);
        var document = await Task.Run(() => session.Addin.Revit.OpenDocument(ModelSize.Empty), cancellationToken);
        await Polling.WaitUntilAsync(() => documents.Title == document.Name, cancellationToken);

        // Assert
        await Assert.That(threads).DoesNotContain(false);
    }
}
