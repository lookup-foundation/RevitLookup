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

#if REVIT2025_OR_GREATER
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Scripts;

/// <summary>
///     Defines a contract that starts the transactions around a script.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitTransactions<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Activates an open document.
    /// </summary>
    /// <param name="document">The document that the script receives as the active one.</param>
    /// <exception cref="InvalidOperationException">Revit can't activate the document.</exception>
    void Activate(TDocument document);

    /// <summary>
    ///     Starts a transaction group in each open document.
    /// </summary>
    /// <param name="name">The name of the changes in the undo list.</param>
    /// <param name="onFailure">The method that receives the messages of Revit about the transactions of the script.</param>
    /// <returns>The groups. <see cref="IDisposable.Dispose" /> rolls back the groups that didn't end.</returns>
    ITransactionScope Start(string name, Action<FailureOutput> onFailure);
}

/// <summary>
///     Defines a contract that ends the transaction groups around a script.
/// </summary>
internal interface ITransactionScope : IDisposable
{
    /// <summary>
    ///     Gets a value indicating whether the script changed a document.
    /// </summary>
    bool HasChanges { get; }

    /// <summary>
    ///     Saves the changes in the models as one entry of the undo list.
    /// </summary>
    /// <exception cref="InvalidOperationException">The script didn't end its transaction.</exception>
    void Commit();

    /// <summary>
    ///     Undoes the changes.
    /// </summary>
    /// <exception cref="InvalidOperationException">The script didn't end its transaction.</exception>
    void RollBack();
}
#endif
