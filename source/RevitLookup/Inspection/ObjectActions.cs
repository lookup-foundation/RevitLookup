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

using RevitLookup.Backend.Inspection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Descriptors;

namespace RevitLookup.Inspection;

/// <summary>
///     Represents the commands that the descriptors of this Revit define for the objects.
/// </summary>
internal sealed class ObjectActions : IRevitActions<Document>
{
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
            throw new OperationCanceledException(exception.Message, exception);
        }
    }
}
