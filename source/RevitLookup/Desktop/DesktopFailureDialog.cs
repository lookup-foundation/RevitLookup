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

using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RevitLookup.Contracts.Desktop;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Desktop;

/// <summary>
///     Shows the failures of the window process in Revit.
/// </summary>
internal static partial class DesktopFailureDialog
{
    /// <summary>
    ///     Shows a failure when Revit is idle.
    /// </summary>
    public static void OnDesktopLauncherFailed(object? sender, DesktopFailedEventArgs eventArgs)
    {
        ShowEvent.Raise(eventArgs.Exception);
    }

    [ExternalEvent]
    private static void Show(UIApplication application, Exception exception)
    {
        var dialog = new TaskDialog("RevitLookup")
        {
            MainIcon = TaskDialogIcon.TaskDialogIconWarning
        };

        if (exception is ContractException)
        {
            dialog.MainInstruction = "Restart Revit to finish the update";
            dialog.MainContent = "The add-in and the window of RevitLookup have different versions.";
        }
        else
        {
            dialog.MainInstruction = "The window of RevitLookup failed three times";
            dialog.MainContent = $"Open RevitLookup again to start the window. The journal of Revit contains the cause of the failure: {application.Application.RecordingJournalFilename}";
        }

        dialog.Show();
    }
}
