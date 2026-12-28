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

using System.Runtime.InteropServices;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Threading;

/// <summary>
///     Represents the thread that Revit calls the external events on.
/// </summary>
/// <param name="mainWindowHandle">The handle of the main window of Revit.</param>
internal sealed partial class RevitThread(nint mainWindowHandle) : IRevitThread
{
    private const uint NullMessage = 0;

    /// <inheritdoc />
    public bool TryPost(Action action)
    {
        if (RunEvent.Raise(action) is ExternalEventRequest.Denied or ExternalEventRequest.TimedOut)
        {
            return false;
        }

        // Revit runs the event after the next message of its window. A window without input receives none.
        PostMessage(mainWindowHandle, NullMessage, 0, 0);

        return true;
    }

    /// <inheritdoc />
    /// <remarks>
    ///     A modal dialog <see href="https://learn.microsoft.com/windows/win32/dlgbox/about-dialog-boxes">disables its owner window</see>.
    ///     Revit runs an external event <see href="https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/13bf4411-c400-dcd2-458c-7f09357d9ecb.htm">only when no command and no edit mode is active</see>.
    ///     The Revit API has no property for an active command.
    /// </remarks>
    public WaitReason GetWaitReason()
    {
        return IsWindowEnabled(mainWindowHandle) ? WaitReason.CommandActive : WaitReason.DialogOpen;
    }

    [ExternalEvent]
    private static void Run(Action action)
    {
        action.Invoke();
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowEnabled(nint window);

    [DllImport("user32.dll", EntryPoint = "PostMessageW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(nint window, uint message, nint wordParameter, nint longParameter);
}
