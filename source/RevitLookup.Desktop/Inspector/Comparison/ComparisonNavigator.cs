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
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Opens the objects, the parts, and the values of a set as the next steps of the breadcrumbs.
/// </summary>
/// <param name="set">The set.</param>
/// <param name="comparedObjects">The objects of the set with their values.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="session">The session with the open documents.</param>
/// <param name="open">A function that opens the next steps. The second argument is <see langword="true" /> for a new window.</param>
internal sealed class ComparisonNavigator(ItemsTarget set, ComparedObjects comparedObjects, ObjectReader objectReader, OpenObjects openObjects, RevitSession session, Action<IReadOnlyList<InspectorTarget>, bool> open)
{
    /// <summary>
    ///     Opens an object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the object in a new window; otherwise, <see langword="false" />.</param>
    public void OpenObject(ItemRow row, bool isNewWindow)
    {
        open([CreateObject(row)], isNewWindow);
    }

    /// <summary>
    ///     Opens several objects as a set.
    /// </summary>
    /// <param name="rows">The objects.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the objects in a new window; otherwise, <see langword="false" />.</param>
    public void OpenObjects(IReadOnlyList<ItemRow> rows, bool isNewWindow)
    {
        OpenPart(rows, string.Create(CultureInfo.InvariantCulture, $"{rows.Count:N0} objects"), comparedObjects.NextComparison, isNewWindow);
    }

    /// <summary>
    ///     Opens a part of the objects.
    /// </summary>
    /// <param name="name">The name of the part.</param>
    /// <param name="contains">The function that determines whether the part contains the object with an index.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the objects in a new window; otherwise, <see langword="false" />.</param>
    public void OpenPart(string name, Func<int, bool> contains, bool isNewWindow)
    {
        OpenPart(name, contains, comparedObjects.Comparison, isNewWindow);
    }

    /// <summary>
    ///     Opens the objects that have one of several values.
    /// </summary>
    /// <param name="member">The member with the values.</param>
    /// <param name="values">The values.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the objects in a new window; otherwise, <see langword="false" />.</param>
    public void Filter(ComparedMemberRow member, ValueGroup values, bool isNewWindow)
    {
        Filter(member, values, comparedObjects.Comparison, isNewWindow);
    }

    /// <summary>
    ///     Creates the function that opens the objects with one of several values.
    /// </summary>
    /// <param name="member">The member with the values.</param>
    /// <param name="values">The values.</param>
    /// <returns>The function, or <see langword="null" /> if every object of the set has one of the values. The argument is <see langword="true" /> for a new window.</returns>
    public Action<bool>? CreateFilter(ComparedMemberRow member, ValueGroup values)
    {
        return values.ObjectCount < comparedObjects.Comparison.ObjectCount ? isNewWindow => Filter(member, values, isNewWindow) : null;
    }

    /// <summary>
    ///     Opens the objects that have the same value as an object.
    /// </summary>
    /// <param name="member">The member with the value.</param>
    /// <param name="value">The value.</param>
    public void FilterByValue(ComparedMemberRow member, ValueFrequency value)
    {
        var comparison = comparedObjects.FindComparison(member, value);
        var valueIndex = comparison.Find(member.Values.Key)!.Frequencies.Index().First(frequency => frequency.Item == value).Index;

        Filter(member, new ValueGroup { Text = member.Distribution.FormatValue(value), ObjectCount = value.ObjectCount, ValueIndexes = [valueIndex] }, comparison, isNewWindow: false);
    }

    /// <summary>
    ///     Opens the values that a member of all objects returns.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the values in a new window; otherwise, <see langword="false" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    /// <remarks>
    ///     <para>If the objects have the same value, the next step is this value. Otherwise, the next step is the set of the different objects.</para>
    ///     <para>The parameters of several elements open as a comparison of the parameters.</para>
    /// </remarks>
    public async Task OpenValuesAsync(ComparedMemberRow member, bool isNewWindow, CancellationToken cancellationToken)
    {
        var values = member.Values;
        ItemRow[] owners = [..comparedObjects.Rows.Where(row => comparedObjects.Comparison.IsRead(row.Index) && values.Frequencies[values.GetValueIndex(row.Index)] is var value && (values.HasObjects ? value.HasObjects : value.CanOpen))];

        if (owners.Length == 0)
        {
            return;
        }

        if (owners.Select(row => values.GetValueIndex(row.Index)).Distinct().ToArray() is [var valueIndex] && values.Frequencies[valueIndex].IsSame)
        {
            await OpenValueAsync(owners[0], member, hasObject: false, isNewWindow, cancellationToken);
            return;
        }

        var parameters = await FindParametersAsync(owners[0], member, cancellationToken);
        open([parameters.Count == 0 ? CreateValues(owners, member) : CreateParameters([..comparedObjects.Rows.Where(row => !comparedObjects.Comparison.IsRead(row.Index)).Union(owners).OrderBy(row => row.Index)], member, parameters)], isNewWindow);
    }

    /// <summary>
    ///     Opens the value of an object together with the object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="member">The member with the value.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the value in a new window; otherwise, <see langword="false" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    public Task OpenValueAsync(ItemRow row, ComparedMemberRow member, bool isNewWindow, CancellationToken cancellationToken)
    {
        return OpenValueAsync(row, member, hasObject: true, isNewWindow, cancellationToken);
    }

    private void Filter(ComparedMemberRow member, ValueGroup values, ObjectComparison comparison, bool isNewWindow)
    {
        var comparedMember = comparison.Find(member.Values.Key)!;
        var valueIndexes = values.ValueIndexes.ToHashSet();

        OpenPart($"{member.Name}: {values.Text}", index => comparison.IsRead(index) && valueIndexes.Contains(comparedMember.GetValueIndex(index)), comparison, isNewWindow);
    }

    private void OpenPart(string name, Func<int, bool> contains, ObjectComparison comparison, bool isNewWindow)
    {
        ItemRow[] rows = [..comparedObjects.Rows.Where(row => contains(row.Index))];

        OpenPart(rows, string.Create(CultureInfo.InvariantCulture, $"{name} ({rows.Length:N0})"), comparison, isNewWindow);
    }

    private void OpenPart(IReadOnlyList<ItemRow> rows, string name, ObjectComparison comparison, bool isNewWindow)
    {
        switch (rows)
        {
            case []:
                break;
            case [{ Item: { } item } row]:
                open([new ObjectTarget { ObjectId = row.ObjectId, Name = InspectorTarget.GetName(item) }], isNewWindow);
                break;
            default:
                open([CreatePart(rows, name, comparison)], isNewWindow);
                break;
        }
    }

    /// <summary>
    ///     Reads a value of an object and opens it.
    /// </summary>
    /// <remarks>The comparison contains no identifiers of the values.</remarks>
    private async Task OpenValueAsync(ItemRow row, ComparedMemberRow member, bool hasObject, bool isNewWindow, CancellationToken cancellationToken)
    {
        if (row.Item is not { } item)
        {
            return;
        }

        var documentId = item.Element?.DocumentId;
        var valueIds = Array.Empty<string>();

        try
        {
            var value = (await objectReader.ReadAsync(row.ObjectId, [member.Path], cancellationToken))[0];
            valueIds = value.Value?.ObjectId is { } valueId ? [valueId] : [];
            var target = InspectorTarget.Create(value, code: null, CopiedObject.Create(item, session, documentId, hasPath: false, source: null));

            if (target is null)
            {
                var inspectedObject = await objectReader.OpenAsync($"{item.Path}.{member.Path}", documentId, cancellationToken);
                valueIds = [inspectedObject.ObjectId];
                target = new ObjectTarget { ObjectId = inspectedObject.ObjectId, Name = member.Name };
            }

            target = target with { DocumentId = documentId };
            open(hasObject ? [CreateObject(row), target] : [target], isNewWindow);
        }
        finally
        {
            openObjects.Release(valueIds);
        }
    }

    private ObjectTarget CreateObject(ItemRow row)
    {
        var isCollection = set is CollectionTarget;

        return new ObjectTarget
        {
            ObjectId = row.ObjectId,
            Name = row.Item is { } item ? InspectorTarget.GetName(item) : row.Name,
            DocumentId = row.Item?.Element?.DocumentId,
            Code = isCollection ? set.Code?.CreateItem(row.Index, collection: null) : null,
            Path = isCollection ? row.GetPath(set.Path) : null
        };
    }

    private SelectionTarget CreatePart(IReadOnlyList<ItemRow> rows, string name, ObjectComparison comparison)
    {
        var canReuse = IsCurrent(comparison) && !comparison.HasOtherMembers && rows.All(row => comparison.IsRead(row.Index));

        return new SelectionTarget
        {
            SelectedIds = [..rows.Select(row => row.ObjectId)],
            Name = name,
            IsFiltered = true,
            Comparison = canReuse ? comparison.CreateSubset([..rows.Select(row => row.Index)]) : null,
            Parameters = (set as SelectionTarget)?.Parameters
        };
    }

    /// <summary>
    ///     Creates the step with the objects that a member returns.
    /// </summary>
    /// <remarks>The step joins the objects of all values into one set and contains each of them once.</remarks>
    private static ValuesTarget CreateValues(IReadOnlyList<ItemRow> owners, ComparedMemberRow member)
    {
        return new ValuesTarget
        {
            OwnerIds = [..owners.Select(row => row.ObjectId)],
            MemberName = member.Name,
            MemberPath = member.Path,
            Name = member.Name,
            Signature = member.Signature,
            HasItems = member.Values.Frequencies.Any(frequency => frequency.Member.Value is CollectionValue)
        };
    }

    /// <summary>
    ///     Creates the step that compares only the parameters.
    /// </summary>
    private SelectionTarget CreateParameters(IReadOnlyList<ItemRow> rows, ComparedMemberRow member, IReadOnlySet<MemberKey> parameters)
    {
        var comparison = comparedObjects.Comparison;
        var canReuse = IsCurrent(comparison) && (!comparison.HasOtherMembers || comparison.ObjectCount == rows.Count);

        return new SelectionTarget
        {
            SelectedIds = [..rows.Select(row => row.ObjectId)],
            Name = member.Name,
            Signature = member.Signature,
            IsFiltered = true,
            Comparison = canReuse ? comparison.CreateSubset([..rows.Select(row => row.Index)]) : null,
            Parameters = parameters
        };
    }

    /// <summary>
    ///     Finds the parameters that a member of an element returns.
    /// </summary>
    /// <returns>The parameters, or an empty set if the member returns other objects.</returns>
    private async Task<IReadOnlySet<MemberKey>> FindParametersAsync(ItemRow row, ComparedMemberRow member, CancellationToken cancellationToken)
    {
        var value = (await objectReader.ReadAsync(row.ObjectId, [member.Path], cancellationToken))[0].Value;

        try
        {
            if (value is not CollectionValue { ObjectId: var collectionId })
            {
                return new HashSet<MemberKey>();
            }

            await objectReader.DescribeAsync([collectionId], cancellationToken);

            return (await objectReader.GetParametersAsync(collectionId, cancellationToken)).Select(ComparedMember.CreateKey).ToHashSet();
        }
        finally
        {
            openObjects.Release(value?.ObjectId is { } valueId ? [valueId] : []);
        }
    }

    /// <summary>
    ///     Determines whether the next step can reuse values. Otherwise, the next step reads them again.
    /// </summary>
    private bool IsCurrent(ObjectComparison comparison)
    {
        return comparison == comparedObjects.NextComparison;
    }
}
