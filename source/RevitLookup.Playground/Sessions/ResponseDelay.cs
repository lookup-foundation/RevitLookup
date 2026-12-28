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

namespace RevitLookup.Playground.Sessions;

/// <summary>
///     Determines how long the emulated Revit processes a request.
/// </summary>
internal enum ResponseDelay
{
    /// <summary>
    ///     Processes a request at once.
    /// </summary>
    None,

    /// <summary>
    ///     Delays the response to the time that a person perceives as instant.
    /// </summary>
    Short,

    /// <summary>
    ///     Delays the response to the time that interrupts the thoughts of a person.
    /// </summary>
    Long
}
