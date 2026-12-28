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
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using RevitLookup.Desktop.Sessions;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace RevitLookup.Desktop.Windows.Placement;

/// <summary>
///     Represents the main window of the connected Revit in Windows.
/// </summary>
/// <param name="session">The session with the process of Revit.</param>
[SupportedOSPlatform(Platform)]
internal sealed class RevitWindow(RevitSession session) : IRevitWindow
{
    /// <summary>
    ///     The first version of Windows with the used functions.
    /// </summary>
    public const string Platform = "windows6.0.6000";

    /// <inheritdoc />
    public PixelPoint? FindDisplayCenter()
    {
        var mainWindow = FindMainWindow();
        if (mainWindow.IsNull)
        {
            return null;
        }

        var monitor = PInvoke.MonitorFromWindow(mainWindow, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
        var monitorInfo = new MONITORINFO
        {
            cbSize = (uint)Unsafe.SizeOf<MONITORINFO>()
        };

        if (!PInvoke.GetMonitorInfo(monitor, ref monitorInfo))
        {
            return null;
        }

        var bounds = monitorInfo.rcWork;

        return new PixelRect(new PixelPoint(bounds.left, bounds.top), new PixelPoint(bounds.right, bounds.bottom)).Center;
    }

    /// <inheritdoc />
    public IDisposable? PlaceAbove(Window window)
    {
        var mainWindow = FindMainWindow();
        if (mainWindow.IsNull || window.TryGetPlatformHandle() is not { } handle)
        {
            return null;
        }

        return new RevitWindowFollower((HWND)handle.Handle, mainWindow);
    }

    private HWND FindMainWindow()
    {
        if (session.ProcessId is not { } processId)
        {
            return HWND.Null;
        }

        try
        {
            using var process = Process.GetProcessById(processId);

            return (HWND)process.MainWindowHandle;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            // Revit closed, and the end of the connection follows
            return HWND.Null;
        }
    }
}
