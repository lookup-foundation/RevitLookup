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
using Avalonia.Threading;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;

namespace RevitLookup.Desktop.Windows.Placement;

/// <summary>
///     Places a window before it opens and saves the place of the main window after it closes.
/// </summary>
/// <param name="generalSettings">The settings with the choice to remember the size.</param>
/// <param name="savedPlacement">The file with the last place.</param>
/// <param name="revitWindow">The main window of Revit.</param>
internal sealed class WindowPlacer(SettingsFile<GeneralSettings> generalSettings, SettingsFile<WindowPlacement> savedPlacement, IRevitWindow revitWindow)
{
    /// <summary>
    ///     The distance between a window and the new window that it opens, which shows the top strip of both.
    /// </summary>
    private const int NewWindowOffset = 32;

    private WindowPlacement _restoredPlacement = new();

    /// <summary>
    ///     Observes the place and the size of the main window.
    /// </summary>
    /// <param name="window">The main window.</param>
    public void Attach(Window window)
    {
        window.PositionChanged += (_, _) => RememberLater(window);
        window.SizeChanged += (_, _) => RememberLater(window);
    }

    /// <summary>
    ///     Places the main window on a connected display.
    /// </summary>
    /// <param name="window">The hidden main window.</param>
    public void Place(Window window)
    {
        var requestedPlacement = generalSettings.Current.IsWindowSizeRemembered ? savedPlacement.Current : new WindowPlacement();

        _restoredPlacement = Apply(window, requestedPlacement, revitWindow.FindDisplayCenter());
    }

    /// <summary>
    ///     Places a new window beside the window that opens it.
    /// </summary>
    /// <param name="window">The hidden new window.</param>
    /// <param name="source">The visible window.</param>
    /// <remarks>The new window has the size of the visible one only if the settings request to remember the size.</remarks>
    public void PlaceBeside(Window window, Window source)
    {
        var requestedPlacement = new WindowPlacement();
        if (source.WindowState is not WindowState.Maximized)
        {
            var offset = PixelPoint.FromPoint(new Point(NewWindowOffset, NewWindowOffset), source.DesktopScaling);
            requestedPlacement = requestedPlacement with { X = source.Position.X + offset.X, Y = source.Position.Y + offset.Y };
        }

        if (generalSettings.Current.IsWindowSizeRemembered)
        {
            requestedPlacement = source.WindowState is WindowState.Maximized
                ? requestedPlacement with { IsMaximized = true }
                : requestedPlacement with { Width = source.ClientSize.Width, Height = source.ClientSize.Height };
        }

        Apply(window, requestedPlacement, source.Screens.ScreenFromWindow(source)?.WorkingArea.Center);
    }

    /// <summary>
    ///     Writes the place and the size of the window if the settings request it.
    /// </summary>
    /// <param name="window">The visible main window.</param>
    public void Save(Window window)
    {
        if (!generalSettings.Current.IsWindowSizeRemembered)
        {
            return;
        }

        Remember(window);
        savedPlacement.Update(_ => _restoredPlacement with { IsMaximized = window.WindowState is WindowState.Maximized });
    }

    private static WindowPlacement Apply(Window window, WindowPlacement requestedPlacement, PixelPoint? displayCenter)
    {
        var displays = window.Screens.All
            .OrderByDescending(screen => screen.IsPrimary)
            .Select(screen => new DisplayArea(screen.WorkingArea, screen.Scaling))
            .ToArray();

        var placement = DisplayArea.Fit(requestedPlacement, displays, displayCenter);

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.WindowState = WindowState.Normal;
        window.Position = new PixelPoint(placement.X!.Value, placement.Y!.Value);
        window.Width = placement.Width;
        window.Height = placement.Height;
        window.WindowState = placement.IsMaximized ? WindowState.Maximized : WindowState.Normal;

        return placement;
    }

    // Windows reports the size of a maximized window before its state
    private void RememberLater(Window window)
    {
        Dispatcher.UIThread.Post(() => Remember(window), DispatcherPriority.Background);
    }

    private void Remember(Window window)
    {
        if (!window.IsVisible || window.WindowState is not WindowState.Normal)
        {
            return;
        }

        _restoredPlacement = new WindowPlacement
        {
            X = window.Position.X,
            Y = window.Position.Y,
            Width = window.ClientSize.Width,
            Height = window.ClientSize.Height
        };
    }
}
