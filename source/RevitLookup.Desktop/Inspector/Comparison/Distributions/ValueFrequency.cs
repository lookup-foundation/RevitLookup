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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Comparison.Distributions;

/// <summary>
///     Represents a value of a member with the number of the objects that have it.
/// </summary>
/// <param name="member">The member of the first object with the value.</param>
internal sealed class ValueFrequency(InspectedMember member)
{
    /// <summary>
    ///     Gets the member with the value, the exception, or the state.
    /// </summary>
    /// <remarks>
    ///     <para>The value has no identifier of an object, because the window releases the objects of the values after each response.</para>
    ///     <para>If the texts of two different objects are equal, the value has no <see cref="ObjectValue.Identity" />.</para>
    /// </remarks>
    public InspectedMember Member { get; private set; } = RemoveObjectId(member);

    /// <summary>
    ///     Gets the number of the objects with the value.
    /// </summary>
    public int ObjectCount { get; private set; }

    /// <summary>
    ///     Gets the number, or <see langword="null" /> if the value isn't a finite number.
    /// </summary>
    /// <remarks>A hash code only identifies an object, therefore the property returns <see langword="null" /> for it.</remarks>
    public double? Number { get; } = member.Value switch
    {
        _ when member.Name is nameof(GetHashCode) => null,
        NumberValue number when double.IsFinite(number.Value) => number.Value,
        QuantityValue quantity when double.IsFinite(quantity.Value) => quantity.Value,
        _ => null
    };

    /// <summary>
    ///     Gets the unit of the number, or <see langword="null" /> if the value has no unit.
    /// </summary>
    public string? Unit => (Member.Value as QuantityValue)?.Unit;

    /// <summary>
    ///     Gets the text of the value or the type of the exception, or <see langword="null" /> if the member has neither.
    /// </summary>
    public string? Text => Member.Value?.Text ?? Member.Exception?.Type;

    /// <summary>
    ///     Gets <see cref="Text" /> with all significant digits of the number.
    /// </summary>
    public string? CompleteText => Member.Value?.CompleteText ?? Member.Exception?.Type;

    /// <summary>
    ///     Gets a value indicating whether the text of the value contains numbers that the settings round.
    /// </summary>
    public bool HasDigits => Member.Value is NumberValue or QuantityValue or VectorValue or ObjectValue { Quantity: not null };

    /// <summary>
    ///     Gets a value indicating whether the value opens as an object or a collection.
    /// </summary>
    public bool CanOpen => HasObjects || Member.State is MemberState.Evaluated && Member.Value?.CanOpenByPath is true;

    /// <summary>
    ///     Gets a value indicating whether the value contains objects of Revit.
    /// </summary>
    public bool HasObjects => Member.Value is ObjectValue or ImageValue or CollectionValue { ItemCount: > 0 };

    /// <summary>
    ///     Gets a value indicating whether all objects have the same value.
    /// </summary>
    /// <value><see langword="false" /> if only the texts are equal, for example <c>29 items</c> of two collections.</value>
    public bool IsSame => ObjectCount == 1 || Member.Value is not (ObjectValue { Identity: null } or ImageValue or CollectionValue { ItemCount: > 0 } or TextValue { IsCut: true });

    /// <summary>
    ///     Adds an object with the value.
    /// </summary>
    /// <param name="member">The member of the object.</param>
    public void Add(InspectedMember member)
    {
        ObjectCount++;

        if (Member.Value is ObjectValue { Identity: { } identity } value && member.Value is ObjectValue other && other.Identity != identity)
        {
            Member = Member with { Value = value with { Identity = null } };
        }
    }

    /// <summary>
    ///     Adds objects with the value.
    /// </summary>
    /// <param name="count">The number of the objects.</param>
    public void Add(int count)
    {
        ObjectCount += count;
    }

    private static InspectedMember RemoveObjectId(InspectedMember member)
    {
        return member.Value switch
        {
            ObjectValue value => member with { Value = value with { ObjectId = string.Empty } },
            ImageValue value => member with { Value = value with { ObjectId = string.Empty } },
            CollectionValue value => member with { Value = value with { ObjectId = string.Empty } },
            _ => member
        };
    }
}
