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

using System.Globalization;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;

namespace RevitLookup.Desktop.BottomPanel.Events.Arguments;

/// <summary>
///     Represents a member of the arguments with its value and the first items of a collection.
/// </summary>
internal sealed class EventMember
{
    /// <summary>
    ///     The largest number of the visible items.
    /// </summary>
    private const int MaxItemCount = 12;

    private readonly InspectedMember _member;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventMember" /> class.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="items">The items at the paths of <see cref="GetItemPaths" />, or <see langword="null" /> while Revit reads them.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <param name="open">The function that opens an object or a collection.</param>
    /// <remarks>While Revit reads the items, each one occupies its place in the list.</remarks>
    public EventMember(InspectedMember member, IReadOnlyList<InspectedMember>? items, int? decimalDigitCount, Action<InspectorTarget> open)
    {
        _member = member;
        Name = member.DisplayName;
        Value = new EventValue(member, Name, decimalDigitCount, open);
        Items = (items ?? GetItemPaths(member).Select(path => member with { Name = path, State = MemberState.Pending, Value = null })).Select(item => new EventValue(item, item.Value?.Text ?? Name, decimalDigitCount, open)).ToArray();
    }

    /// <summary>
    ///     Gets the name of the member.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     Gets the declaration in the notation of C#.
    /// </summary>
    public string Signature => _member.Signature;

    /// <summary>
    ///     Gets the value.
    /// </summary>
    public EventValue Value { get; }

    /// <summary>
    ///     Gets the first items of the collection.
    /// </summary>
    public IReadOnlyList<EventValue> Items { get; }

    /// <summary>
    ///     Gets the text for the number of the other items, or <see langword="null" /> if all of them are visible.
    /// </summary>
    public string? OtherItemsText => Items.Count > 0 && GetItemCount(_member) - Items.Count is > 0 and var otherCount ? string.Create(CultureInfo.InvariantCulture, $"And {otherCount:N0} more") : null;

    /// <summary>
    ///     Finds the visible items of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The paths from the arguments to the items, or an empty list if the value isn't a collection.</returns>
    public static IReadOnlyList<string> GetItemPaths(InspectedMember member)
    {
        return Enumerable.Range(0, Math.Min(GetItemCount(member), MaxItemCount)).Select(index => string.Create(CultureInfo.InvariantCulture, $"{member.Path}[{index}]")).ToArray();
    }

    private static int GetItemCount(InspectedMember member)
    {
        return member.Value is CollectionValue value ? value.ItemCount : 0;
    }
}
