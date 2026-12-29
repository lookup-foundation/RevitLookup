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
using RevitLookup.Desktop.Inspector.Members;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents the reason why the window can't show an object.
/// </summary>
internal sealed record InspectorFailure
{
    private InspectorFailure()
    {
    }

    /// <summary>
    ///     Gets the <see cref="InspectorFailure" /> of a reading that a person canceled before the first response.
    /// </summary>
    public static InspectorFailure Canceled { get; } = new() { Title = "The reading was canceled" };

    /// <summary>
    ///     Gets the <see cref="InspectorFailure" /> of a set whose objects are all deleted.
    /// </summary>
    public static InspectorFailure ObjectsDeleted { get; } = new() { Title = "The objects are deleted", Reason = "Undo the deletion in Revit or select other objects." };

    /// <summary>
    ///     Gets the statement of the problem.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    ///     Gets the text that explains the problem, or an empty text if <see cref="Title" /> is sufficient.
    /// </summary>
    public string Reason { get; private init; } = string.Empty;

    /// <summary>
    ///     Creates an <see cref="InspectorFailure" /> from the error of a request.
    /// </summary>
    /// <param name="exception">The exception of the request.</param>
    /// <returns>The <see cref="InspectorFailure" />.</returns>
    public static InspectorFailure Create(Exception exception)
    {
        return (exception as RemoteRpcException)?.DeserializedErrorData switch
        {
            ObjectDeletedError => new InspectorFailure { Title = "The object is deleted", Reason = "Undo the deletion in Revit or select another object." },
            DocumentClosedError => new InspectorFailure { Title = "The document is closed", Reason = "Open the document in Revit and select the object again." },
            CommonErrorData { TypeName: { } typeName } error => new InspectorFailure { Title = "The reading of the object failed", Reason = $"{TypeName.Shorten(typeName)}: {error.Message}" },
            _ => new InspectorFailure { Title = "The reading of the object failed", Reason = exception.Message }
        };
    }
}
