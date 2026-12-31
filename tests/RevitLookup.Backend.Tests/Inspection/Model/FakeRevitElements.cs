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

using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Inspection.Elements;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents the elements of the documents of <see cref="FakeRevitModel" />.
/// </summary>
/// <param name="timeProvider">The clock that a read of properties advances.</param>
internal sealed class FakeRevitElements(FakeTimeProvider timeProvider) : IRevitElements<SampleDocument>
{
    private readonly List<string> _categories = [];

    /// <inheritdoc />
    public event EventHandler<DocumentChange<SampleDocument>>? DocumentChanged;

    /// <summary>
    ///     Gets the IDs of the elements whose properties were read.
    /// </summary>
    public List<long> ReadElements { get; } = [];

    /// <summary>
    ///     Gets the elements whose deletion was checked.
    /// </summary>
    public List<SampleElement> CheckedElements { get; } = [];

    /// <summary>
    ///     Gets or sets the time that Revit needs for the properties of one element.
    /// </summary>
    public TimeSpan ReadTime { get; set; }

    /// <summary>
    ///     Reports a change of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="elementIds">The IDs of the added, the modified, and the deleted elements.</param>
    public void Change(SampleDocument document, params long[] elementIds)
    {
        DocumentChanged?.Invoke(this, new DocumentChange<SampleDocument>(document, elementIds));
    }

    /// <inheritdoc />
    public object? FindElement(SampleDocument document, long elementId)
    {
        return document.Elements.GetValueOrDefault(elementId);
    }

    /// <inheritdoc />
    public long? GetElementId(object value)
    {
        return (value as SampleElement)?.Id;
    }

    /// <inheritdoc />
    public string GetElementName(object element)
    {
        return element is SampleView view ? $"Floor Plan: {view.Name}" : ((SampleElement)element).Name;
    }

    /// <inheritdoc />
    public object? GetActiveView(SampleDocument document)
    {
        return document.ActiveView;
    }

    /// <inheritdoc />
    public bool HasVisibleElements(SampleDocument document, long viewId)
    {
        return document.Elements[viewId] is SampleView { VisibleElements: not null };
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetVisibleElementIds(SampleDocument document, long viewId)
    {
        return ((SampleView)document.Elements[viewId]).VisibleElements ?? [];
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetElementIds(SampleDocument document)
    {
        return [..document.Elements.Keys];
    }

    /// <inheritdoc />
    /// <remarks>The result contains the elements of every category and class.</remarks>
    public IReadOnlyCollection<long> GetElementIds(SampleDocument document, string? category, string? className)
    {
        return [..document.Elements.Values.Where(static element => element is not SampleWallType).Select(static element => element.Id)];
    }

    /// <inheritdoc />
    public long? FindElementId(SampleDocument document, string uniqueId)
    {
        return document.Elements.Values.FirstOrDefault(element => element.UniqueId == uniqueId)?.Id;
    }

    /// <inheritdoc />
    public ElementProperties? ReadProperties(SampleDocument document, long elementId)
    {
        ReadElements.Add(elementId);
        timeProvider.Advance(ReadTime);

        return !document.Elements.TryGetValue(elementId, out var element) ? null : new ElementProperties
        {
            ElementId = elementId,
            Class = element.GetType(),
            IsType = element is SampleWallType,
            CategoryId = element.Category is { } category ? GetCategoryId(category) : null,
            LevelId = element.LevelId,
            TypeId = element.TypeId
        };
    }

    /// <inheritdoc />
    public string GetCategoryName(SampleDocument document, long categoryId)
    {
        return _categories[(int)categoryId];
    }

    /// <inheritdoc />
    /// <remarks>The name of a category in <c>BuiltInCategory</c> is the name of the category after <c>OST_</c>.</remarks>
    public string? FindCategoryName(SampleDocument document, string builtInCategory)
    {
        return builtInCategory.StartsWith("OST_", StringComparison.Ordinal) ? builtInCategory[4..] : null;
    }

    /// <inheritdoc />
    public double GetElevation(object level)
    {
        return ((SampleLevel)level).Elevation;
    }

    /// <inheritdoc />
    public string? GetMark(object element)
    {
        return ((SampleElement)element).Mark;
    }

    /// <inheritdoc />
    public string? GetIfcGuid(object element)
    {
        return ((SampleElement)element).IfcGuid;
    }

    /// <inheritdoc />
    public Func<object, ProjectValue?> CreateParameterReader(string name)
    {
        return element => ((SampleElement)element).Parameters.GetValueOrDefault(name);
    }

    /// <inheritdoc />
    public Func<object, bool> CreateParameterCheck(string name)
    {
        return element => ((SampleElement)element).Parameters.ContainsKey(name);
    }

    /// <inheritdoc />
    public bool CanDelete(object element)
    {
        var sampleElement = (SampleElement)element;
        CheckedElements.Add(sampleElement);

        return sampleElement.Document is { IsOpen: true, Host: null };
    }

    /// <inheritdoc />
    public int DeleteElements(SampleDocument document, IReadOnlyCollection<long> elementIds)
    {
        var elements = elementIds.Select(elementId => document.Elements[elementId]).SelectMany(static element => element.Dependents.Append(element)).Distinct().ToArray();

        if (elements.Contains(document.ActiveView))
        {
            throw new InvalidOperationException("ElementId cannot be deleted.");
        }

        return elements.Count(element => document.Elements.Remove(element.Id));
    }

    /// <summary>
    ///     Creates the unique ID of an element.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The unique ID in the format of Revit.</returns>
    public static string CreateUniqueId(long elementId)
    {
        return FormattableString.Invariant($"60f91daf-3dd7-4283-a86d-24137b73f3da-{elementId:x8}");
    }

    private long GetCategoryId(string name)
    {
        var index = _categories.IndexOf(name);

        if (index >= 0)
        {
            return index;
        }

        _categories.Add(name);

        return _categories.Count - 1;
    }
}
