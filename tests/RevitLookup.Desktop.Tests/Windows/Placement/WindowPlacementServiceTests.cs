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

using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Windows.Placement;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows.Placement;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WindowPlacementServiceTests
{
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Place_WindowOpensAgain_UsesLastSizeByChoice(bool isWindowSizeRemembered, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { IsWindowSizeRemembered = isWindowSizeRemembered });
        desktop.GetService<SettingsFile<WindowPlacement>>().Update(_ => new WindowPlacement { X = 10, Y = 20, Width = 900, Height = 600 });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Position = new PixelPoint(100, 50);
        window.Resize(width: 1000, height: 700);

        // Act
        window.Close();
        ConnectedDesktop.Settle();
        await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(window.ClientSize).IsEqualTo(isWindowSizeRemembered ? new Size(1000, 700) : new Size(1400, 860));
        await Assert.That(window.Position == new PixelPoint(100, 50)).IsEqualTo(isWindowSizeRemembered);
    }

    [Test]
    public async Task Place_SavedDisplayIsDisconnected_OpensOnConnectedDisplay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { IsWindowSizeRemembered = true });
        desktop.GetService<SettingsFile<WindowPlacement>>().Update(_ => new WindowPlacement { X = 5000, Y = 100, Width = 1000, Height = 700 });

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        var display = window.Screens.Primary!.WorkingArea;

        await Assert.That(window.ClientSize).IsEqualTo(new Size(1000, 700));
        await Assert.That(window.Position).IsEqualTo(display.CenterRect(new PixelRect(0, 0, 1000, 700)).Position);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task PlaceBeside_ResizedWindow_UsesItsSizeByChoice(bool isWindowSizeRemembered, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { IsWindowSizeRemembered = isWindowSizeRemembered });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Position = new PixelPoint(100, 50);
        window.Resize(width: 1000, height: 700);

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);

        // Assert
        await Assert.That(desktop.Windows[1].ClientSize).IsEqualTo(isWindowSizeRemembered ? new Size(1000, 700) : new Size(1400, 860));
        await Assert.That(desktop.Windows[1].Position).IsEqualTo(new PixelPoint(132, 82));
    }

    [Test]
    public async Task PlaceBeside_WindowAtEdge_FitsIntoDisplay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { IsWindowSizeRemembered = true });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var display = window.Screens.Primary!.WorkingArea;
        window.Resize(width: 1000, height: 700);
        window.Position = new PixelPoint(display.Right - 1000, display.Bottom - 700);

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);

        // Assert
        await Assert.That(desktop.Windows[1].Position).IsEqualTo(window.Position);
        await Assert.That(desktop.Windows[1].ClientSize).IsEqualTo(window.ClientSize);
    }

    [Test]
    [Arguments(true, WindowState.Maximized)]
    [Arguments(false, WindowState.Normal)]
    public async Task PlaceBeside_MaximizedWindow_OpensMaximizedWindowByChoice(bool isWindowSizeRemembered, WindowState expectedState, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { IsWindowSizeRemembered = isWindowSizeRemembered });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.WindowState = WindowState.Maximized;

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);

        // Assert
        await Assert.That(desktop.Windows[1].WindowState).IsEqualTo(expectedState);
    }

    [Test]
    public async Task Save_MaximizedWindow_PreservesSizeOfRestoredWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { IsWindowSizeRemembered = true });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1000, height: 700);

        // Act
        window.WindowState = WindowState.Maximized;
        ConnectedDesktop.Settle();
        window.Close();
        ConnectedDesktop.Settle();

        // Assert
        var placement = desktop.GetService<SettingsFile<WindowPlacement>>().Current;

        await Assert.That(placement.IsMaximized).IsTrue();
        await Assert.That(new Size(placement.Width, placement.Height)).IsEqualTo(new Size(1000, 700));
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Save_ProcessEnds_WritesPlaceOfWindowThatWasActiveLast(bool isRevitClosed, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { IsWindowSizeRemembered = true });
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var pinnedWindow = desktop.Windows[2];
        window.Resize(width: 1000, height: 700);
        projectWindow.Resize(width: 950, height: 650);
        pinnedWindow.Resize(width: 900, height: 600);
        projectWindow.Activate();
        window.Activate();
        pinnedWindow.Activate();
        ConnectedDesktop.Settle();
        var placementFile = desktop.GetService<SettingsFile<WindowPlacement>>();
        var saveCount = 0;
        placementFile.Changed += (_, _) => saveCount++;

        // Act
        if (isRevitClosed)
        {
            await desktop.StopWindowsAsync(cancellationToken);
        }

        foreach (var openWindow in new[] { pinnedWindow, window, projectWindow }.Where(static openWindow => openWindow.IsVisible))
        {
            CloseCore(openWindow, WindowCloseReason.ApplicationShutdown, isProgrammatic: true, ignoreCancel: false);
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Windows).All(static openWindow => !openWindow.IsVisible);
            await Assert.That(new Size(placementFile.Current.Width, placementFile.Current.Height)).IsEqualTo(new Size(1000, 700));
            await Assert.That(saveCount).IsEqualTo(1);
        }
    }

    // Only the lifetime of the application closes a window with this reason
    [UnsafeAccessor(UnsafeAccessorKind.Method)]
    private static extern void CloseCore(Window window, WindowCloseReason reason, bool isProgrammatic, bool ignoreCancel);
}
