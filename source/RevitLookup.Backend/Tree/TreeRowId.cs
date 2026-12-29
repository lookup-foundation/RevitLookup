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

using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Converts the identifier of a row to the names of its place in the tree.
/// </summary>
/// <remarks>The identifier of a branch selects the same group after a change of the model.</remarks>
internal static class TreeRowId
{
    /// <summary>
    ///     The place of a document among several open ones: its identifier and the grouping.
    /// </summary>
    public const string Document = "document";

    /// <summary>
    ///     The place of a group: the identifier of the document, the grouping, and the names of the groups.
    /// </summary>
    public const string Group = "group";

    /// <summary>
    ///     The place of a view: the identifier of the document, the ID of the view, and the names of the groups.
    /// </summary>
    public const string View = "view";

    /// <summary>
    ///     The place of an object that the Revit API starts from: its path.
    /// </summary>
    public const string EntryPoint = "revit";

    /// <summary>
    ///     The place of a search result: the number of the search and the part of its result.
    /// </summary>
    public const string Search = "search";

    private const char Separator = '/';

    /// <summary>
    ///     Creates the identifier of a row.
    /// </summary>
    /// <param name="names">The kind of the place and its names.</param>
    /// <returns>The identifier.</returns>
    public static string Create(params string[] names)
    {
        return string.Join(Separator, names.Select(Uri.EscapeDataString));
    }

    /// <summary>
    ///     Adds a name to the identifier of a row.
    /// </summary>
    /// <param name="rowId">The identifier of the parent.</param>
    /// <param name="name">The name of the child, which no other child of the parent has.</param>
    /// <returns>The identifier of the child.</returns>
    public static string Append(string rowId, string name)
    {
        return $"{rowId}{Separator}{Uri.EscapeDataString(name)}";
    }

    /// <summary>
    ///     Creates the identifier of the row of an element.
    /// </summary>
    /// <param name="rowId">The identifier of the parent.</param>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The identifier of the element. No branch has the same one, because the names in it have no number sign.</returns>
    public static string AppendElement(string rowId, long elementId)
    {
        return $"{rowId}#{ValueText.Format(elementId)}";
    }

    /// <summary>
    ///     Returns the names in an identifier.
    /// </summary>
    /// <param name="rowId">The identifier of a row.</param>
    /// <returns>The kind of the place and its names.</returns>
    public static string[] Parse(string rowId)
    {
        return Array.ConvertAll(rowId.Split(Separator), Uri.UnescapeDataString);
    }

    /// <summary>
    ///     Creates the error of a row that the tree doesn't contain.
    /// </summary>
    /// <param name="rowId">The identifier of the row.</param>
    /// <returns>The error.</returns>
    public static ContractException CreateMissingException(string rowId)
    {
        return new ContractException(new NotFoundError { MissingPart = rowId });
    }
}
