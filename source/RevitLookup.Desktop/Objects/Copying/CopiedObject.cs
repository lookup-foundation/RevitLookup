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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Objects.Copying;

/// <summary>
///     Represents an object with the texts that find it in Revit and in an add-in.
/// </summary>
internal sealed record CopiedObject
{
    private CopiedObject(InspectedObject content)
    {
        Content = content;
    }

    /// <summary>
    ///     Gets the description of the object.
    /// </summary>
    public InspectedObject Content { get; }

    /// <summary>
    ///     Gets the path that opens the object, or <see langword="null" /> if it has none.
    /// </summary>
    public string? Path { get; private init; }

    /// <summary>
    ///     Gets the C# expression that returns the object, or <see langword="null" /> if it has none.
    /// </summary>
    public CodeExpression? Code { get; private init; }

    /// <summary>
    ///     Creates a <see cref="CopiedObject" />.
    /// </summary>
    /// <param name="content">The description of the object.</param>
    /// <param name="session">The session with the open documents.</param>
    /// <param name="documentId">The identifier of the document with the object that returned this one, or <see langword="null" />.</param>
    /// <param name="hasPath"><see langword="true" /> if Revit finds the object by the members in its path; <see langword="false" /> if only an object with its own key has a path.</param>
    /// <param name="source">The C# expression of the member or the item that returned the object, or <see langword="null" />.</param>
    /// <returns>The <see cref="CopiedObject" />.</returns>
    /// <remarks>
    ///     The path of an object in a linked document starts with the ID of the link.
    ///     Without this ID, the object has neither a path nor an expression, because the same ID identifies another element in the document that a person opened.
    /// </remarks>
    public static CopiedObject Create(InspectedObject content, RevitSession session, string? documentId = null, bool hasPath = false, CodeExpression? source = null)
    {
        var ownDocumentId = content.Element?.DocumentId ?? documentId;
        var path = ValuePath.TryParse(content.Path, out var parsedPath) ? parsedPath : null;
        if (ownDocumentId is not null && path?.Steps.Contains(ValuePath.LinkedDocumentStep) is not true && session.State.Documents.All(document => document.Id != ownDocumentId))
        {
            return new CopiedObject(content);
        }

        var start = CodeExpression.CreateStart(content, session.RevitVersion);
        var hasKey = start is not null || path?.Steps.Count == 0;

        return new CopiedObject(content)
        {
            Path = hasKey || hasPath ? content.Path : null,
            Code = start ?? source?.CreateObject(content)
        };
    }
}
