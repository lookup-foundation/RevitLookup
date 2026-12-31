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

using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Inspection.Paths;

/// <summary>
///     Finds the objects at the paths that a client requests.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="model">The model that finds the objects.</param>
/// <param name="selection">The selection in the window of Revit.</param>
/// <remarks>Only the Revit thread runs the steps.</remarks>
internal sealed class ObjectFinder<TDocument>(OpenObjects<TDocument> objects, IRevitModel<TDocument> model, IRevitSelection<TDocument> selection) where TDocument : class
{
    private const string SelectionStart = "Selection";

    /// <summary>
    ///     Finds the object at a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for the active document.</param>
    /// <returns>The steps of the request. The last step returns the object.</returns>
    /// <exception cref="ContractException">A part of the path has no object, or the document is closed.</exception>
    public IEnumerable<InspectedSource<TDocument>?> Find(string path, string? documentId)
    {
        var steps = PathStep.Parse(path);
        var document = documentId is null
            ? model.ActiveDocument
            : model.FindDocument(documentId) ?? throw new ContractException(new DocumentClosedError());

        // The path of an element in a linked document starts in the document with the link
        if (document is not null && model.GetPathStart(document) is { } documentPath && path.StartsWith($"{documentPath}.", StringComparison.Ordinal))
        {
            document = model.GetHostDocument(document);
        }

        var (start, name, nameLength) = FindStart(steps, document);
        var source = new InspectedSource<TDocument>(start, model.GetDocument(start) ?? document, model.GetPathStart(start) ?? name);
        var reader = new PathReader<TDocument>(model, objects.Composer, new MemberList<TDocument>(objects.Composer, source), [..steps.Skip(nameLength)]);

        while (reader.ReadNext())
        {
            yield return null;
            model.EnsureExists(source);
        }

        if (reader.MissingStep is { } missingStep)
        {
            yield return ReferenceEquals(missingStep, steps[^1]) && FindFailedVariant(reader.Owner, missingStep) is { } variant
                ? variant
                : throw new ContractException(new NotFoundError { MissingPart = missingStep.ToString() });
            yield break;
        }

        yield return null;
        yield return reader.Source;
    }

    /// <summary>
    ///     Finds the object at the start of a path and the number of the steps in its name.
    /// </summary>
    /// <remarks>The name of an identifier has several steps, for example <c>SpecTypeId.Boolean.YesNo</c>.</remarks>
    private (object Start, string Name, int NameLength) FindStart(IReadOnlyList<PathStep> steps, TDocument? document)
    {
        var name = string.Empty;

        foreach (var (index, step) in steps.TakeWhile(static step => step is MemberStep).Index())
        {
            name = index == 0 ? step.ToString() : $"{name}.{step}";

            if ((name == SelectionStart ? FindSelection(document) : model.FindPathStart(name, document)) is { } start)
            {
                return (start, name, index + 1);
            }
        }

        throw new ContractException(new NotFoundError { MissingPart = steps[0].ToString() });
    }

    private List<object>? FindSelection(TDocument? document)
    {
        return document is not null && selection.GetSelection(document) is { } references
            ? [..references.References.Select(reference => selection.FindObject(document, reference)?.Value).OfType<object>()]
            : null;
    }

    /// <summary>
    ///     Finds the variant that a step selects if the variant has an exception.
    /// </summary>
    private InspectedSource<TDocument>? FindFailedVariant(InspectedSource<TDocument> collection, PathStep step)
    {
        return step is ItemStep itemStep
               && ItemSteps.Create(collection.Value).FindIndex(itemStep) is { } index
               && objects.CreateItems((IEnumerable<IVariant>)collection.Value, collection).ElementAt(index) is { Exception: not null } variant
            ? variant
            : null;
    }
}
