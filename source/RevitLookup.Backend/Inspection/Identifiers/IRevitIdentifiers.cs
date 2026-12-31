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
using RevitLookup.Contracts.Identifiers;

namespace RevitLookup.Backend.Inspection.Identifiers;

/// <summary>
///     Defines a contract that lists the identifiers of the Revit API, reads their labels, and finds their objects.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal interface IRevitIdentifiers<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Gets the classes with the identifiers.
    /// </summary>
    /// <remarks>Any thread can read the names.</remarks>
    IReadOnlyList<IdentifierClass> Classes { get; }

    /// <summary>
    ///     Reads the label and the value of an identifier.
    /// </summary>
    /// <param name="className">The name of the class.</param>
    /// <param name="identifier">The identifier of the class.</param>
    /// <returns>The identifier. If Revit refuses the label, the identifier has none.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    ApiIdentifier Read(string className, ApiIdentifier identifier);

    /// <summary>
    ///     Finds the object of an identifier.
    /// </summary>
    /// <param name="path">The names of the class and of the identifier, for example <c>BuiltInCategory.OST_Walls</c>.</param>
    /// <param name="document">The document of the parameter or the category.</param>
    /// <returns>The parameter without an element, the category, or the identifier of the API. <see langword="null" /> if the API doesn't declare the identifier.</returns>
    /// <exception cref="ContractException">No document is open, or the document has no object for the identifier.</exception>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    object? FindObject(string path, TDocument? document);
}
