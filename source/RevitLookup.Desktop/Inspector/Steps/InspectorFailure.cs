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

using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Values;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace RevitLookup.Desktop.Inspector.Steps;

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
    ///     Gets the <see cref="InspectorFailure" /> of a deleted object.
    /// </summary>
    public static InspectorFailure ObjectDeleted { get; } = new() { Title = "The object is deleted", Reason = "Undo the deletion in Revit or select another object" };

    /// <summary>
    ///     Gets the <see cref="InspectorFailure" /> of a set whose objects are all deleted.
    /// </summary>
    public static InspectorFailure ObjectsDeleted { get; } = new() { Title = "The objects are deleted", Reason = "Undo the deletion in Revit or select other objects" };

    /// <summary>
    ///     Gets the <see cref="InspectorFailure" /> of an object whose identifier the add-in doesn't know.
    /// </summary>
    /// <remarks>If the object has a path, <see cref="InspectorViewModel.Refresh" /> opens it again.</remarks>
    public static InspectorFailure ObjectUnknown { get; } = new() { Title = "Reading the object failed", Reason = "Select the object again" };

    /// <summary>
    ///     Gets the statement of the problem.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    ///     Gets the text that explains the problem, or an empty text if <see cref="Title" /> is sufficient.
    /// </summary>
    public string Reason { get; private init; } = string.Empty;

    /// <summary>
    ///     Gets the exception of Revit, or <see langword="null" /> if the reason is another one.
    /// </summary>
    public ErrorValue? Error { get; private init; }

    /// <summary>
    ///     Creates an <see cref="InspectorFailure" /> from the error of a request.
    /// </summary>
    /// <param name="exception">The exception of the request.</param>
    /// <returns>The <see cref="InspectorFailure" />.</returns>
    public static InspectorFailure Create(Exception exception)
    {
        return (exception as RemoteRpcException)?.DeserializedErrorData switch
        {
            ObjectDeletedError => ObjectDeleted,
            NotFoundError => ObjectUnknown,
            DocumentClosedError => new InspectorFailure { Title = "The document is closed", Reason = "Open the document in Revit and select the object again" },
            CommonErrorData { TypeName: { } typeName } error => Create(new ErrorValue { Type = TypeName.Shorten(typeName), Message = error.Message ?? string.Empty }),
            _ => new InspectorFailure { Title = "Reading the object failed", Reason = exception.Message }
        };
    }

    /// <summary>
    ///     Creates an <see cref="InspectorFailure" /> from the exception of the call that returns an object.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The <see cref="InspectorFailure" />.</returns>
    public static InspectorFailure Create(MemberExceptionInfo exception)
    {
        return Create(ValueFormatter.Format(exception));
    }

    private static InspectorFailure Create(ErrorValue error)
    {
        return new InspectorFailure { Title = "Reading the object failed", Reason = error.Text, Error = error };
    }
}
