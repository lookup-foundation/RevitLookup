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

using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Changes the values of a member of several objects.
/// </summary>
/// <param name="comparedObjects">The objects of the set with their values.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="memberWriter">The writer of the new values.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="generalSettings">The settings with the units and the format of the numbers.</param>
internal sealed class ComparisonEditor(ComparedObjects comparedObjects, ObjectReader objectReader, MemberWriter memberWriter, OpenObjects openObjects, SettingsFile<GeneralSettings> generalSettings)
{
    /// <summary>
    ///     Reads the value that a person changes.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="rows">The objects that receive the new value.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the member of the first object, the text that writes its value again, and the text of an empty field.
    ///     If the objects have different values, the first text is <see langword="null" />.
    /// </returns>
    public async Task<(InspectedMember Member, string? Text, string? Placeholder)?> ReadAsync(ComparedMemberRow member, IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        var readRows = rows.Where(row => comparedObjects.Comparison.IsRead(row.Index)).ToArray();
        if (!member.CanEdit || readRows.Length == 0)
        {
            return null;
        }

        var values = member.Values.CreateSubset([..readRows.Select(row => row.Index)], [..Enumerable.Range(0, readRows.Length)]);
        var firstMember = values.Frequencies[0].Member;
        var text = values.HasOneValue ? await ReadTextAsync(readRows[0], firstMember, cancellationToken) : null;

        return (firstMember, text, values.IsDifferent ? new Distribution(values, new NumberFormat(generalSettings.Current.DecimalDigitCount)).CountText : firstMember.Value?.Text);
    }

    /// <summary>
    ///     Writes a new value to objects.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="rows">The objects.</param>
    /// <param name="editedMember">The member from the result of <see cref="ReadAsync" />.</param>
    /// <param name="text">The text from the field.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous writing.
    ///     The task result is <see langword="true" /> if the member shows other values; otherwise, <see langword="false" />.
    /// </returns>
    public Task<bool> WriteAsync(ComparedMemberRow member, IReadOnlyList<ItemRow> rows, InspectedMember editedMember, string text, CancellationToken cancellationToken)
    {
        return WriteAsync(member, [..rows.Select(row => (row, editedMember.AddUnit(text, generalSettings.Current.UnitSystem)))], cancellationToken);
    }

    /// <summary>
    ///     Writes the values that objects had before the first change in the window.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="rows">The objects.</param>
    /// <returns>
    ///     A task that represents the asynchronous writing.
    ///     The task result is <see langword="true" /> if the member shows other values; otherwise, <see langword="false" />.
    /// </returns>
    public Task<bool> RestoreAsync(ComparedMemberRow member, IEnumerable<ItemRow> rows)
    {
        return WriteAsync(member, FindOriginalTexts(member, rows), CancellationToken.None);
    }

    /// <summary>
    ///     Finds the objects whose values differ from the ones before the first change in the window.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="rows">The objects.</param>
    /// <returns>The changed objects with the texts that write their previous values again.</returns>
    public IReadOnlyList<(ItemRow Row, string Text)> FindOriginalTexts(ComparedMemberRow member, IEnumerable<ItemRow> rows)
    {
        return member.OriginalTexts is { Count: > 0 } originalTexts
            ? [..rows.Where(row => originalTexts.TryGetValue(row.Index, out var text) && comparedObjects.Comparison.Find(row.Index, member.Values.Key) is { } value && value.Member.EditedText != text).Select(row => (row, originalTexts[row.Index]))]
            : [];
    }

    private async Task<string?> ReadTextAsync(ItemRow row, InspectedMember member, CancellationToken cancellationToken)
    {
        return member.Value is TextValue { IsCut: true } text ? await objectReader.ReadTextAsync(row.ObjectId, member.Path, text.FullLength, cancellationToken) : member.EditedText;
    }

    private async Task<bool> WriteAsync(ComparedMemberRow member, IReadOnlyList<(ItemRow Row, string Text)> changes, CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
        {
            return false;
        }

        var objects = await memberWriter.WriteAsync([..changes.DistinctBy(change => change.Row.ObjectId).Select(change => new MemberChange { ObjectId = change.Row.ObjectId, MemberPath = member.Path, Value = change.Text })], cancellationToken);
        openObjects.Release(objects.Select(item => item.Members[0].Value?.ObjectId).OfType<string>());

        var membersById = objects.ToDictionary(item => item.ObjectId, item => item.Members[0]);

        return Show(member, comparedObjects.Rows.Where(row => membersById.ContainsKey(row.ObjectId)).ToDictionary(row => row.Index, row => membersById[row.ObjectId]));
    }

    private bool Show(ComparedMemberRow member, IReadOnlyDictionary<int, InspectedMember> changedMembers)
    {
        var key = member.Values.Key;
        var previousMembers = changedMembers.Keys.ToDictionary(objectIndex => objectIndex, objectIndex => comparedObjects.Comparison.Find(objectIndex, key)?.Member);
        comparedObjects.Change(key, changedMembers);

        if (comparedObjects.Comparison.Find(key) is not { } values)
        {
            return false;
        }

        member.ShowChange(values, previousMembers);

        return true;
    }
}
