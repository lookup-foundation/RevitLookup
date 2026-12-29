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

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Creates the values of the events.
/// </summary>
internal static class EventHandlerName
{
    /// <summary>
    ///     Converts the type of a handler to the value that RevitLookup shows for an event.
    /// </summary>
    /// <param name="handlerType">The name of the type in the format of <see cref="Type.ToString" />, for example <c>System.EventHandler`1[Autodesk.Revit.DB.Events.DocumentChangedEventArgs]</c>.</param>
    /// <returns>The name without namespaces, for example <c>EventHandler&lt;DocumentChangedEventArgs&gt;</c>.</returns>
    public static string Create(string handlerType)
    {
        return handlerType.Split('`', '[', ']') is [var definition, _, var argument, ..] ? $"{RemoveNamespace(definition)}<{RemoveNamespace(argument)}>" : RemoveNamespace(handlerType);
    }

    private static string RemoveNamespace(string typeName)
    {
        return typeName[(typeName.LastIndexOf('.') + 1)..];
    }
}
