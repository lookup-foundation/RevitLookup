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

using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;

namespace RevitLookup.Backend.Benchmarks;

/// <summary>
///     Represents an element, a type, or a level.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="Properties">The properties that group the element.</param>
internal sealed record SampleElement(string Name, ElementProperties Properties);

/// <summary>
///     Represents the elements of one document whose properties are in the memory.
/// </summary>
/// <param name="document">The document.</param>
internal sealed class SampleElements(SampleDocument document) : IRevitElements<SampleDocument>
{
    private const int LevelCount = 20;
    private const int CategoryCount = 25;
    private const int TypesInCategory = 20;

    /// <summary>
    ///     The number of the levels and of the types. The IDs of the other elements follow.
    /// </summary>
    public const int FirstInstanceId = LevelCount + CategoryCount * TypesInCategory;

    /// <inheritdoc />
    public event EventHandler<DocumentChange<SampleDocument>>? DocumentChanged;

    /// <summary>
    ///     Creates a document whose elements have 25 categories, 20 types in each category, and 20 levels.
    /// </summary>
    /// <param name="elementCount">The number of the elements with the types and the levels.</param>
    /// <returns>The document.</returns>
    public static SampleDocument CreateDocument(int elementCount)
    {
        return new SampleDocument { Elements = [..Enumerable.Range(0, elementCount).Select(CreateElement)] };
    }

    /// <summary>
    ///     Reports the change of one element.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    public void Change(long elementId)
    {
        DocumentChanged?.Invoke(this, new DocumentChange<SampleDocument>(document, [elementId]));
    }

    /// <inheritdoc />
    public object FindElement(SampleDocument elementDocument, long elementId)
    {
        return elementDocument.Elements[(int)elementId];
    }

    /// <inheritdoc />
    public long? GetElementId(object value)
    {
        return (value as SampleElement)?.Properties.ElementId;
    }

    /// <inheritdoc />
    public string GetElementName(object element)
    {
        return ((SampleElement)element).Name;
    }

    /// <inheritdoc />
    public object? GetActiveView(SampleDocument viewDocument)
    {
        return null;
    }

    /// <inheritdoc />
    public bool HasVisibleElements(SampleDocument viewDocument, long viewId)
    {
        return false;
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetVisibleElementIds(SampleDocument viewDocument, long viewId)
    {
        return [];
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetElementIds(SampleDocument elementDocument)
    {
        return [..elementDocument.Elements.Select(static element => element.Properties.ElementId)];
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetElementIds(SampleDocument elementDocument, string? category, string? className)
    {
        return GetElementIds(elementDocument);
    }

    /// <inheritdoc />
    public long? FindElementId(SampleDocument elementDocument, string uniqueId)
    {
        return null;
    }

    /// <inheritdoc />
    public ElementProperties ReadProperties(SampleDocument elementDocument, long elementId)
    {
        return elementDocument.Elements[(int)elementId].Properties;
    }

    /// <inheritdoc />
    public string GetCategoryName(SampleDocument categoryDocument, long categoryId)
    {
        return FormattableString.Invariant($"Category {categoryId}");
    }

    /// <inheritdoc />
    public string? FindCategoryName(SampleDocument categoryDocument, string builtInCategory)
    {
        return null;
    }

    /// <inheritdoc />
    public double GetElevation(object level)
    {
        return ((SampleElement)level).Properties.ElementId;
    }

    /// <inheritdoc />
    public string? GetMark(object element)
    {
        return null;
    }

    /// <inheritdoc />
    public string? GetIfcGuid(object element)
    {
        return null;
    }

    /// <inheritdoc />
    public Func<object, ProjectValue?> CreateParameterReader(string name)
    {
        return static _ => null;
    }

    /// <inheritdoc />
    public Func<object, bool> CreateParameterCheck(string name)
    {
        return static _ => false;
    }

    /// <inheritdoc />
    public bool CanDelete(object element)
    {
        return false;
    }

    /// <inheritdoc />
    public int DeleteElements(SampleDocument elementDocument, IReadOnlyCollection<long> elementIds)
    {
        throw new NotSupportedException();
    }

    private static SampleElement CreateElement(int id)
    {
        if (id < LevelCount)
        {
            return new SampleElement($"Level {id}", new ElementProperties { ElementId = id, Class = typeof(SampleElements), CategoryId = CategoryCount, IsType = false });
        }

        var typeIndex = id % (CategoryCount * TypesInCategory);
        var isType = id < FirstInstanceId;
        var typeId = isType ? id : LevelCount + typeIndex;

        return new SampleElement($"Type {typeId}", new ElementProperties
        {
            ElementId = id,
            Class = isType ? typeof(SampleElement) : typeof(SampleObject),
            IsType = isType,
            CategoryId = (typeId - LevelCount) / TypesInCategory,
            TypeId = isType ? null : typeId,
            LevelId = isType ? null : id / TypesInCategory % LevelCount
        });
    }
}

/// <summary>
///     Represents a Revit whose API starts from no object.
/// </summary>
internal sealed class SampleEntryPoints : IRevitEntryPoints
{
    /// <inheritdoc />
    public EntryPoint Root { get; } = new("Autodesk Revit", "Revit")
    {
        Value = new SampleObject(),
        GetChildren = static () => []
    };

    /// <inheritdoc />
    public object? Find(string pathStart)
    {
        return null;
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return false;
    }
}
