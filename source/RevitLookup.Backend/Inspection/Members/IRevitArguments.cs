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

using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Defines a contract that converts the texts of arguments to the values of the Revit API.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitArguments<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Returns the kind of the text that describes a value of a Revit type.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns>The kind of the text that <see cref="ParseArgument" /> converts, or <see cref="ArgumentKind.Unsupported" /> if the method converts no text to a value of the type.</returns>
    ArgumentKind GetArgumentKind(Type type);

    /// <summary>
    ///     Checks whether a document contains the objects of a type, for example the elements.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns><see langword="true" /> if the text of an argument is the ID of an object of the document; otherwise, <see langword="false" />.</returns>
    bool IsDocumentObject(Type type);

    /// <summary>
    ///     Converts the text of an argument to a value of a Revit type.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="type">The type of the parameter.</param>
    /// <param name="document">The document of the object.</param>
    /// <returns>The value, or <see langword="null" /> if the text doesn't describe a value of the type.</returns>
    object? ParseArgument(string text, Type type, TDocument? document);
}
