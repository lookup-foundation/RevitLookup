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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Contains the values of the members of several objects.
/// </summary>
/// <param name="objectCount">The number of the objects in the set.</param>
/// <remarks>
///     A set can contain hundreds of thousands of objects, therefore the values belong to the members, and equal values occupy the memory only once.
///     The comparison contains only the members that each read object has.
/// </remarks>
internal sealed class ObjectComparison(int objectCount)
{
    private readonly List<ComparedMember> _members = [];
    private readonly Dictionary<MemberKey, ComparedMember> _membersByKey = [];
    private readonly InspectedObject?[] _objects = new InspectedObject?[objectCount];

    /// <summary>
    ///     The members of the last object in the order of the response.
    /// </summary>
    private ComparedMember?[] _lastMembers = [];

    /// <summary>
    ///     Gets the number of the objects in the set.
    /// </summary>
    public int ObjectCount => objectCount;

    /// <summary>
    ///     Gets the members that the comparison contains in addition to the public instance members.
    /// </summary>
    public MemberFilter Filter { get; init; } = new();

    /// <summary>
    ///     Gets the number of the objects with their values.
    /// </summary>
    public int ReadCount { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether some of the objects have other members.
    /// </summary>
    public bool HasOtherMembers { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the text of an object or of a value depends on the units.
    /// </summary>
    public bool HasQuantities => _members.Exists(static member => member.Frequencies.Any(static frequency => frequency.Member.Value?.HasUnits is true)) || Array.Exists(_objects, static inspectedObject => inspectedObject?.Quantity is not null);

    /// <summary>
    ///     Gets the members that each read object has, in the order of the first object.
    /// </summary>
    /// <remarks>The <see href="https://help.autodesk.com/cloudhelp/2014/ENU/Revit/files/GUID-A764EA7A-FE26-469B-857C-F3A70812FC34.htm">Properties palette</see> of Revit also shows only the common properties of the selected elements.</remarks>
    public IReadOnlyList<ComparedMember> Members => _members;

    /// <summary>
    ///     Determines whether the comparison contains the members that a filter selects.
    /// </summary>
    /// <param name="filter">The members that a person selected.</param>
    /// <returns><see langword="true" /> if <see cref="Filter" /> also selects these members; otherwise, <see langword="false" />.</returns>
    public bool Contains(MemberFilter filter)
    {
        return (Filter.IncludeFields || !filter.IncludeFields)
               && (Filter.IncludePrivateMembers || !filter.IncludePrivateMembers)
               && (Filter.IncludeRootMembers || !filter.IncludeRootMembers)
               && (Filter.IncludeStaticMembers || !filter.IncludeStaticMembers);
    }

    /// <summary>
    ///     Determines whether the comparison contains the values of an object.
    /// </summary>
    /// <param name="objectIndex">The index of the object in the set.</param>
    /// <returns><see langword="true" /> if Revit returned the values; otherwise, <see langword="false" />.</returns>
    public bool IsRead(int objectIndex)
    {
        return _objects[objectIndex] is not null;
    }

    /// <summary>
    ///     Gets the description of an object.
    /// </summary>
    /// <param name="objectIndex">The index of the object in the set.</param>
    /// <returns>The description, or <see langword="null" /> if Revit hasn't returned the values of the object.</returns>
    public InspectedObject? GetObject(int objectIndex)
    {
        return _objects[objectIndex];
    }

    /// <summary>
    ///     Finds the values of a member.
    /// </summary>
    /// <param name="key">The identifier of the member in the set.</param>
    /// <returns>The values, or <see langword="null" /> if a read object has no such member.</returns>
    public ComparedMember? Find(MemberKey key)
    {
        return _membersByKey.GetValueOrDefault(key);
    }

    /// <summary>
    ///     Finds the value of a member of one object.
    /// </summary>
    /// <param name="objectIndex">The index of the object in the set.</param>
    /// <param name="key">The identifier of the member in the set.</param>
    /// <returns>The value, or <see langword="null" /> if Revit hasn't returned it.</returns>
    public ValueFrequency? Find(int objectIndex, MemberKey key)
    {
        return IsRead(objectIndex) && Find(key) is { } member ? member.Frequencies[member.GetValueIndex(objectIndex)] : null;
    }

    /// <summary>
    ///     Finds an object whose class all read objects have.
    /// </summary>
    /// <returns>The first object, or <see langword="null" /> if the objects have different classes or Revit hasn't returned them.</returns>
    public InspectedObject? FindCommonObject()
    {
        return Array.Find(_objects, static inspectedObject => inspectedObject is not null) is { } firstObject && Array.TrueForAll(_objects, inspectedObject => inspectedObject is null || inspectedObject.Type == firstObject.Type) ? firstObject : null;
    }

    /// <summary>
    ///     Adds the values of an object.
    /// </summary>
    /// <param name="objectIndex">The index of the object in the set.</param>
    /// <param name="inspectedObject">The description of the object.</param>
    /// <param name="members">The members with their values.</param>
    public void Add(int objectIndex, InspectedObject inspectedObject, IReadOnlyList<InspectedMember> members)
    {
        if (IsRead(objectIndex))
        {
            return;
        }

        var objectMembers = new ComparedMember?[members.Count];
        for (var position = 0; position < members.Count; position++)
        {
            var member = members[position];
            var comparedMember = position < _lastMembers.Length && _lastMembers[position] is { } lastMember && lastMember.IsSame(member) ? lastMember : FindOrAdd(member);

            comparedMember?.Add(objectIndex, member);
            objectMembers[position] = comparedMember;
        }

        _lastMembers = objectMembers;
        _objects[objectIndex] = inspectedObject;
        ReadCount++;
        RemoveOtherMembers();
    }

    /// <summary>
    ///     Replaces the values of a member that a person changed.
    /// </summary>
    /// <param name="key">The identifier of the member in the set.</param>
    /// <param name="changedMembers">The member with its new value for the index of each changed object.</param>
    /// <remarks>Revit returns the values of the unread objects later.</remarks>
    public void Change(MemberKey key, IReadOnlyDictionary<int, InspectedMember> changedMembers)
    {
        if (Find(key) is not { } member)
        {
            return;
        }

        var changedMember = member.CreateChanged(Enumerable.Range(0, objectCount).Where(IsRead), changedMembers);
        _members[_members.IndexOf(member)] = changedMember;
        _membersByKey[key] = changedMember;
        _lastMembers = [.._lastMembers.Select(lastMember => lastMember == member ? changedMember : lastMember)];
    }

    /// <summary>
    ///     Creates the comparison of a part of the objects.
    /// </summary>
    /// <param name="objectIndexes">The indexes of the objects. The position in the list is the index of the object in the part.</param>
    /// <returns>An <see cref="ObjectComparison" /> with the values of these objects.</returns>
    /// <remarks>Revit receives no request. An object without values has none in the part either.</remarks>
    public ObjectComparison CreateSubset(IReadOnlyList<int> objectIndexes)
    {
        int[] readPositions = [..Enumerable.Range(0, objectIndexes.Count).Where(position => IsRead(objectIndexes[position]))];
        var subset = new ObjectComparison(objectIndexes.Count) { Filter = Filter, ReadCount = readPositions.Length, HasOtherMembers = HasOtherMembers };
        for (var position = 0; position < objectIndexes.Count; position++)
        {
            subset._objects[position] = _objects[objectIndexes[position]];
        }

        foreach (var member in Members)
        {
            var subsetMember = member.CreateSubset(objectIndexes, readPositions);
            subset._members.Add(subsetMember);
            subset._membersByKey.Add(subsetMember.Key, subsetMember);
        }

        return subset;
    }

    private ComparedMember? FindOrAdd(InspectedMember member)
    {
        var key = ComparedMember.CreateKey(member);
        if (_membersByKey.TryGetValue(key, out var comparedMember))
        {
            return comparedMember;
        }

        if (ReadCount > 0)
        {
            HasOtherMembers = true;
            return null;
        }

        comparedMember = new ComparedMember(RemoveValue(member), objectCount);
        _members.Add(comparedMember);
        _membersByKey.Add(key, comparedMember);

        return comparedMember;
    }

    private void RemoveOtherMembers()
    {
        foreach (var member in _members.Where(member => member.ObjectCount < ReadCount).ToArray())
        {
            _members.Remove(member);
            _membersByKey.Remove(member.Key);
            HasOtherMembers = true;
        }
    }

    private static InspectedMember RemoveValue(InspectedMember member)
    {
        return member with
        {
            State = member.State is MemberState.Evaluated or MemberState.Failed ? MemberState.Pending : member.State,
            Value = null,
            Exception = null,
            ComputationMilliseconds = null,
            AllocatedBytes = null
        };
    }
}
