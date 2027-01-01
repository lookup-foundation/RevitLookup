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
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.BottomPanel.Events.Arguments;

/// <summary>
///     Represents a value of the arguments that a person can open.
/// </summary>
/// <param name="member">The member with the value.</param>
/// <param name="name">The name of the open value.</param>
/// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
/// <param name="open">The function that opens an object or a collection.</param>
internal sealed partial class EventValue(InspectedMember member, string name, int? decimalDigitCount, Action<InspectorTarget> open)
{
    /// <summary>
    ///     Gets the data for the view of the value.
    /// </summary>
    public MemberContent Content => new(member, OpenCommand, decimalDigitCount);

    /// <summary>
    ///     Gets a value indicating whether the window waits for the value.
    /// </summary>
    public bool IsPending => member.State is MemberState.Pending;

    private bool CanOpen => member.Value is ObjectValue or ImageValue or CollectionValue { ItemCount: > 0 };

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open()
    {
        switch (member.Value)
        {
            case ObjectValue or ImageValue:
                open(new ObjectTarget { ObjectId = member.Value.ObjectId!, Name = name });
                break;
            case CollectionValue value:
                open(new CollectionTarget { ObjectId = value.ObjectId, Name = string.Create(CultureInfo.InvariantCulture, $"{name} ({value.ItemCount:N0})") });
                break;
        }
    }
}
