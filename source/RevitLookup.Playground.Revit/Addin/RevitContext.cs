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

using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.UI;
using RevitLookup.Playground.Revit.Model.Session;

namespace Nice3point.Revit.Toolkit;

/// <summary>
///     Finds the objects of the emulated Revit that runs the current call.
/// </summary>
/// <remarks>The tests start several emulators in one process.</remarks>
internal static class RevitContext
{
    /// <summary>
    ///     Gets or sets the session of the current thread.
    /// </summary>
    [field: ThreadStatic]
    public static SampleSession? Session { get; set; }

    /// <summary>
    ///     Gets the active document, or <see langword="null" /> if no document is open.
    /// </summary>
    public static Document? ActiveDocument => Session?.ActiveDocument?.Object;

    /// <summary>
    ///     Gets the active document in the interface, or <see langword="null" /> if no document is open.
    /// </summary>
    public static UIDocument? ActiveUiDocument => Session?.UiApplication.ActiveUIDocument;

    /// <summary>
    ///     Gets the application with its interface.
    /// </summary>
    public static UIApplication UiApplication => Session!.UiApplication;

    /// <summary>
    ///     Gets the application without its interface.
    /// </summary>
    public static Application Application => Session!.Application;
}

/// <summary>
///     Finds the application of the emulated Revit that runs the current call.
/// </summary>
internal static class RevitApiContext
{
    /// <summary>
    ///     Gets the application without its interface.
    /// </summary>
    public static Application Application => RevitContext.Application;
}
