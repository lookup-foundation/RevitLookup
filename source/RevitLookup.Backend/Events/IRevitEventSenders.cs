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

namespace RevitLookup.Backend.Events;

/// <summary>
///     Defines a contract that returns the objects with the events of Revit.
/// </summary>
internal interface IRevitEventSenders
{
    /// <summary>
    ///     An event that is raised when <see cref="Current" /> changes.
    /// </summary>
    /// <remarks>The Revit thread raises the event.</remarks>
    event EventHandler? Changed;

    /// <summary>
    ///     Gets the events that the classes of the Revit API declare.
    /// </summary>
    /// <remarks>Any thread can read the property.</remarks>
    IReadOnlyList<RevitEvent> Events { get; }

    /// <summary>
    ///     Gets the objects that raise the events, which are the applications and each open document.
    /// </summary>
    /// <remarks>Only the Revit thread reads the property. After Revit starts to close, the list is empty.</remarks>
    IReadOnlyList<object> Current { get; }
}
