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

namespace RevitLookup.Backend.Inspection;

/// <summary>
///     Defines a contract that lists the commands of the objects and runs them.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitActions<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Returns the commands of an object and checks their conditions.
    /// </summary>
    /// <param name="value">The object that a person selected.</param>
    /// <param name="document">The document of the object.</param>
    /// <returns>The commands, or an empty list if the object has none.</returns>
    IReadOnlyList<ObjectAction> GetActions(object value, TDocument? document);

    /// <summary>
    ///     Checks the condition of a command and runs it.
    /// </summary>
    /// <param name="actionId">The <see cref="ObjectAction.Id" /> of the command.</param>
    /// <param name="value">The object.</param>
    /// <param name="document">The document of the object.</param>
    /// <returns>The objects that the command found, or <see langword="null" /> if the object has no such command or the condition isn't true.</returns>
    /// <exception cref="OperationCanceledException">A person canceled the command in Revit, or Revit rolled back its transaction.</exception>
    IReadOnlyList<object>? RunAction(string actionId, object value, TDocument? document);
}
