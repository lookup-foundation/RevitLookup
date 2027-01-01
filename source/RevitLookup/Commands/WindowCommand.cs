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

using Nice3point.Revit.Toolkit.External;
using RevitLookup.Backend.Desktop;

namespace RevitLookup.Commands;

/// <summary>
///     Represents a command that opens the window.
/// </summary>
public abstract class WindowCommand : ExternalCommand
{
    /// <summary>
    ///     Gets the object that opens the window.
    /// </summary>
    private protected static WindowLauncher<Document> Window => Host.GetService<WindowLauncher<Document>>();
}
