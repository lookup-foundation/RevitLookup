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

using System.Collections;
using System.Globalization;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model;

namespace RevitLookup.Playground.Revit.Scripts;

/// <summary>
///     Reads the objects that a script prints with <c>Dump</c>.
/// </summary>
/// <param name="objects">The open objects of the client.</param>
/// <param name="reader">The reader of the objects.</param>
/// <param name="members">The members of the classes.</param>
/// <param name="maxItemCount">The maximum number of items and members.</param>
/// <param name="maxTextLength">The maximum number of characters in a text if the script selects no members.</param>
/// <remarks>The class reads only the members of the sample. Another object of .NET has only its text.</remarks>
internal sealed class ObjectDumper(OpenObjects objects, ObjectReader reader, ObjectMembers members, int maxItemCount, int maxTextLength)
{
    private static readonly MemberFilter DefaultFilter = new();

    /// <summary>
    ///     Reads an object and its members.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="memberPaths">The paths of the members, or an empty list for the first members of the object.</param>
    /// <returns>The object. If the script selects members of a collection, the result contains the first items.</returns>
    /// <exception cref="ArgumentException">The value or its items don't have one of the members.</exception>
    public ObjectOutput Read(object? value, IReadOnlyList<string> memberPaths)
    {
        var items = value is IEnumerable collection and not string ? collection.Cast<object?>().ToArray() : null;
        var samples = (items?.Take(maxItemCount) ?? [value]).OfType<SampleObject>().ToArray();

        if (memberPaths.Count > 0 && samples.Length == 0 && items is not [])
        {
            throw new ArgumentException($"'{GetText(value)}' is a value without members.");
        }

        return new ObjectOutput
        {
            Value = items is null ? CreateValue(value) : CreateCollection(items),
            MemberPaths = memberPaths.Count > 0 ? memberPaths : null,
            Objects = memberPaths.Count > 0 ? ReadMembers(samples, memberPaths) : items is null ? [..samples.Select(ReadFirstMembers)] : []
        };
    }

    private DumpedObject[] ReadMembers(SampleObject[] samples, IReadOnlyList<string> memberPaths)
    {
        var format = new ValueFormat(maxItemCount, int.MaxValue, UnitSystem.Project);
        DumpedObject[] results = [..samples.Select(sample => new DumpedObject { Path = sample.Key, Members = [..memberPaths.Select(path => reader.Read(Open(sample), path, format))], MemberCount = memberPaths.Count })];

        for (var i = 0; i < memberPaths.Count && results.Length > 0; i++)
        {
            if (results.All(result => result.Members[i].Exception?.Type == typeof(MissingMemberException).FullName))
            {
                throw new ArgumentException(results[0].Members[i].Exception!.Message);
            }
        }

        return results;
    }

    private DumpedObject ReadFirstMembers(SampleObject sample)
    {
        var target = Open(sample);
        var format = new ValueFormat(maxItemCount, maxTextLength, UnitSystem.Project);
        ObjectMember[] availableMembers = [..members.GetMembers(sample).Where(static member => member.Matches(DefaultFilter))];

        return new DumpedObject
        {
            Path = sample.Key,
            Members = [..availableMembers.Take(maxItemCount).Select(member => reader.Read(target, member, format))],
            MemberCount = availableMembers.Length
        };
    }

    private OpenObject Open(SampleObject sample)
    {
        return objects.Open(sample, sample.Name, owner: null);
    }

    private InspectedValue CreateValue(object? value)
    {
        return value switch
        {
            null => new NullValue { Shape = NullShape.Object, Text = GetText(value) },
            SampleObject sample => new ObjectValue { ObjectId = Open(sample).Id, Text = sample.Text, Identity = sample.Identity },
            _ => new TextValue { Text = GetText(value) }
        };
    }

    private CollectionValue CreateCollection(object?[] items)
    {
        return new CollectionValue
        {
            ObjectId = string.Empty,
            ItemCount = items.Length,
            FirstItems = [..items.Take(maxItemCount).Select(GetText)],
            Text = items.Length == 1 ? "1 item" : $"{items.Length} items"
        };
    }

    private static string GetText(object? value)
    {
        return value switch
        {
            null => "null",
            SampleObject sample => sample.Text,
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
        };
    }
}
