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

using Microsoft.Extensions.Hosting;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Views;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Finds and deletes the elements of the emulated Revit.
/// </summary>
/// <param name="session">The session that reports the changes of the documents.</param>
internal sealed class EmulatedElements(SampleSession session) : IRevitElements<Document>, IHostedService
{
    /// <inheritdoc />
    public event EventHandler<DocumentChangedEventArgs<Document>>? DocumentChanged;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        session.TransactionCommitted += OnSessionTransactionCommitted;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        session.TransactionCommitted -= OnSessionTransactionCommitted;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public object? FindElement(Document document, long elementId)
    {
        return document.m_proxy.FindElement(elementId)?.Object;
    }

    /// <inheritdoc />
    public long? GetElementId(object value)
    {
        return (value as Element)?.m_proxy.Id;
    }

    /// <inheritdoc />
    public string GetElementName(object element)
    {
        return ((Element)element).m_proxy.Title;
    }

    /// <inheritdoc />
    public object GetActiveView(Document document)
    {
        return document.ActiveView;
    }

    /// <inheritdoc />
    public bool HasVisibleElements(Document document, long viewId)
    {
        return document.m_proxy.FindElement(viewId)?.Category.Identifier is BuiltInCategory.OST_Views;
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetVisibleElementIds(Document document, long viewId)
    {
        var level = document.m_proxy.FindElement(viewId) is { } view ? ViewValues.FindLevel(view) : null;

        return level is null ? [] : [..document.m_proxy.Elements.Where(element => element.Level?.Name == level.Name).Select(static element => element.Id)];
    }

    /// <inheritdoc />
    public IReadOnlyCollection<long> GetElementIds(Document document)
    {
        return [..document.m_proxy.Elements.Concat(document.m_proxy.ElementTypes).Select(static element => element.Id)];
    }

    /// <inheritdoc />
    /// <remarks>The result contains the elements of every category and class.</remarks>
    public IReadOnlyCollection<long> GetElementIds(Document document, string? category, string? className)
    {
        return [..document.m_proxy.Elements.Select(static element => element.Id)];
    }

    /// <inheritdoc />
    public long? FindElementId(Document document, string uniqueId)
    {
        return document.m_proxy.FindElement(uniqueId)?.Id;
    }

    /// <inheritdoc />
    public ElementProperties? ReadProperties(Document document, long elementId)
    {
        return document.m_proxy.FindElement(elementId) is not { } element ? null : new ElementProperties
        {
            ElementId = elementId,
            Class = element.Object.GetType(),
            IsType = element is SampleElementType,
            CategoryId = element.Category.IsHidden ? null : (long)element.Category.Identifier,
            LevelId = element.FindLevel()?.Id,
            TypeId = element.ElementType?.Id
        };
    }

    /// <inheritdoc />
    public string? GetCategoryName(Document document, long categoryId)
    {
        return document.m_proxy.FindCategory((BuiltInCategory)categoryId)?.Name;
    }

    /// <inheritdoc />
    public string? FindCategoryName(Document document, string builtInCategory)
    {
        return Enum.TryParse<BuiltInCategory>(builtInCategory, ignoreCase: true, out var category) ? GetCategoryName(document, (long)category) : null;
    }

    /// <inheritdoc />
    public double GetElevation(object level)
    {
        return ((Level)level).Elevation;
    }

    /// <inheritdoc />
    public string? GetMark(object element)
    {
        return ((Element)element).m_proxy.Mark;
    }

    /// <inheritdoc />
    public string GetIfcGuid(object element)
    {
        return ((Element)element).m_proxy.IfcGuid;
    }

    /// <inheritdoc />
    public bool CanDelete(object element)
    {
        return element is Element { IsValidObject: true, m_proxy.CanBeDeleted: true };
    }

    /// <inheritdoc />
    public int DeleteElements(Document document, IReadOnlyCollection<long> elementIds)
    {
        return document.m_proxy.Delete([..elementIds.Select(document.m_proxy.FindElement).OfType<SampleElement>()]).Count;
    }

    private void OnSessionTransactionCommitted(object? sender, TransactionCommittedEventArgs eventArgs)
    {
        var transaction = eventArgs.Transaction;
        var elements = transaction.AddedElements.Concat(transaction.ModifiedElements).Concat(transaction.DeletedElements);
        DocumentChanged?.Invoke(this, new DocumentChangedEventArgs<Document>(transaction.Document.Object, [..elements.Select(static element => element.Id)]));
    }
}
