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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Cli.Background;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Objects.Menus;
using RevitLookup.Ipc.Background;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Sessions;
using RevitLookup.Testing.Timing;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sessions;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RegisteredSessionTests
{
    [Test]
    public async Task Refresh_FinishedCommandOfRegisteredRevit_ShowsObject(CancellationToken cancellationToken)
    {
        // Arrange
        var revitVersion = $"{Guid.NewGuid():N}";
        var builder = BackgroundHost.CreateBuilder(revitVersion, product: null, BuildEnvironment.Name);
        builder.Logging.ClearProviders();
        using var host = builder.Build();
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        var background = new Thread(() => BackgroundHost.Run(revitVersion, host)) { IsBackground = true };
        background.Start();
        await Polling.WaitUntilAsync(() => BackgroundInstance.Exists(BackgroundPipeName.Create(revitVersion)), cancellationToken);

        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var session = new TestSession(desktop.Addin.CreateCommandContracts().Session, revitVersion);
        using var connection = new SessionRegistryConnection("RevitLookup.Missing", ProductFolderOptions.FromEnvironment(BuildEnvironment.Name).Name, session, desktop.Addin.CreateCommandContracts, TimeProvider.System, NullLogger.Instance);
        _ = Task.Run(() => connection.RunAsync(cancellationToken), cancellationToken);
        await Polling.WaitUntilAsync(() => session.InitializationCount >= 2, cancellationToken);

        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.SearchAsync("Commands", cancellationToken);
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Any(static item => !item.IsUnread), cancellationToken);
        var step = window.Inspector.CurrentStep!;

        // Act
        await window.OpenMenuAsync(window.FindListRow(window.VisibleRows.OfType<ItemRow>().First().Name), cancellationToken);
        await window.WaitAsync(() => window.MenuTexts.Contains("Run in Revit"), cancellationToken);
        window.ClickMenu("Run in Revit");
        await window.WaitAsync(() => desktop.Addin.Revit.IsCommandActive && !desktop.Addin.IsWaiting(requestCount: 1), cancellationToken);
        window.Inspector.RefreshCommand.Execute(null);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => session.InitializationCount >= 3, cancellationToken);
        desktop.Addin.Revit.IsCommandActive = false;
        await window.WaitAsync(() => session.InitializationCount >= 4 && step is { IsLoading: false }, cancellationToken);
        lifetime.StopApplication();
        background.Join();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(step.Failure).IsNull();
            await Assert.That(step.Rows.OfType<ItemRow>()).IsNotEmpty();
            await Assert.That(session.InitializationCount).IsEqualTo(4).Because("the registration reads the state only after its start and after each change");
        }
    }
}
