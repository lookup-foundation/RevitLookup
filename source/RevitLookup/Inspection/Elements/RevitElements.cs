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

using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.Events;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Values;
using RevitLookup.Sessions;

namespace RevitLookup.Inspection.Elements;

/// <summary>
///     Represents the elements of the documents that are open in this Revit.
/// </summary>
internal sealed class RevitElements : IRevitElements<Document>
{
    private readonly RevitSession _session;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitElements" /> class.
    /// </summary>
    /// <param name="application">The application that opens the documents.</param>
    /// <param name="session">The session with the open documents.</param>
    public RevitElements(ControlledApplication application, RevitSession session)
    {
        _session = session;
        application.DocumentChanged += OnApplicationDocumentChanged;
    }

    /// <inheritdoc />
    public event EventHandler<DocumentChange<Document>>? DocumentChanged;

    /// <inheritdoc />
    public IReadOnlyList<Document> OpenDocuments => _session.GetOpenDocuments();

    /// <inheritdoc />
    public string GetDocumentName(Document document)
    {
        return RevitSession.GetName(document);
    }

    /// <inheritdoc />
    public object? GetActiveView(Document document)
    {
        return document.ActiveView;
    }

    /// <inheritdoc />
    public bool HasVisibleElements(Document document, long viewId)
    {
        return viewId.ToElementId() is { } id && FilteredElementCollector.IsViewValidForElementIteration(document, id);
    }

    /// <inheritdoc />
    /// <remarks>Revit can generate the geometry of the view during the call.</remarks>
    public IReadOnlyCollection<long> GetVisibleElementIds(Document document, long viewId)
    {
        if (viewId.ToElementId() is not { } id || !FilteredElementCollector.IsViewValidForElementIteration(document, id))
        {
            return [];
        }

        using var collector = new FilteredElementCollector(document, id);

        return GetIds(collector.WhereElementIsNotElementType());
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetElementIds(Document document)
    {
        using var collector = new FilteredElementCollector(document);
        using var types = new ElementIsElementTypeFilter();
        using var instances = new ElementIsElementTypeFilter(inverted: true);

        return GetIds(collector.WherePasses(new LogicalOrFilter(types, instances)));
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetElementIds(Document document, string? category, string? className)
    {
        using var collector = new FilteredElementCollector(document);
        collector.WhereElementIsNotElementType();

        if (category is not null && FindCategoryId(document, category) is { } categoryId)
        {
            collector.OfCategoryId(categoryId);
        }

        if (className is not null && CreateClassFilter(className) is { } classFilter)
        {
            collector.WherePasses(classFilter);
        }

        return GetIds(collector);
    }

    /// <inheritdoc />
    public long? FindElementId(Document document, string uniqueId)
    {
        return document.GetElement(uniqueId)?.Id.ToInt64();
    }

    /// <inheritdoc />
    public ElementProperties? ReadProperties(Document document, long elementId)
    {
        if (document.GetElement(elementId.ToElementId()) is not { } element)
        {
            return null;
        }

        return new ElementProperties
        {
            ElementId = elementId,
            Class = element.GetType(),
            IsType = element is ElementType,
            CategoryId = element.Category?.Id.ToInt64(),
            LevelId = GetLevelId(element) is { } levelId && levelId != ElementId.InvalidElementId ? levelId.ToInt64() : null,
            TypeId = element.GetTypeId() is { } typeId && typeId != ElementId.InvalidElementId ? typeId.ToInt64() : null
        };
    }

    /// <inheritdoc />
    public string? GetCategoryName(Document document, long categoryId)
    {
        return Category.GetCategory(document, categoryId.ToElementId())?.Name;
    }

    /// <inheritdoc />
    public string? FindCategoryName(Document document, string builtInCategory)
    {
        // The method also converts the text of a number, which can be the name of a category
        return builtInCategory.StartsWith("OST_", StringComparison.OrdinalIgnoreCase) && Enum.TryParse<BuiltInCategory>(builtInCategory, ignoreCase: true, out var category)
            ? GetCategoryName(document, (long)category)
            : null;
    }

    /// <inheritdoc />
    public double GetElevation(object level)
    {
        return level is Level { Elevation: var elevation } ? elevation : 0;
    }

    /// <inheritdoc />
    public string GetTitle(object element)
    {
        return element is View view ? view.Title : ((Element)element).Name;
    }

    /// <inheritdoc />
    public string? GetMark(object element)
    {
        return ((Element)element).get_Parameter(BuiltInParameter.ALL_MODEL_MARK)?.AsString();
    }

    /// <inheritdoc />
    public string? GetIfcGuid(object element)
    {
        return ((Element)element).get_Parameter(element is ElementType ? BuiltInParameter.IFC_TYPE_GUID : BuiltInParameter.IFC_GUID)?.AsString();
    }

    /// <inheritdoc />
    /// <remarks>If two parameters have the same name, the function reads the one that <see cref="Element.LookupParameter" /> returns.</remarks>
    public Func<object, ProjectValue?> CreateParameterReader(string name)
    {
        var findParameter = CreateParameterSearch(name);

        return element => findParameter.Invoke((Element)element) is { } parameter ? RevitValues.ReadParameter(parameter) : null;
    }

    /// <inheritdoc />
    public Func<object, bool> CreateParameterCheck(string name)
    {
        var findParameter = CreateParameterSearch(name);

        return element => findParameter.Invoke((Element)element) is not null;
    }

    private void OnApplicationDocumentChanged(object? sender, DocumentChangedEventArgs eventArgs)
    {
        if (DocumentChanged is not { } documentChanged)
        {
            return;
        }

        var elementIds = eventArgs.GetAddedElementIds()
            .Concat(eventArgs.GetModifiedElementIds())
            .Concat(eventArgs.GetDeletedElementIds())
            .Select(static elementId => elementId.ToInt64());

        documentChanged.Invoke(this, new DocumentChange<Document>(eventArgs.GetDocument(), [..elementIds]));
    }

    private static Func<Element, Parameter?> CreateParameterSearch(string name)
    {
        var isBuiltInParameter = Enum.IsDefined(typeof(BuiltInParameter), name);
        var builtInParameter = Enum.TryParse<BuiltInParameter>(name, ignoreCase: true, out var parsedParameter) ? parsedParameter : BuiltInParameter.INVALID;
        var hasGuid = Guid.TryParse(name, out var guid);

        return FindParameter;

        Parameter? FindParameter(Element element)
        {
            if (hasGuid)
            {
                return element.get_Parameter(guid);
            }

            // The exact name of an identifier requires no search in the names of the element
            if (isBuiltInParameter)
            {
                return element.get_Parameter(builtInParameter);
            }

            if (element.LookupParameter(name) is { } namedParameter)
            {
                return namedParameter;
            }

            if (builtInParameter is not BuiltInParameter.INVALID)
            {
                return element.get_Parameter(builtInParameter);
            }

            return element.Parameters
                .Cast<Parameter>()
                .FirstOrDefault(parameter => parameter.Definition.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }
    }

    private static List<long> GetIds(FilteredElementCollector collector)
    {
        return [..collector.ToElementIds().Select(static elementId => elementId.ToInt64())];
    }

    /// <summary>
    ///     Returns the level of an element.
    /// </summary>
    /// <remarks>A beam and a duct store the level in another property than the other elements.</remarks>
    private static ElementId? GetLevelId(Element element)
    {
        if (element.LevelId is { } levelId && levelId != ElementId.InvalidElementId)
        {
            return levelId;
        }

        return element switch
        {
            FamilyInstance => element.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM)?.AsElementId(),
            MEPCurve curve => curve.ReferenceLevel?.Id,
            _ => null
        };
    }

    private static ElementId? FindCategoryId(Document document, string name)
    {
        return document.Settings.Categories
            .Cast<Category>()
            .FirstOrDefault(category => category.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?.Id;
    }

    /// <summary>
    ///     Creates a filter for the classes with a name.
    /// </summary>
    /// <returns>The filter, or <see langword="null" /> if Revit can't filter by one of the classes.</returns>
    private static ElementFilter? CreateClassFilter(string className)
    {
        var filters = typeof(Element).Assembly.GetTypes()
            .Where(type => typeof(Element).IsAssignableFrom(type) && type.IsNamed(className))
            .Select(ElementFilter? (type) => CreateClassFilter(type))
            .ToList();

        return filters switch
        {
            [] => null,
            [var filter] => filter,
            _ when filters.Contains(null) => null,
            _ => new LogicalOrFilter(filters.ConvertAll(static filter => filter!))
        };
    }

    /// <summary>
    ///     Creates a filter for a class or for its nearest base class that Revit can filter by.
    /// </summary>
    /// <remarks>The native object model of Revit doesn't contain every class of the API. <see cref="ElementClassFilter" /> rejects the other ones.</remarks>
    private static ElementClassFilter? CreateClassFilter(Type type)
    {
        for (var filteredType = type; filteredType is not null && filteredType != typeof(Element); filteredType = filteredType.BaseType)
        {
            try
            {
                return new ElementClassFilter(filteredType);
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException)
            {
                // The base class can exist in the native object model
            }
        }

        return null;
    }
}
