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

namespace RevitLookup.Backend.Inspection.Actions;

/// <summary>
///     Defines a contract that runs the commands of Revit for its objects.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitActions<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Returns the kind of the command that an object has.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The kind, or <see langword="null" /> if the object has no command.</returns>
    RevitActionKind? GetKind(object value);

    /// <summary>
    ///     Checks whether Revit permits the command of an object now.
    /// </summary>
    /// <param name="value">The object with a command.</param>
    /// <param name="document">The document of the object, or <see langword="null" /> if no document is open.</param>
    /// <returns><see langword="true" /> if Revit permits the command; otherwise, <see langword="false" />.</returns>
    bool CanRun(object value, TDocument? document);

    /// <summary>
    ///     Runs the command of an object.
    /// </summary>
    /// <param name="value">The object with a command.</param>
    /// <param name="document">The document of the object, or <see langword="null" /> if no document is open.</param>
    /// <returns>The objects that the command found, or an empty list if it returns none.</returns>
    IReadOnlyList<object> Run(object value, TDocument? document);
}
