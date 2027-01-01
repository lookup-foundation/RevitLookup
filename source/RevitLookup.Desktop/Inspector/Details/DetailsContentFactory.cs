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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Creates the texts and the picture of the pane.
/// </summary>
/// <param name="additionalDetails">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
/// <param name="numberFormat">The format of the numbers.</param>
internal sealed class DetailsContentFactory(AdditionalDetails? additionalDetails, NumberFormat numberFormat)
{
    private readonly MemberValues _memberValues = new(numberFormat);

    /// <summary>
    ///     Creates a <see cref="DetailsContent" /> for a subject.
    /// </summary>
    /// <param name="subject">The subject.</param>
    /// <returns>The <see cref="DetailsContent" />.</returns>
    public DetailsContent Create(DetailsSubject subject)
    {
        return subject switch
        {
            MemberSubject member => Create(member),
            ObjectSubject { ItemName: { } name } item => Create(name, additionalDetails?.Object ?? item.Object, item.ConvertibleNumber),
            ObjectSubject item => Create(additionalDetails?.Object ?? item.Object),
            CollectionSubject collection => Create(collection.Target),
            SetSubject set => Create(set.Overview),
            ComparedMemberSubject member => Create(member)
        };
    }

    private DetailsContent Create(MemberSubject subject)
    {
        return new DetailsContent
        {
            Title = subject.Declaration.DisplayName,
            Subtitle = subject.Member.Signature,
            Explanation = ValueFormatter.FormatState(subject.Member, subject.IsTransactionRequired),
            Picture = CreatePicture(subject.Member),
            Values = _memberValues.Create(subject, additionalDetails).ToArray(),
            Conversions = _memberValues.CreateConversions(subject.Member.Value, subject.ConvertibleNumber, additionalDetails).ToArray(),
            Performance = MemberValues.CreatePerformance(subject.Member).ToArray()
        };
    }

    private DetailsContent Create(string itemName, InspectedObject item, double? convertibleNumber)
    {
        if (item.Exception is { } exception)
        {
            return new DetailsContent { Title = itemName, Values = MemberValues.CreateException(exception).ToArray() };
        }

        return Create(item) with
        {
            Title = itemName,
            Picture = CreatePicture(item) ?? Picture.Create(item.Value, fullText: null, numberFormat),
            Values =
            [
                .. item.Value is { } value ? _memberValues.CreateValue(value, AdditionalDetails.Empty) : [],
                .. item.Value is CollectionValue ? [] : CreateCount(item),
                .. CreateBaseTypes(item),
                .. ShapeValues.Create(item, additionalDetails, numberFormat)
            ],
            Conversions = _memberValues.CreateConversions(item.Value, convertibleNumber, additionalDetails).ToArray()
        };
    }

    private DetailsContent Create(InspectedObject inspectedObject)
    {
        return new DetailsContent
        {
            Title = inspectedObject.Name,
            Subtitle = CSharpTypeName.Format(inspectedObject.Type),
            Summary = string.IsNullOrWhiteSpace(inspectedObject.Summary) ? null : inspectedObject.Summary,
            Picture = CreatePicture(inspectedObject),
            ObjectId = inspectedObject.ObjectId,
            Actions = inspectedObject.Actions.Where(action => action.Shortcut is null).ToArray(),
            Values =
            [
                .. CreateDescription(inspectedObject),
                .. CreateCount(inspectedObject),
                .. CreateBaseTypes(inspectedObject),
                .. ShapeValues.Create(inspectedObject, additionalDetails, numberFormat)
            ]
        };
    }

    private DetailsContent Create(InspectorTarget target)
    {
        return additionalDetails?.Object is { } collection
            ? Create(collection) with { Title = target.Name }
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

    private DetailsContent Create(ComparedMemberSubject subject)
    {
        var values = subject.Row.Values;

        return new DetailsContent
        {
            Title = subject.Row.Name,
            Subtitle = subject.Row.Signature,
            Picture = values.IsDifferent ? subject.Row.Chart is { } chart ? new DistributionPicture(chart) : null : Picture.Create(values.Frequencies[0].Member, fullText: null, numberFormat),
            Values = _memberValues.Create(subject).ToArray()
        };
    }

    private Picture? CreatePicture(InspectedMember member)
    {
        return additionalDetails switch
        {
            { Preview: { } preview, Object: { } value } => Picture.Create(preview, value, numberFormat),
            null when member.Value is ImageValue => new PendingPicture(PreviewKind.Image),
            _ => Picture.Create(member, additionalDetails?.Text, numberFormat)
        };
    }

    private Picture? CreatePicture(InspectedObject inspectedObject)
    {
        return additionalDetails switch
        {
            { Preview: { } preview } => Picture.Create(preview, inspectedObject, numberFormat),
            null when inspectedObject.PreviewKind is { } kind and not PreviewKind.UnknownFutureValue => new PendingPicture(kind),
            _ => null
        };
    }

    private IEnumerable<NamedValue> CreateDescription(InspectedObject inspectedObject)
    {
        return inspectedObject switch
        {
            { Element: not null } => [],
            { Key: not null, Value: { } value } => value is CollectionValue ? [] : _memberValues.CreateValue(value, AdditionalDetails.Empty),
            { Description: { Length: > 0 } description } => [NamedValue.CreateRounded("Value", description, numberFormat.RoundEnd(inspectedObject.Quantity, description))],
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
