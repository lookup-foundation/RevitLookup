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

using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Inspection.Actions;

/// <summary>
///     Represents the commands of the open objects.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="actions">The commands of Revit for its objects.</param>
/// <param name="selection">The selection in the window of Revit.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="transactions">The transactions of the documents.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class ObjectActions<TDocument>(IRevitActions<TDocument> actions, IRevitSelection<TDocument> selection, IRevitDocuments<TDocument> documents, IRevitElements<TDocument> elements, IRevitTransactions<TDocument> transactions) where TDocument : class
{
    private const string SelectId = "select";
    private const string ShowId = "show";
    private const string DeleteId = "delete";

    /// <summary>
    ///     Returns the commands of an object and checks their conditions.
    /// </summary>
    /// <param name="source">The object that a person selected.</param>
    /// <returns>The commands, or an empty list if the object has none.</returns>
    public IReadOnlyList<ObjectAction> GetActions(InspectedSource<TDocument> source)
    {
        var objectActions = new List<ObjectAction>();
        if (selection.GetReferences(source.Value) is { } references)
        {
            var canSelect = references.Count > 0 && source.Document is { } document && documents.FindLink(document) is null;
            objectActions.Add(new ObjectAction { Id = SelectId, Name = "Select in Revit", Shortcut = "F6", CanExecute = canSelect, ChangesModel = false });
            objectActions.Add(new ObjectAction { Id = ShowId, Name = "Zoom to Selection", Shortcut = "F7", CanExecute = canSelect && selection.CanShow(source), ChangesModel = false });
        }

        if (elements.GetElementId(source.Value) is not null)
        {
            objectActions.Add(new ObjectAction { Id = DeleteId, Name = "Delete", Shortcut = "Delete", CanExecute = elements.CanDelete(source.Value), ChangesModel = true });
        }

        if (actions.GetKind(source.Value) is { } kind)
        {
            objectActions.Add(CreateAction(kind, actions.CanRun(source.Value, source.Document)));
        }

        return objectActions;
    }

    /// <summary>
    ///     Checks the condition of a command and runs it.
    /// </summary>
    /// <param name="actionId">The <see cref="ObjectAction.Id" /> of the command.</param>
    /// <param name="source">The object.</param>
    /// <returns>The objects that the command found, or an empty list if it returns none.</returns>
    /// <exception cref="ContractException">The object has no such command, its condition isn't true, or Revit rolled back the deletion.</exception>
    public IReadOnlyList<object> Run(string actionId, InspectedSource<TDocument> source)
    {
        if (!GetActions(source).Any(action => action.Id == actionId && action.CanExecute))
        {
            throw new ContractException(new NotFoundError { MissingPart = actionId });
        }

        switch (actionId)
        {
            case SelectId:
                selection.Select(selection.FindReferences(source)!);
                return [];
            case ShowId:
                selection.Show(selection.FindReferences(source)!);
                return [];
            case DeleteId:
                Delete(source);
                return [];
            default:
                return actions.Run(source.Value, source.Document);
        }
    }

    private void Delete(InspectedSource<TDocument> source)
    {
        var document = source.Document!;
        var elementId = elements.GetElementId(source.Value)!.Value;
        transactions.RunInTransaction(document, $"Delete {elements.GetElementName(source.Value)}", () => elements.DeleteElements(document, [elementId]) > 0);
    }

    private static ObjectAction CreateAction(RevitActionKind kind, bool canRun)
    {
        return kind switch
        {
            RevitActionKind.RunInRevit => new ObjectAction { Id = "runInRevit", Name = "Run in Revit", CanExecute = canRun, ChangesModel = false },
            RevitActionKind.CheckModel => new ObjectAction { Id = "checkModel", Name = "Check the Model", CanExecute = canRun, ChangesModel = false },
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
        };
    }
}
