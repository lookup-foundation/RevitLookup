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
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Comparison.Distributions;

/// <summary>
///     Contains the values of one member of several objects.
/// </summary>
/// <remarks>Equal values occupy the memory only once.</remarks>
internal sealed class ComparedMember
{
    private readonly List<ValueFrequency> _frequencies = [];
    private readonly int _maxObjectCount;
    private readonly Dictionary<ValueKey, int> _valueIndexes = [];
    private int _lastObjectIndex = -1;

    /// <summary>
    ///     The index of the value of each object, or <see langword="null" /> while all objects have the same value.
    /// </summary>
    private int[]? _objectValueIndexes;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ComparedMember" /> class.
    /// </summary>
    /// <param name="declaration">The member without a value.</param>
    /// <param name="maxObjectCount">The number of the objects in the set.</param>
    public ComparedMember(InspectedMember declaration, int maxObjectCount)
    {
        _maxObjectCount = maxObjectCount;
        Declaration = declaration;
        Key = CreateKey(declaration);
    }

    /// <summary>
    ///     Gets the member without a value.
    /// </summary>
    public InspectedMember Declaration { get; }

    /// <summary>
    ///     Gets the identifier of the member among the members of the set.
    /// </summary>
    public MemberKey Key { get; }

    /// <summary>
    ///     Gets the number of the objects with the member.
    /// </summary>
    public int ObjectCount { get; private set; }

    /// <summary>
    ///     Gets the different values in the order in which Revit returned them.
    /// </summary>
    public IReadOnlyList<ValueFrequency> Frequencies => _frequencies;

    /// <summary>
    ///     Gets a value indicating whether the texts of the values are different.
    /// </summary>
    public bool IsDifferent => _frequencies.Count > 1;

    /// <summary>
    ///     Gets a value indicating whether all objects have the same value.
    /// </summary>
    /// <value><see langword="false" /> if the values are different, or if only their texts are equal.</value>
    public bool HasOneValue => _frequencies is [{ IsSame: true }];

    /// <summary>
    ///     Gets a value indicating whether a value contains objects of Revit.
    /// </summary>
    public bool HasObjects { get; private set; }

    /// <summary>
    ///     Creates the identifier of a member among the members of a set.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The identifier. Elements of different classes have the same parameter, therefore the identifier of a parameter has no class.</returns>
    public static MemberKey CreateKey(InspectedMember member)
    {
        return member.Kind is MemberKind.Parameter ? member.Key with { DeclaringType = string.Empty } : member.Key;
    }

    /// <summary>
    ///     Determines whether a member of the next object has the same identifier.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the member certainly has the same identifier; <see langword="false" /> if only <see cref="CreateKey" /> determines it.</returns>
    /// <remarks>The members of the objects of one class have the same order, and the comparison of the names creates no text.</remarks>
    public bool IsSame(InspectedMember member)
    {
        return member.Kind == Declaration.Kind
               && member.Parameters is null or { Count: 0 }
               && Declaration.Parameters is null or { Count: 0 }
               && member.Name == Declaration.Name
               && member.BuiltInParameter == Declaration.BuiltInParameter
               && member.Guid == Declaration.Guid
               && (member.Kind is MemberKind.Parameter || member.DeclaringType == Declaration.DeclaringType);
    }

    /// <summary>
    ///     Adds the value of an object.
    /// </summary>
    /// <param name="objectIndex">The index of the object in the set.</param>
    /// <param name="member">The member with its value, its exception, or its state.</param>
    /// <remarks>If an object has several members with one name, the first of them has the value.</remarks>
    public void Add(int objectIndex, InspectedMember member)
    {
        if (_lastObjectIndex == objectIndex)
        {
            return;
        }

        var key = ValueKey.Create(member);
        if (!_valueIndexes.TryGetValue(key, out var valueIndex))
        {
            valueIndex = AddValue(key, new ValueFrequency(Declaration with { State = member.State, Value = member.Value, Exception = member.Exception }));
        }

        _frequencies[valueIndex].Add(member);
        Add(objectIndex, valueIndex);
    }

    /// <summary>
    ///     Finds the value of an object.
    /// </summary>
    /// <param name="objectIndex">The index of an object that has the member.</param>
    /// <returns>The index of the value in <see cref="Frequencies" />.</returns>
    public int GetValueIndex(int objectIndex)
    {
        return _objectValueIndexes?[objectIndex] ?? 0;
    }

    /// <summary>
    ///     Creates the same member of a set that Revit hasn't read.
    /// </summary>
    /// <param name="maxObjectCount">The number of the objects in the set.</param>
    /// <returns>A <see cref="ComparedMember" /> with one pending value and without an object.</returns>
    public ComparedMember CreateUnread(int maxObjectCount)
    {
        var unread = new ComparedMember(Declaration, maxObjectCount);
        unread._frequencies.Add(new ValueFrequency(Declaration));

        return unread;
    }

    /// <summary>
    ///     Creates the values of a part of the objects.
    /// </summary>
    /// <param name="objectIndexes">The indexes of the objects. The position in the list is the index of the object in the part.</param>
    /// <param name="readPositions">The positions of the objects with a value in the list.</param>
    /// <returns>A <see cref="ComparedMember" /> with the values of these objects.</returns>
    public ComparedMember CreateSubset(IReadOnlyList<int> objectIndexes, int[] readPositions)
    {
        var subset = new ComparedMember(Declaration, objectIndexes.Count);
        if (_objectValueIndexes is not { } objectValueIndexes)
        {
            subset.AddValue(_valueIndexes.Keys.Single(), new ValueFrequency(_frequencies[0].Member));
            subset.ObjectCount = readPositions.Length;
            subset._frequencies[0].Add(readPositions.Length);

            return subset;
        }

        var keys = new ValueKey[_frequencies.Count];
        foreach (var (key, valueIndex) in _valueIndexes)
        {
            keys[valueIndex] = key;
        }

        var subsetValueIndexes = new int?[_frequencies.Count];
        foreach (var position in readPositions)
        {
            var valueIndex = objectValueIndexes[objectIndexes[position]];
            var subsetValueIndex = subsetValueIndexes[valueIndex] ??= subset.AddValue(keys[valueIndex], new ValueFrequency(_frequencies[valueIndex].Member));
            subset._frequencies[subsetValueIndex].Add(1);
            subset.Add(position, subsetValueIndex);
        }

        return subset;
    }

    /// <summary>
    ///     Creates the values after a change of some objects.
    /// </summary>
    /// <param name="objectIndexes">The indexes of the objects with the member.</param>
    /// <param name="changedMembers">The member with its new value for the index of each changed object.</param>
    /// <returns>A <see cref="ComparedMember" /> with the values of these objects.</returns>
    public ComparedMember CreateChanged(IEnumerable<int> objectIndexes, IReadOnlyDictionary<int, InspectedMember> changedMembers)
    {
        var changed = new ComparedMember(Declaration, _maxObjectCount);
        foreach (var objectIndex in objectIndexes)
        {
            changed.Add(objectIndex, changedMembers.TryGetValue(objectIndex, out var changedMember) ? changedMember : _frequencies[GetValueIndex(objectIndex)].Member);
        }

        return changed;
    }

    private int AddValue(ValueKey key, ValueFrequency frequency)
    {
        var valueIndex = _frequencies.Count;
        _frequencies.Add(frequency);
        HasObjects |= frequency.HasObjects;
        _valueIndexes.Add(key, valueIndex);

        // The array contains zeros, and the objects before this one have the first value
        if (valueIndex == 1)
        {
            _objectValueIndexes = new int[_maxObjectCount];
        }

        return valueIndex;
    }

    private void Add(int objectIndex, int valueIndex)
    {
        _objectValueIndexes?[objectIndex] = valueIndex;
        _lastObjectIndex = objectIndex;
        ObjectCount++;
    }
}
