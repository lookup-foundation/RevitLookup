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
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Threading;

/// <summary>
///     Represents the thread that Revit calls the external events on.
/// </summary>
/// <param name="mainWindowHandle">The handle of the main window of Revit.</param>
internal sealed partial class RevitThread(nint mainWindowHandle) : IRevitThread
{
    private const uint NullMessage = 0;

    /// <summary>
    ///     The message <see href="https://learn.microsoft.com/windows/win32/inputdev/wm-keydown">WM_KEYDOWN</see>.
    /// </summary>
    private const uint KeyDownMessage = 0x0100;

    /// <summary>
    ///     The <see href="https://learn.microsoft.com/windows/win32/inputdev/virtual-key-codes">code of the Esc key</see>.
    /// </summary>
    private const nint EscapeKey = 0x1B;

    /// <inheritdoc />
    public bool TryPost(Action action)
    {
        if (RunEvent.Raise(action) is ExternalEventRequest.Denied or ExternalEventRequest.TimedOut)
        {
            return false;
        }

        // Revit runs the event after the next message of its window, and a window without input receives none
        PostMessage(mainWindowHandle, NullMessage, 0, 0);

        return true;
    }

    /// <summary>
    ///     Requests one call of an action that waits for the person, for example for a pick in a view.
    /// </summary>
    /// <param name="action">The action to call on the Revit thread.</param>
    /// <returns><see langword="true" /> if Revit accepted the request; otherwise, <see langword="false" />.</returns>
    /// <remarks>
    ///     Any thread can call the method. The method returns before the action starts.
    ///     The action of <see cref="TryPost" /> has a separate external event, which waits until this action ends.
    /// </remarks>
    public bool TryPostInteraction(Action action)
    {
        if (RunInteractionEvent.Raise(action) is ExternalEventRequest.Denied or ExternalEventRequest.TimedOut)
        {
            return false;
        }

        PostMessage(mainWindowHandle, NullMessage, 0, 0);

        return true;
    }

    /// <summary>
    ///     Ends the action of <see cref="TryPostInteraction" /> as the Esc key does.
    /// </summary>
    /// <remarks>
    ///     Any thread can call the method.
    ///     The Revit API has no method that ends a pick. A <see href="https://github.com/jeremytammik/the_building_coder_samples/blob/master/BuildingCoder/CmdPlaceFamilyInstance.cs">sample of The Building Coder</see> posts the same message to the main window.
    /// </remarks>
    public void CancelInteraction()
    {
        PostMessage(mainWindowHandle, KeyDownMessage, EscapeKey, 0);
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

    [ExternalEvent]
    private static void RunInteraction(Action action)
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
