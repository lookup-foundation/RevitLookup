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

using System.Reflection;
using System.Runtime.CompilerServices;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Descriptors;
using RevitLookup.Inspection.EntryPoints;

namespace RevitLookup.Inspection.Objects;

/// <summary>
///     Represents the objects of this Revit.
/// </summary>
internal sealed class RevitObjects : IRevitObjects<Document>
{
    private readonly ConditionalWeakTable<Type, Func<object, bool>> _validityChecks = new();

    /// <inheritdoc />
    public bool IsApplication(object value)
    {
        return value is Autodesk.Revit.ApplicationServices.Application;
    }

    /// <inheritdoc />
    public long? GetIdentifier(object value)
    {
        return value switch
        {
            Element element => element.FindId(),
            Category category => category.Id.ToInt64(),
            ElementId elementId => elementId.ToInt64(),
            WorksetId worksetId => worksetId.IntegerValue,
            _ => null
        };
    }

    /// <inheritdoc />
    public object GetItemSource(object value)
    {
        return RibbonContent.FindChildren(value) ?? value;
    }

    /// <inheritdoc />
    public Document? GetDocument(object value)
    {
        return value switch
        {
            Document document => document,
            Element element => element.Document,
            Parameter { Element: { } element } => element.Document,
            Subelement subelement => subelement.Document,
            UIDocument uiDocument => uiDocument.Document,
            _ => null
        };
    }

    /// <inheritdoc />
    public Document? FindEventDocument(EventArgs eventArgs)
    {
        var type = eventArgs.GetType();
        var getter = type.GetProperty(nameof(RevitAPIPreDocEventArgs.Document), typeof(Document))?.GetMethod ?? type.GetMethod(nameof(DocumentChangedEventArgs.GetDocument), Type.EmptyTypes);

        try
        {
            return getter?.Invoke(eventArgs, parameters: null) as Document;
        }
        catch (TargetInvocationException)
        {
            // The document of a failed operation doesn't exist
            return null;
        }
    }

    /// <inheritdoc />
    public bool IsValid(object value)
    {
        // The parameter itself has no property that reports a deleted element
        if (value is Parameter { Element: { } element })
        {
            return element.IsValidObject;
        }

        return _validityChecks.GetValue(value.GetType(), CreateValidityCheck).Invoke(value);
    }

    /// <inheritdoc />
    public string? GetRowText(Descriptor? descriptor)
    {
        return (descriptor as IDescriptorAnnotator)?.RowText;
    }

    /// <inheritdoc />
    public string? GetSummary(Descriptor? descriptor)
    {
        return descriptor is IDescriptorAnnotator { Summary: { Length: > 0 } summary } ? summary : null;
    }

    private static Func<object, bool> CreateValidityCheck(Type type)
    {
        return type.GetProperty(nameof(Element.IsValidObject), typeof(bool)) is { } property
            ? value => property.GetValue(value) is not false
            : static _ => true;
    }
}
