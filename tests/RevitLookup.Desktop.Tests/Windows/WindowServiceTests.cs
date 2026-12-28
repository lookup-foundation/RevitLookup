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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Microsoft.Extensions.Hosting;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WindowServiceTests
{
    [Test]
    public async Task RunAsync_NoRequest_ShowsNoWindow(CancellationToken cancellationToken)
    {
        // Act
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(desktop.Windows).IsEmpty();
    }

    [Test]
    public async Task RunAsync_SecondRequest_ShowsSameWindowInFront(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.WindowState = WindowState.Minimized;
        var activationCount = 0;
        window.Activated += (_, _) => activationCount++;

        // Act
        desktop.Addin.Session.RequestWindow([]);
        await ConnectedDesktop.WaitAsync(() => window.WindowState is WindowState.Normal, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(desktop.Windows).HasSingleItem();
        await Assert.That(activationCount).IsGreaterThan(0);
        await Assert.That(window.Topmost).IsFalse();
    }

    [Test]
    public async Task RunAsync_RequestAfterClose_ShowsSameWindowWithItsSection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Modules);

        // Act
        window.Close();
        ConnectedDesktop.Settle();
        var isVisibleAfterClose = window.IsVisible;
        await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(isVisibleAfterClose).IsFalse();
        await Assert.That(desktop.Windows).HasSingleItem();
        await Assert.That(window.IsVisible).IsTrue();
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Modules);
    }

    [Test]
    public async Task RunAsync_RequestWithObjects_OpensModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);
        var document = desktop.Addin.Revit.Session.Document!;

        // Act
        desktop.Addin.Session.RequestWindow([document]);
        await ConnectedDesktop.WaitAsync(() => window.ViewModel.Section is not Section.Settings, cancellationToken);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Model);
    }

    [Test]
    public async Task RunAsync_RevitCloses_StopsApplication(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.RequestWindowAsync(cancellationToken);
        var lifetime = desktop.GetService<IHostApplicationLifetime>();

        // Act
        desktop.CloseRevit();
        await ConnectedDesktop.WaitAsync(() => lifetime.ApplicationStopping.IsCancellationRequested, cancellationToken);

        // Assert
        await Assert.That(lifetime.ApplicationStopping.IsCancellationRequested).IsTrue();
    }

    [Test]
    public async Task OpenNewWindow_ShiftEnter_OpensSameSectionBesideFirstWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1000, height: 700);
        window.Open(Section.Reference);

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);

        // Assert
        await Assert.That(desktop.Windows).Count().IsEqualTo(2);
        var newWindow = desktop.Windows[1];

        using (Assert.Multiple())
        {
            await Assert.That(newWindow.ViewModel.Section).IsEqualTo(Section.Reference);
            await Assert.That(newWindow.ViewModel).IsNotSameReferenceAs(window.ViewModel);
            await Assert.That(newWindow.ClientSize).IsEqualTo(window.ClientSize);
            await Assert.That(newWindow.Position).IsEqualTo(window.Position + new PixelVector(32, 32));
        }
    }

    [Test]
    public async Task OpenNewWindow_SectionChanges_PreservesSectionOfFirstWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var newWindow = desktop.Windows[1];

        // Act
        newWindow.Open(Section.About);
        newWindow.Close();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.IsVisible).IsTrue();
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Model);
    }

    [Test]
    public async Task RunAsync_AboveRevitChanges_PlacesEachVisibleWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        var windowsAtStart = desktop.RevitWindow.WindowsAbove.ToArray();

        // Act
        settings.Update(current => current with { IsAboveRevit = false });
        var windowsAfterChange = desktop.RevitWindow.WindowsAbove.ToArray();
        settings.Update(current => current with { IsAboveRevit = true });
        window.Close();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(windowsAtStart).IsEquivalentTo(desktop.Windows);
        await Assert.That(windowsAfterChange).IsEmpty();
        await Assert.That(desktop.RevitWindow.WindowsAbove).IsEquivalentTo(desktop.Windows.Skip(1));
    }
}
