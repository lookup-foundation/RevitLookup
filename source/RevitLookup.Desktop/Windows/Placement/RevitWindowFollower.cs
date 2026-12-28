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
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Accessibility;
using Windows.Win32.UI.WindowsAndMessaging;

namespace RevitLookup.Desktop.Windows.Placement;

/// <summary>
///     Represents the hooks that place one window directly in front of the main window of Revit.
/// </summary>
/// <remarks>
///     <para>An owner window in another process blocks the owned window together with that process, and the window has no owner.</para>
///     <para>Windows calls the hooks on the user interface thread, which creates and disposes them.</para>
/// </remarks>
[SupportedOSPlatform(RevitWindow.Platform)]
internal sealed class RevitWindowFollower : IDisposable
{
    // Windows calls a static method, and the hook identifies the instance
    private static readonly Dictionary<HWINEVENTHOOK, RevitWindowFollower> Followers = [];

    private readonly HWINEVENTHOOK _foregroundHook;
    private readonly HWND _mainWindow;
    private readonly HWINEVENTHOOK _reorderHook;
    private readonly uint _revitProcessId;
    private readonly HWND _window;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitWindowFollower" /> class.
    /// </summary>
    /// <param name="window">The window that the hooks place.</param>
    /// <param name="mainWindow">The main window of Revit.</param>
    public RevitWindowFollower(HWND window, HWND mainWindow)
    {
        _window = window;
        _mainWindow = mainWindow;
        PInvoke.GetWindowThreadProcessId(mainWindow, out _revitProcessId);

        // Windows can attribute the activation after a click to another process
        _foregroundHook = SetHook(PInvoke.EVENT_SYSTEM_FOREGROUND, processId: 0);
        _reorderHook = SetHook(PInvoke.EVENT_OBJECT_REORDER, _revitProcessId);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        RemoveHook(_foregroundHook);
        RemoveHook(_reorderHook);
    }

    private unsafe HWINEVENTHOOK SetHook(uint winEvent, uint processId)
    {
        var hook = PInvoke.SetWinEventHook(winEvent, winEvent, HMODULE.Null, &OnWinEvent, processId, idThread: 0, PInvoke.WINEVENT_OUTOFCONTEXT);
        Followers[hook] = this;

        return hook;
    }

    private static void RemoveHook(HWINEVENTHOOK hook)
    {
        Followers.Remove(hook);
        PInvoke.UnhookWinEvent(hook);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void OnWinEvent(HWINEVENTHOOK hook, uint winEvent, HWND eventWindow, int objectId, int childId, uint threadId, uint time)
    {
        if (Followers.TryGetValue(hook, out var follower))
        {
            follower.PlaceWindow();
        }
    }

    private void PlaceWindow()
    {
        if (!IsRevitActive() || IsAboveMainWindow())
        {
            return;
        }

        // A window after a topmost one becomes topmost. The top of the other windows is right below the topmost ones.
        var windowAbove = PInvoke.GetWindow(_mainWindow, GET_WINDOW_CMD.GW_HWNDPREV);
        var insertAfter = windowAbove.IsNull || IsTopmost(windowAbove) ? HWND.HWND_TOP : windowAbove;
        PInvoke.SetWindowPos(_window, insertAfter, X: 0, Y: 0, cx: 0, cy: 0, SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
    }

    private bool IsRevitActive()
    {
        return PInvoke.GetWindowThreadProcessId(PInvoke.GetForegroundWindow(), out var processId) != 0 && processId == _revitProcessId;
    }

    private bool IsAboveMainWindow()
    {
        for (var window = PInvoke.GetWindow(_mainWindow, GET_WINDOW_CMD.GW_HWNDPREV); !window.IsNull; window = PInvoke.GetWindow(window, GET_WINDOW_CMD.GW_HWNDPREV))
        {
            if (window == _window)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTopmost(HWND window)
    {
        var extendedStyle = (WINDOW_EX_STYLE)PInvoke.GetWindowLong(window, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);

        return extendedStyle.HasFlag(WINDOW_EX_STYLE.WS_EX_TOPMOST);
    }
}
