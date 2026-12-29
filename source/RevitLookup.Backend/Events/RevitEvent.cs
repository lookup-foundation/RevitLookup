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

using System.Reflection;

namespace RevitLookup.Backend.Events;

/// <summary>
///     Represents an event that a class of the Revit API declares.
/// </summary>
/// <param name="Name">The full name of the event.</param>
/// <param name="SenderType">The class.</param>
/// <param name="Declaration">The metadata of the event.</param>
internal sealed record RevitEvent(string Name, Type SenderType, EventInfo Declaration)
{
    /// <summary>
    ///     Reads the events of a class from its metadata.
    /// </summary>
    /// <param name="senderType">The class.</param>
    /// <returns>The public events of the instances.</returns>
    public static IEnumerable<RevitEvent> GetEvents(Type senderType)
    {
        return senderType.GetEvents(BindingFlags.Public | BindingFlags.Instance).Select(declaration => new RevitEvent($"{senderType.FullName}.{declaration.Name}", senderType, declaration));
    }
}
