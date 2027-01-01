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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the texts and the picture of the pane.
/// </summary>
internal sealed record DetailsContent
{
    private DetailsContent()
    {
    }

    /// <summary>
    ///     Gets the name of the object or the member.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    ///     Gets the full name of the type or the declaration of the member.
    /// </summary>
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>
    ///     Gets the explanation of a rule, an updater, a service, or a schema, or <see langword="null" />.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    ///     Gets the reason why the member has no value, or <see langword="null" />.
    /// </summary>
    public string? Explanation { get; init; }

    /// <summary>
    ///     Gets the picture, or <see langword="null" />.
    /// </summary>
    public Picture? Picture { get; init; }

    /// <summary>
    ///     Gets the identifier of the object with the <see cref="Actions" />, or <see langword="null" />.
    /// </summary>
    public string? ObjectId { get; init; }

    /// <summary>
    ///     Gets the commands of the object that have no keys.
    /// </summary>
    public IReadOnlyList<ObjectAction> Actions { get; init; } = [];

    /// <summary>
    ///     Gets the named values that describe the object or the member.
    /// </summary>
    public IReadOnlyList<NamedValue> Values { get; init; } = [];

    /// <summary>
    ///     Gets the number as a length, an area, a volume, and an angle, or the coordinates of a point as lengths, in the selected units.
    /// </summary>
    public IReadOnlyList<NamedValue> Conversions { get; init; } = [];

    /// <summary>
    ///     Gets the time and the memory of the evaluation.
    /// </summary>
    public IReadOnlyList<NamedValue> Performance { get; init; } = [];

    /// <summary>
    ///     Gets the charts of a set.
    /// </summary>
    public IReadOnlyList<ChartCard> Charts { get; init; } = [];

    /// <summary>
    ///     Gets the command that shows all charts of a set, or <see langword="null" />.
    /// </summary>
    public IRelayCommand? ShowChartsCommand { get; init; }

    /// <summary>
    ///     Creates a <see cref="DetailsContent" /> for a subject.
    /// </summary>
    /// <param name="subject">The subject.</param>
    /// <param name="supplement">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <param name="numberFormat">The format of the numbers.</param>
    /// <returns>The <see cref="DetailsContent" />.</returns>
    public static DetailsContent Create(DetailsSubject subject, DetailsSupplement? supplement, NumberFormat numberFormat)
    {
        return subject switch
        {
            MemberSubject member => Create(member, supplement, numberFormat),
            ObjectSubject { ItemName: { } name } item => Create(name, supplement?.Object ?? item.Object, item.ConvertibleNumber, supplement, numberFormat),
            ObjectSubject item => Create(supplement?.Object ?? item.Object, supplement, numberFormat),
            CollectionSubject collection => Create(collection.Target, supplement, numberFormat),
            SetSubject set => Create(set.Overview),
            ComparedMemberSubject member => Create(member, numberFormat)
        };
    }

    private static DetailsContent Create(MemberSubject subject, DetailsSupplement? supplement, NumberFormat numberFormat)
    {
        return new DetailsContent
        {
            Title = subject.Declaration.DisplayName,
            Subtitle = subject.Member.Signature,
            Explanation = ValueFormatter.Explain(subject.Member, subject.IsTransactionRequired),
            Picture = CreatePicture(subject.Member, supplement, numberFormat),
            Values = MemberValues.Create(subject, supplement, numberFormat).ToArray(),
            Conversions = MemberValues.CreateConversions(subject.Member.Value, subject.ConvertibleNumber, supplement, numberFormat).ToArray(),
            Performance = MemberValues.CreatePerformance(subject.Member).ToArray()
        };
    }

    private static DetailsContent Create(string itemName, InspectedObject item, double? convertibleNumber, DetailsSupplement? supplement, NumberFormat numberFormat)
    {
        if (item.Exception is { } exception)
        {
            return new DetailsContent { Title = itemName, Values = MemberValues.CreateException(exception).ToArray() };
        }

        return Create(item, supplement, numberFormat) with
        {
            Title = itemName,
            Picture = CreatePicture(item, supplement, numberFormat) ?? Picture.Create(item.Value, fullText: null, numberFormat),
            Values =
            [
                .. item.Value is { } value ? MemberValues.CreateValue(value, DetailsSupplement.Empty, numberFormat) : [],
                .. item.Value is CollectionValue ? [] : CreateCount(item),
                .. CreateBaseTypes(item),
                .. ShapeValues.Create(item, supplement, numberFormat)
            ],
            Conversions = MemberValues.CreateConversions(item.Value, convertibleNumber, supplement, numberFormat).ToArray()
        };
    }

    private static DetailsContent Create(InspectedObject inspectedObject, DetailsSupplement? supplement, NumberFormat numberFormat)
    {
        return new DetailsContent
        {
            Title = inspectedObject.Name,
            Subtitle = CSharpTypeName.Format(inspectedObject.Type),
            Summary = string.IsNullOrWhiteSpace(inspectedObject.Summary) ? null : inspectedObject.Summary,
            Picture = CreatePicture(inspectedObject, supplement, numberFormat),
            ObjectId = inspectedObject.ObjectId,
            Actions = inspectedObject.Actions.Where(action => action.Shortcut is null).ToArray(),
            Values =
            [
                .. CreateDescription(inspectedObject, numberFormat),
                .. CreateCount(inspectedObject),
                .. CreateBaseTypes(inspectedObject),
                .. ShapeValues.Create(inspectedObject, supplement, numberFormat)
            ]
        };
    }

    private static DetailsContent Create(InspectorTarget target, DetailsSupplement? supplement, NumberFormat numberFormat)
    {
        return supplement?.Object is { } collection
            ? Create(collection, supplement, numberFormat) with { Title = target.Name }
            : new DetailsContent { Title = target.Name, Subtitle = (target as ItemsTarget)?.Signature ?? string.Empty };
    }

    private static DetailsContent Create(SetOverview set)
    {
        return new DetailsContent
        {
            Title = set.Name,
            Subtitle = set.Signature ?? (set.Type is null ? string.Empty : CSharpTypeName.Format(set.Type)),
            Summary = string.IsNullOrWhiteSpace(set.Summary) ? null : set.Summary,
            Values = MemberValues.Create(set).ToArray(),
            Charts = set.Charts,
            ShowChartsCommand = set.ShowChartsCommand
        };
    }

    private static DetailsContent Create(ComparedMemberSubject subject, NumberFormat numberFormat)
    {
        var values = subject.Row.Values;

        return new DetailsContent
        {
            Title = subject.Row.Name,
            Subtitle = subject.Row.Signature,
            Picture = values.IsDifferent ? subject.Row.Chart is { } chart ? new DistributionPicture(chart) : null : Picture.Create(values.Frequencies[0].Member, fullText: null, numberFormat),
            Values = MemberValues.Create(subject, numberFormat).ToArray()
        };
    }

    private static Picture? CreatePicture(InspectedMember member, DetailsSupplement? supplement, NumberFormat numberFormat)
    {
        return supplement switch
        {
            { Preview: { } preview, Object: { } value } => Picture.Create(preview, value, numberFormat),
            null when member.Value is ImageValue => new PendingPicture(PreviewKind.Image),
            _ => Picture.Create(member, supplement?.Text, numberFormat)
        };
    }

    private static Picture? CreatePicture(InspectedObject inspectedObject, DetailsSupplement? supplement, NumberFormat numberFormat)
    {
        return supplement switch
        {
            { Preview: { } preview } => Picture.Create(preview, inspectedObject, numberFormat),
            null when inspectedObject.PreviewKind is { } kind and not PreviewKind.UnknownFutureValue => new PendingPicture(kind),
            _ => null
        };
    }

    private static IEnumerable<NamedValue> CreateDescription(InspectedObject inspectedObject, NumberFormat numberFormat)
    {
        return inspectedObject switch
        {
            { Element: not null } => [],
            { Key: not null, Value: { } value } => value is CollectionValue ? [] : MemberValues.CreateValue(value, DetailsSupplement.Empty, numberFormat),
            { Description: { Length: > 0 } description } => [MemberValues.CreateRounded("Value", description, numberFormat.RoundEnd(inspectedObject.Quantity, description))],
            _ => []
        };
    }

    private static IEnumerable<NamedValue> CreateCount(InspectedObject inspectedObject)
    {
        return inspectedObject.ItemCount is { } itemCount ? [new NamedValue { Name = "Count", Text = itemCount.ToString("N0", CultureInfo.InvariantCulture) }] : [];
    }

    private static IEnumerable<NamedValue> CreateBaseTypes(InspectedObject inspectedObject)
    {
        var baseTypes = inspectedObject.BaseTypes.Where(static baseType => baseType is not CSharpTypeName.Root).Select(CSharpTypeName.FormatShort).ToArray();

        return baseTypes.Length > 0 ? [new NamedValue { Name = "Base types", Text = string.Join(", ", baseTypes) }] : [];
    }
}
