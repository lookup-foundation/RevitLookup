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

using RevitLookup.Contracts.Errors;
using RevitLookup.Desktop.Inspector;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Reference;

/// <summary>
///     Represents the reason why the window can't show the object of an identifier.
/// </summary>
/// <param name="Title">The statement of the problem.</param>
/// <param name="Reason">The text that explains the problem.</param>
internal sealed record IdentifierFailure(string Title, string Reason)
{
    /// <summary>
    ///     Creates an <see cref="IdentifierFailure" /> from the error of a request.
    /// </summary>
    /// <param name="identifier">The identifier of the object.</param>
    /// <param name="exception">The exception of the request.</param>
    /// <returns>The <see cref="IdentifierFailure" />.</returns>
    public static IdentifierFailure Create(IdentifierRow identifier, RemoteRpcException exception)
    {
        switch (exception.DeserializedErrorData)
        {
            case NotFoundError when identifier.IsCategory:
                return new IdentifierFailure("No such category in the document", $"The active document doesn't contain the category {identifier.Name}.");
            case NotFoundError when identifier.IsParameter:
                return new IdentifierFailure("No such parameter in the document", $"The active document doesn't contain the parameter {identifier.Name}.");
            case DocumentClosedError:
                return new IdentifierFailure("No open document", "Open a project or a family in Revit and try again.");
            default:
                var failure = InspectorFailure.Create(exception);
                return new IdentifierFailure(failure.Title, failure.Reason);
        }
    }
}
