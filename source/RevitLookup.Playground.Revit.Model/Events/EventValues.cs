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

using System.Runtime.CompilerServices;

namespace RevitLookup.Playground.Revit.Model.Events;

/// <summary>
///     Represents the data of an event.
/// </summary>
/// <param name="find">The function that returns the value of a member by its name.</param>
internal sealed class EventValues(Func<string, object?> find)
{
    /// <summary>
    ///     Gets the data of an event without values.
    /// </summary>
    public static EventValues Empty { get; } = new(static _ => null);

    /// <summary>
    ///     Returns the value of a member.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or the default value of the type if the event has no such value.</returns>
    public T? Get<T>([CallerMemberName] string memberName = "")
    {
        return find.Invoke(memberName) is T value ? value : default;
    }

    /// <summary>
    ///     Returns the identifier of an element.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The identifier, or the invalid identifier if the event has no such value.</returns>
    public ElementId GetId([CallerMemberName] string memberName = "")
    {
        return Get<ElementId>(memberName) ?? ElementId.InvalidElementId;
    }

    /// <summary>
    ///     Returns the items of a member.
    /// </summary>
    /// <typeparam name="T">The type of an item.</typeparam>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The items.</returns>
    public IEnumerable<T> GetItems<T>([CallerMemberName] string memberName = "")
    {
        return find.Invoke(memberName) as IEnumerable<T> ?? [];
    }
}
