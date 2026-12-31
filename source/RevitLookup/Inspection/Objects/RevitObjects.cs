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
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Descriptors;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Inspection.Identifiers;
using RevitLookup.Inspection.Members;
using RevitLookup.Inspection.Paths;
using RevitLookup.Sessions;

namespace RevitLookup.Inspection.Objects;

/// <summary>
///     Represents the objects of this Revit.
/// </summary>
/// <param name="session">The session with the identifiers of the documents.</param>
/// <param name="links">The finder of the elements that show the linked documents.</param>
/// <param name="entryPoints">The objects that the API starts from.</param>
/// <param name="identifiers">The identifiers of the API.</param>
internal sealed class RevitObjects(RevitSession session, DocumentLinks links, IRevitEntryPoints entryPoints, RevitIdentifiers identifiers) : IRevitObjects<Document>
{
    private const string DocumentStart = "Document";
    private const string ApplicationStart = "Application";

    private readonly ConditionalWeakTable<Type, Func<object, bool>> _validityChecks = new();

    /// <inheritdoc />
    public object? FindPathStart(string name, Document? document)
    {
        if (name == DocumentStart)
        {
            return document;
        }

        if (identifiers.Contains(name))
        {
            return identifiers.GetObject(name, document);
        }

        return entryPoints.Find(name) ?? (document is null ? null : RevitArguments.FindElement(name, document));
    }

    /// <inheritdoc />
    public string? GetPathStart(object value)
    {
        return value switch
        {
            Document document => GetLinkPath(document) ?? DocumentStart,
            Autodesk.Revit.ApplicationServices.Application => ApplicationStart,
            Element element when element.FindId() is { } elementId => GetLinkPath(element.Document) is { } linkPath ? $"{linkPath}.{ValueText.Format(elementId)}" : ValueText.Format(elementId),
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
    public string? GetIdentity(object value, Document? document)
    {
        return value switch
        {
            Document openDocument => session.GetDocumentId(openDocument),
            Element element when element.FindId() is { } elementId => CreateIdentity(element.Document, elementId),
            Category category when document is not null => CreateIdentity(document, category.Id.ToInt64()),
            ElementId elementId when document is not null => CreateIdentity(document, elementId.ToInt64()),
            WorksetId worksetId when document is not null => CreateIdentity(document, worksetId.IntegerValue),
            Type type => type.ToString(),
            _ => null
        };

        string CreateIdentity(Document objectDocument, long id)
        {
            return $"{session.GetDocumentId(objectDocument)}/{ValueText.Format(id)}";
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

    private string? GetLinkPath(Document document)
    {
        return links.Find(document) is { } link ? $"{GetPathStart(link.Host.GetElement(link.LinkId))}.{nameof(RevitLinkInstance.GetLinkDocument)}()" : null;
    }

    private static Func<object, bool> CreateValidityCheck(Type type)
    {
        return type.GetProperty(nameof(Element.IsValidObject), typeof(bool)) is { } property
            ? value => property.GetValue(value) is not false
            : static _ => true;
    }
}
