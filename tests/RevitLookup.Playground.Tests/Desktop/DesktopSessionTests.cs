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

using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Desktop;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.Tests.Desktop;

internal sealed class DesktopSessionTests
{
    [Test]
    public async Task OpenWindow_FirstCommand_ConnectsWindowProcess(CancellationToken cancellationToken)
    {
        // Arrange
        await using var services = CreateServices();
        var session = services.GetRequiredService<DesktopSession>();
        var windowRequest = ObserveWindowRequest(session);

        // Act
        var isOpen = await session.OpenWindowAsync([session.Addin.Revit.Session.Document!], cancellationToken);
        var request = await windowRequest;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isOpen).IsTrue();
            await Assert.That(session.ProcessId).IsNotNull();
            await Assert.That(request.ObjectIds.Count).IsEqualTo(1);
        }
    }

    [Test]
    public async Task CrashWindow_NextCommand_StartsOtherProcess(CancellationToken cancellationToken)
    {
        // Arrange
        await using var services = CreateServices();
        var session = services.GetRequiredService<DesktopSession>();
        await session.OpenWindowAsync([], cancellationToken);
        var firstProcessId = session.ProcessId!.Value;
        using var firstProcess = Process.GetProcessById(firstProcessId);

        // Act
        await session.CrashWindowAsync(cancellationToken);
        await firstProcess.WaitForExitAsync(cancellationToken);
        var isOpen = await session.OpenWindowAsync([], cancellationToken);

        // Assert
        await Assert.That(isOpen).IsTrue();
        await Assert.That(session.ProcessId).IsNotEqualTo(firstProcessId);
    }

    [Test]
    public async Task Restart_OtherVersion_EndsWindowAndPreservesSettings(CancellationToken cancellationToken)
    {
        // Arrange
        await using var services = CreateServices();
        var session = services.GetRequiredService<DesktopSession>();
        var memberDurations = new Dictionary<string, TimeSpan> { ["Geometry"] = TimeSpan.FromMilliseconds(100) };
        session.Addin.Revit.Delay = TimeSpan.FromMilliseconds(1);
        session.Addin.Revit.MemberDurations = memberDurations;
        session.Addin.Revit.Theme = RevitTheme.Dark;
        session.Addin.Revit.ShouldRejectTransactions = true;
        await session.OpenWindowAsync([], cancellationToken);
        using var process = Process.GetProcessById(session.ProcessId!.Value);

        // Act
        session.Restart(2023, ModelSize.Empty);
        await process.WaitForExitAsync(cancellationToken);
        var isOpen = await session.OpenWindowAsync([], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isOpen).IsTrue();
            await Assert.That(session.Addin.Revit.Session.RevitVersion).IsEqualTo(2023);
            await Assert.That(session.Addin.Revit.ModelSize).IsEqualTo(ModelSize.Empty);
            await Assert.That(session.Addin.Revit.Delay).IsEqualTo(TimeSpan.FromMilliseconds(1));
            await Assert.That(session.Addin.Revit.MemberDurations).IsSameReferenceAs(memberDurations);
            await Assert.That(session.Addin.Revit.Theme).IsEqualTo(RevitTheme.Dark);
            await Assert.That(session.Addin.Revit.ShouldRejectTransactions).IsTrue();
        }
    }

    private static ServiceProvider CreateServices()
    {
        return new ServiceCollection()
            .AddLogging()
            .AddDesktopSession()
            .BuildServiceProvider();
    }

    private static Task<WindowRequest> ObserveWindowRequest(DesktopSession session)
    {
        var windowRequest = new TaskCompletionSource<WindowRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Addin.Session.WindowRequested += (_, request) => windowRequest.TrySetResult(request);

        return windowRequest.Task;
    }
}
