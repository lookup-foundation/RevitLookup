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
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Creates the rows of the tree.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="describer">The describer of the objects that a path returned.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class TreeRowFactory<TDocument>(OpenObjects<TDocument> objects, ObjectDescriber<TDocument> describer, IRevitDocuments<TDocument> documents, IRevitObjects<TDocument> revitObjects, IRevitElements<TDocument> elements) where TDocument : class
{
    /// <summary>
    ///     Creates the row of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="rowId">The identifier of the row.</param>
    /// <param name="childCount">The number of children, or <see langword="null" /> if it isn't known.</param>
    /// <param name="batch">The objects of the response.</param>
    /// <returns>The row.</returns>
    public TreeRow CreateDocument(TDocument document, string rowId, int? childCount, ObjectBatch<TDocument> batch)
    {
        return new TreeRow
        {
            RowId = rowId,
            Name = documents.GetDocumentName(document),
            ObjectId = batch.Add(objects.CreateSource(document, document)),
            DocumentId = documents.GetDocumentId(document),
            HasChildren = childCount is null or > 0,
            ChildCount = childCount
        };
    }

    /// <summary>
    ///     Creates the row of the active view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <param name="viewId">The ID of the view.</param>
    /// <param name="document">The document of the view.</param>
    /// <param name="batch">The objects of the response.</param>
    /// <returns>The row.</returns>
    public TreeRow CreateActiveView(object view, long viewId, TDocument document, ObjectBatch<TDocument> batch)
    {
        var hasChildren = elements.HasVisibleElements(document, viewId);

        return new TreeRow
        {
            RowId = TreeRowId.Create(TreeRowId.View, documents.GetDocumentId(document), ValueText.Format(viewId)),
            Name = elements.GetElementName(view),
            Description = "Active view",
            ObjectId = batch.Add(objects.CreateSource(view, document)),
            HasChildren = hasChildren,
            ChildCount = hasChildren ? null : 0
        };
    }

    /// <summary>
    ///     Creates the row of a group of elements.
    /// </summary>
    /// <param name="branch">The group.</param>
    /// <param name="parentId">The identifier of the parent row.</param>
    /// <returns>The row.</returns>
    public static TreeRow CreateBranch(ElementBranch branch, string parentId)
    {
        return CreateBranch(TreeRowId.Append(parentId, branch.Key), branch.Name, branch.ElementCount, branch.ChildCount);
    }

    /// <summary>
    ///     Creates the row of a group of objects.
    /// </summary>
    /// <param name="rowId">The identifier of the row.</param>
    /// <param name="name">The name of the group.</param>
    /// <param name="objectCount">The number of the objects.</param>
    /// <param name="childCount">The number of children.</param>
    /// <returns>The row.</returns>
    public static TreeRow CreateBranch(string rowId, string name, int objectCount, int childCount)
    {
        return new TreeRow
        {
            RowId = rowId,
            Name = name,
            Description = FormatCount(objectCount),
            HasChildren = childCount > 0,
            ChildCount = childCount
        };
    }

    /// <summary>
    ///     Creates the row of an element.
    /// </summary>
    /// <param name="entry">The element.</param>
    /// <param name="index">The index of the document.</param>
    /// <param name="parentId">The identifier of the parent row.</param>
    /// <param name="parentName">The name of the parent row.</param>
    /// <param name="batch">The objects of the response.</param>
    /// <returns>The row, or <see langword="null" /> if the document doesn't contain the element.</returns>
    /// <remarks>If the name repeats the name of the parent, the row has the ID as its name and the mark as its text.</remarks>
    public TreeRow? CreateElement(ElementEntry entry, ElementIndex<TDocument> index, string parentId, string parentName, ObjectBatch<TDocument> batch)
    {
        var elementId = entry.Properties.ElementId;

        if (elements.FindElement(index.Document, elementId) is not { } element)
        {
            return null;
        }

        var name = index.GetName(entry);
        var id = ValueText.Format(elementId);
        var hasDistinctName = name.Length > 0 && !name.Equals(parentName, StringComparison.OrdinalIgnoreCase);

        return new TreeRow
        {
            RowId = TreeRowId.AppendElement(parentId, elementId),
            Name = hasDistinctName ? name : id,
            Description = hasDistinctName ? id : elements.GetMark(element) is { Length: > 0 } mark ? mark : null,
            ObjectId = batch.Add(objects.CreateSource(element, index.Document)),
            HasChildren = false,
            ChildCount = 0
        };
    }

    /// <summary>
    ///     Creates the row of an object that the Revit API starts from.
    /// </summary>
    /// <param name="entryPoint">The object or the group.</param>
    /// <param name="level">The objects with the same parent.</param>
    /// <param name="batch">The objects of the response.</param>
    /// <returns>The row.</returns>
    public TreeRow CreateEntryPoint(EntryPoint entryPoint, IReadOnlyList<EntryPoint> level, ObjectBatch<TDocument> batch)
    {
        var childCount = entryPoint.GetChildren?.Invoke().Count ?? 0;

        if (entryPoint.Value is not { } value)
        {
            return CreateBranch(TreeRowId.Create(TreeRowId.EntryPoint, entryPoint.Path), entryPoint.Name, childCount, childCount);
        }

        return new TreeRow
        {
            RowId = TreeRowId.Create(TreeRowId.EntryPoint, entryPoint.Path),
            Name = entryPoint.Name,
            Description = entryPoint.ChildLabel is { } childLabel ? FormatCount(childCount, childLabel) : GetDescription(value, ObjectType.FromValue(value), entryPoint.Name, level),
            ObjectId = Open(entryPoint, batch),
            HasChildren = childCount > 0,
            ChildCount = childCount
        };
    }

    /// <summary>
    ///     Creates the row of the running Revit.
    /// </summary>
    /// <param name="root">The running Revit.</param>
    /// <param name="rowId">The identifier of the row.</param>
    /// <param name="childCount">The number of children.</param>
    /// <param name="batch">The objects of the response.</param>
    /// <returns>The row.</returns>
    public TreeRow CreateRoot(EntryPoint root, string rowId, int childCount, ObjectBatch<TDocument> batch)
    {
        return new TreeRow
        {
            RowId = rowId,
            Name = root.Name,
            ObjectId = Open(root, batch),
            HasChildren = childCount > 0,
            ChildCount = childCount
        };
    }

    /// <summary>
    ///     Creates the row of an object that a path returned.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <param name="rowId">The identifier of the row.</param>
    /// <param name="batch">The objects of the response.</param>
    /// <returns>The row.</returns>
    public TreeRow CreateValue(InspectedSource<TDocument> source, string rowId, ObjectBatch<TDocument> batch)
    {
        var description = describer.Describe(batch.Add(source), source);

        return new TreeRow
        {
            RowId = rowId,
            Name = description.Name,
            Description = description.Element is { } element ? ValueText.Format(element.ElementId) : GetDescription(source.Value, source.Type, description.Name, level: []),
            ObjectId = description.ObjectId,
            HasChildren = false,
            ChildCount = 0
        };
    }

    private string Open(EntryPoint entryPoint, ObjectBatch<TDocument> batch)
    {
        return batch.Add(new InspectedSource<TDocument>(entryPoint.Value!, documents.ActiveDocument, entryPoint.Path));
    }

    /// <summary>
    ///     Returns the text of the descriptor or the class of an object.
    /// </summary>
    /// <remarks>The class doesn't distinguish the objects if the whole level has the same one.</remarks>
    private string? GetDescription(object value, ObjectType type, string name, IReadOnlyList<EntryPoint> level)
    {
        var descriptor = objects.Composer.ReadObject(value, documents.ActiveDocument).Descriptor;

        if (revitObjects.GetRowText(descriptor) is { Length: > 0 } text)
        {
            return text;
        }

        var isSharedType = level.Count > 1 && level.All(entryPoint => entryPoint.Value is { } neighbor && ObjectType.FromValue(neighbor) == type);

        return isSharedType || type.Name == name ? null : type.Name;
    }

    private static string FormatCount(int count, string label)
    {
        return count == 1 ? $"{FormatCount(count)} {label}" : $"{FormatCount(count)} {label}s";
    }

    private static string FormatCount(int count)
    {
        return count.ToString("N0", CultureInfo.InvariantCulture);
    }
}
