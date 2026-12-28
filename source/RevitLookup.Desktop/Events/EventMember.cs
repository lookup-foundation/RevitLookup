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
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Events;

/// <summary>
///     Represents a member of the arguments with its value and the first items of a collection.
/// </summary>
/// <param name="member">The member.</param>
/// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
/// <param name="open">The function that opens an object or a collection.</param>
internal sealed partial class EventMember(InspectedMember member, int? decimalDigitCount, Action<InspectorTarget> open) : ObservableObject
{
    /// <summary>
    ///     The largest number of the visible items.
    /// </summary>
    private const int MaxItemCount = 12;

    /// <summary>
    ///     Gets the name of the member.
    /// </summary>
    public string Name { get; } = member.DisplayName;

    /// <summary>
    ///     Gets the declaration in the notation of C#.
    /// </summary>
    public string Signature { get; } = member.Signature;

    /// <summary>
    ///     Gets the value.
    /// </summary>
    public EventValue Value { get; } = new(member, member.DisplayName, decimalDigitCount, open);

    /// <summary>
    ///     Gets a value indicating whether the window waits for the value.
    /// </summary>
    public bool IsPending => member.State is MemberState.Pending;

    /// <summary>
    ///     Gets the paths from the arguments to the visible items.
    /// </summary>
    public IReadOnlyList<string> ItemPaths { get; } = Enumerable.Range(0, Math.Min(GetItemCount(member), MaxItemCount)).Select(index => string.Create(CultureInfo.InvariantCulture, $"{member.Path}[{index}]")).ToArray();

    /// <summary>
    ///     Gets the first items of the collection.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OtherItemsText))]
    public partial IReadOnlyList<EventValue> Items { get; private set; } = [];

    /// <summary>
    ///     Gets the text for the number of the other items, or <see langword="null" /> if all of them are visible.
    /// </summary>
    public string? OtherItemsText => Items.Count > 0 && GetItemCount(member) - Items.Count is > 0 and var otherCount ? string.Create(CultureInfo.InvariantCulture, $"And {otherCount:N0} more") : null;

    /// <summary>
    ///     Shows the first items of the collection.
    /// </summary>
    /// <param name="items">The items at the paths of <see cref="ItemPaths" />.</param>
    public void ShowItems(IEnumerable<InspectedMember> items)
    {
        Items = items.Select(item => new EventValue(item, item.Value?.Text ?? Name, decimalDigitCount, open)).ToArray();
    }

    private static int GetItemCount(InspectedMember member)
    {
        return member.Value is CollectionValue value ? value.ItemCount : 0;
    }
}
