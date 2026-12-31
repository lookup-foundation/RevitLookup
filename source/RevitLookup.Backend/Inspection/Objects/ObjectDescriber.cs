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
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Describes the open objects for the client.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="model">The model that reads the elements.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class ObjectDescriber<TDocument>(OpenObjects<TDocument> objects, IRevitModel<TDocument> model) where TDocument : class
{
    /// <summary>
    ///     Describes an open object without its value.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="source">The object.</param>
    /// <returns>The description without the commands of the object.</returns>
    public InspectedObject Describe(string objectId, InspectedSource<TDocument> source)
    {
        return Describe(objectId, source, UnitSystem.Project, hasValue: false);
    }

    /// <summary>
    ///     Describes an open object and its value.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="source">The object.</param>
    /// <param name="units">The units of the quantities.</param>
    /// <returns>The description without the commands of the object.</returns>
    public InspectedObject DescribeValue(string objectId, InspectedSource<TDocument> source, UnitSystem units)
    {
        return Describe(objectId, source, units, hasValue: true);
    }

    private InspectedObject Describe(string objectId, InspectedSource<TDocument> source, UnitSystem units, bool hasValue)
    {
        var type = source.Type;
        var decomposedObject = objects.Composer.ReadObject(source.Value, source.Document);
        var exception = source.Exception?.ToMemberException();

        if (!objects.Catalog.Contains(type))
        {
            objects.Catalog.Add(type, objects.Composer.ListMembers(source.Value, source.Document, MemberCatalog.CompleteFilter));
        }

        var quantity = model.ConvertQuantity(decomposedObject.Descriptor, source.Document, units);
        var dictionaryItem = DictionaryItem.Create(source.Value);
        var value = hasValue && exception is null ? ConvertValue(objectId, source, decomposedObject, dictionaryItem, units) : null;
        var description = new InspectedObject
        {
            ObjectId = objectId,
            Path = source.Path,
            Name = exception is not null ? TypeName.Shorten(exception.Type) : source.Value == objects.NullItem ? ValueText.Null : objects.Converter.GetText(decomposedObject, type, int.MaxValue),
            Key = dictionaryItem is null ? source.Key : objects.Converter.FormatKey(dictionaryItem.Key, source.Document, units),
            Description = ValueText.Join(decomposedObject.Description ?? source.Description, quantity?.Text),
            Value = value,
            Exception = exception,
            Summary = model.GetSummary(decomposedObject.Descriptor),
            Type = type.VisibleType.ToString(),
            BaseTypes = [..new ObjectType(type.VisibleType, IsStatic: false).GetHierarchy().Skip(1).Select(static baseType => baseType.ToString())],
            ItemCount = dictionaryItem is null && value is CollectionValue collection ? collection.ItemCount : CountItems(source, decomposedObject.Descriptor),
            PreviewKind = model.GetPreviewKind(decomposedObject.Descriptor),
            Actions = []
        };

        if (model.GetElementId(source.Value) is not { } elementId || source.Document is null)
        {
            return description;
        }

        var elementName = model.GetElementName(source.Value);

        return description with
        {
            Name = elementName.Length > 0 ? elementName : decomposedObject.TypeName,
            Description = ValueText.Format(elementId),
            Element = new ElementReference { DocumentId = model.GetDocumentId(source.Document), ElementId = elementId }
        };
    }

    private InspectedValue ConvertValue(string objectId, InspectedSource<TDocument> source, DecomposedObject decomposedObject, DictionaryItem? dictionaryItem, UnitSystem units)
    {
        if (source.Value == objects.NullItem || dictionaryItem is { Value: null })
        {
            return new NullValue { Shape = NullShape.Object, Text = ValueText.Null };
        }

        if (dictionaryItem is null)
        {
            return objects.Converter.Convert(objectId, ObjectComposer<TDocument>.CreateValue(decomposedObject), source, units);
        }

        var value = objects.Composer.ReadValue(dictionaryItem.Value, source.Document);

        return objects.Converter.Convert(objectId, value, new InspectedSource<TDocument>(value.RawValue!, source.Document, source.Path), units);
    }

    private static int? CountItems(InspectedSource<TDocument> source, Descriptor? descriptor)
    {
        if (source.Items is not null || descriptor is not IDescriptorEnumerator)
        {
            return source.Items?.Count;
        }

        try
        {
            return source.Value is ICollection collection ? collection.Count : ValueConverter<TDocument>.GetItems(descriptor).Count();
        }
        catch (Exception)
        {
            // The request of the items returns the exception
            return null;
        }
    }
}
