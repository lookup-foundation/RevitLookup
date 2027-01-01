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

namespace RevitLookup.Desktop.BottomPanel.Events;

/// <summary>
///     Represents the name of an event with the class that raises it.
/// </summary>
/// <param name="FullName">The full name, for example <c>Autodesk.Revit.UI.UIApplication.Idling</c>.</param>
internal sealed record EventName(string FullName)
{
    /// <summary>
    ///     Gets the name without the class.
    /// </summary>
    public string Name { get; } = FullName[(FullName.LastIndexOf('.') + 1)..];

    /// <summary>
    ///     Gets the name of the class without its namespace.
    /// </summary>
    public string Sender { get; } = FullName.Split('.') is [.., var sender, _] ? sender : string.Empty;
}
