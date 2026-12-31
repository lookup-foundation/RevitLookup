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
using System.Reflection;
using System.Runtime.CompilerServices;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.Exceptions;
using Autodesk.Revit.UI;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Descriptors;
using RevitLookup.Descriptors.Elements;
using RevitLookup.Descriptors.Previews;
using RevitLookup.Inspection.Elements;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Inspection.Identifiers;
using RevitLookup.Inspection.Members;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Paths;
using RevitLookup.Inspection.Previews;
using RevitLookup.Inspection.Values;
using RevitLookup.Sessions;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Inspection;

/// <summary>
///     Represents the objects of this Revit.
/// </summary>
/// <param name="session">The session with the identifiers of the documents.</param>
/// <param name="entryPoints">The objects that the API starts from.</param>
/// <param name="identifiers">The identifiers of the API.</param>
/// <param name="units">The units of the quantities.</param>
internal sealed class RevitModel(RevitSession session, IRevitEntryPoints entryPoints, RevitIdentifiers identifiers, RevitUnits units) : IRevitModel<Document>, IRevitActions<Document>
{
    private const string DocumentStart = "Document";
    private const string ApplicationStart = "Application";

    private readonly DocumentLinks _links = new(session);

    // The table doesn't prevent the unload of the types that a script declares
    private readonly ConditionalWeakTable<Type, Func<object, bool>> _validityChecks = new();

    /// <inheritdoc />
    public event EventHandler? DocumentClosed
    {
        add => session.DocumentClosed += value;
        remove => session.DocumentClosed -= value;
    }

    /// <inheritdoc />
    public DescriptorMap Descriptors => AddinDescriptors.Default;

    /// <inheritdoc />
    public Document? ActiveDocument => RevitContext.ActiveDocument;

    /// <inheritdoc />
    public Document? FindDocument(string documentId)
    {
        return session.FindDocument(documentId);
    }

    /// <inheritdoc />
    public string GetDocumentId(Document document)
    {
        return session.GetDocumentId(document);
    }

    /// <inheritdoc />
    public bool IsOpen(Document document)
    {
        return document.IsValidObject;
    }

    /// <inheritdoc />
    public Document GetHostDocument(Document document)
    {
        while (_links.Find(document) is { } link)
        {
            document = link.Host;
        }

        return document;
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
    public bool IsApplicationObject(object value)
    {
        return entryPoints.IsApplicationObject(value);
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
            Element element when GetElementId(element) is { } elementId => GetLinkPath(element.Document) is { } linkPath ? $"{linkPath}.{ValueText.Format(elementId)}" : ValueText.Format(elementId),
            _ => null
        };
    }

    /// <inheritdoc />
    public object GetItemSource(object value)
    {
        return RibbonContent.FindChildren(value) ?? value;
    }

    /// <inheritdoc />
    public long? GetElementId(object value)
    {
        return value is Element { Document: not null } element && element.Id != ElementId.InvalidElementId ? element.Id.ToInt64() : null;
    }

    /// <inheritdoc />
    public string? GetIdentity(object value, Document? document)
    {
        return value switch
        {
            Document openDocument => GetDocumentId(openDocument),
            Element element when GetElementId(element) is { } elementId => CreateIdentity(element.Document, elementId),
            Category category when document is not null => CreateIdentity(document, category.Id.ToInt64()),
            ElementId elementId when document is not null => CreateIdentity(document, elementId.ToInt64()),
            WorksetId worksetId when document is not null => CreateIdentity(document, worksetId.IntegerValue),
            Type type => type.ToString(),
            _ => null
        };

        string CreateIdentity(Document objectDocument, long id)
        {
            return $"{GetDocumentId(objectDocument)}/{ValueText.Format(id)}";
        }
    }

    /// <inheritdoc />
    public string GetElementName(object element)
    {
        return ElementDescriptor.GetName((Element)element);
    }

    /// <inheritdoc />
    public object? FindElement(Document document, long elementId)
    {
        return document.GetElement(elementId.ToElementId());
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetParameters(object value)
    {
        return value switch
        {
            Element element => GetElementId(element) is null ? [] : RevitParameters.GetAll(element),
            _ => RevitParameters.GetAllInCollection(value)
        };
    }

    /// <inheritdoc />
    public object? FindParameter(object value, string key)
    {
        return value is Element element ? RevitParameters.Find(element, key) : RevitParameters.FindInCollection(value, key);
    }

    /// <inheritdoc />
    public InspectedMember DescribeParameter(object parameter, object owner)
    {
        return RevitParameters.Describe((Parameter)parameter, owner as Element ?? ((Parameter)parameter).Element);
    }

    /// <inheritdoc />
    public object ReadParameter(object parameter, UnitSystem unitSystem)
    {
        var elementParameter = (Parameter)parameter;

        return RevitParameters.Read(elementParameter, units.CreateConverter(unitSystem, elementParameter.Element.Document));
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
    public IReadOnlyList<ObjectAction> GetActions(object value, Document? document)
    {
        return [..AddinActions.Default.GetActions(value).Select(action => action.ToContract(value, document))];
    }

    /// <inheritdoc />
    public IReadOnlyList<object>? RunAction(string actionId, object value, Document? document)
    {
        var action = AddinActions.Default.GetActions(value).FirstOrDefault(action => action.Id == actionId && action.CanExecute(value, document));

        try
        {
            return action?.Execute(value, document);
        }
        catch (Autodesk.Revit.Exceptions.OperationCanceledException exception)
        {
            throw new System.OperationCanceledException(exception.Message, exception);
        }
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

    /// <inheritdoc />
    public (int Width, int Height)? GetImageSize(object value)
    {
        return RevitImages.GetSize(value);
    }

    /// <inheritdoc />
    public PreviewKind? GetPreviewKind(Descriptor? descriptor)
    {
        return (descriptor as IDescriptorPreviewer)?.GetPreviewSource()?.Kind;
    }

    /// <inheritdoc />
    public ObjectPreview? ReadPreview(Descriptor? descriptor, InspectedSource<Document> source, GetPreviewRequest request)
    {
        return (descriptor as IDescriptorPreviewer)?.GetPreviewSource() switch
        {
            // An image of the ribbon belongs to no document
            ImageSource image => RevitImages.CreatePreview(image.Image, request.MaxWidthPixels, request.MaxHeightPixels),
            { } previewSource when source.Document is { } document => previewSource.ToContract(document, session.GetDocumentId(document), source.Path, units.CreateConverter(request.Units, document)),
            _ => null
        };
    }

    /// <inheritdoc />
    /// <remarks>The shape of an element is the box around it.</remarks>
    public ShapeModel? ReadShape(Descriptor? descriptor, object value)
    {
        if (value is Element element)
        {
            return element.get_BoundingBox(null) is { } box ? RevitShapes.Convert(box) : null;
        }

        return (descriptor as IDescriptorPreviewer)?.GetPreviewSource() is { } source ? RevitShapes.Convert(source) : null;
    }

    /// <inheritdoc />
    public InspectedValue? ConvertValue(object value)
    {
        return RevitValues.Convert(value);
    }

    /// <inheritdoc />
    /// <remarks>The Revit API states a specification only for a parameter.</remarks>
    public QuantityValue? ConvertQuantity(double value, object owner, MemberInfo? member, Document? document, UnitSystem unitSystem)
    {
        return owner is Parameter parameter && document is not null && member?.Name == nameof(Parameter.AsDouble)
            ? units.CreateConverter(unitSystem, document).Convert(value, parameter.Definition)
            : null;
    }

    /// <inheritdoc />
    public QuantityValue? ConvertQuantity(Descriptor? descriptor, Document? document, UnitSystem unitSystem)
    {
        return descriptor is IDescriptorMeasurer { Quantity: var (value, specTypeId) } ? units.CreateConverter(unitSystem, document).Convert(value, specTypeId) : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<QuantityValue>? ConvertCoordinates(object value, Document? document, UnitSystem unitSystem)
    {
        return value is XYZ point ? units.CreateConverter(unitSystem, document).Convert(point) : null;
    }

    /// <inheritdoc />
    public ConvertNumberResult ConvertNumber(double value, Document? document, UnitSystem unitSystem)
    {
        var converter = units.CreateConverter(unitSystem, document);

        return new ConvertNumberResult
        {
            Length = converter.Convert(value, SpecTypeId.Length),
            Area = converter.Convert(value, SpecTypeId.Area),
            Volume = converter.Convert(value, SpecTypeId.Volume),
            Angle = converter.Convert(value, SpecTypeId.Angle)
        };
    }

    /// <inheritdoc />
    public bool IsColor(Type type)
    {
        return type == typeof(Color);
    }

    /// <inheritdoc />
    public ArgumentKind GetArgumentKind(Type type)
    {
        return RevitArguments.GetKind(type);
    }

    /// <inheritdoc />
    public bool IsDocumentObject(Type type)
    {
        return RevitArguments.IsDocumentObject(type);
    }

    /// <inheritdoc />
    public object? ParseArgument(string text, Type type, Document? document)
    {
        return RevitArguments.Parse(text, type, document);
    }

    /// <inheritdoc />
    public bool IsTransactionRequired(Exception exception)
    {
        return exception is ModificationOutsideTransactionException;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> RunInTransaction(Document document, string name, Func<bool> call)
    {
        return MemberTransaction.Run(document, name, call);
    }

    /// <inheritdoc />
    public bool TryWriteParameter(object parameter, string text, out string? reason)
    {
        return RevitParameters.TryWrite((Parameter)parameter, text, out reason);
    }

    /// <inheritdoc />
    public int DeleteElements(Document document, IReadOnlyCollection<long> elementIds)
    {
        return document.Delete([..elementIds.Select(static elementId => elementId.ToElementId()).OfType<ElementId>()]).Count;
    }

    private string? GetLinkPath(Document document)
    {
        return _links.Find(document) is { } link ? $"{GetPathStart(link.Host.GetElement(link.LinkId))}.{nameof(RevitLinkInstance.GetLinkDocument)}()" : null;
    }

    private static Func<object, bool> CreateValidityCheck(Type type)
    {
        return type.GetProperty(nameof(Element.IsValidObject), typeof(bool)) is { } property
            ? value => property.GetValue(value) is not false
            : static _ => true;
    }
}
