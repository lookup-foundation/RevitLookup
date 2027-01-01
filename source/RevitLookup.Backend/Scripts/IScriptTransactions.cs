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

#if NET
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Scripts;

/// <summary>
///     Defines a contract that starts the transaction groups around a script.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
public interface IScriptTransactions<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Activates an open document.
    /// </summary>
    /// <param name="document">The document that the script receives as the active one.</param>
    /// <exception cref="InvalidOperationException">Revit can't activate the document.</exception>
    void Activate(TDocument document);

    /// <summary>
    ///     Checks whether Revit prohibits a transaction in a document.
    /// </summary>
    /// <param name="document">The open document.</param>
    /// <returns><see langword="true" /> if a script can't change the document; otherwise, <see langword="false" />.</returns>
    bool IsReadOnly(TDocument document);

    /// <summary>
    ///     Checks whether a document has a transaction that didn't end.
    /// </summary>
    /// <param name="document">The open document.</param>
    /// <returns><see langword="true" /> if a transaction is open; otherwise, <see langword="false" />.</returns>
    bool HasOpenTransaction(TDocument document);

    /// <summary>
    ///     Starts a transaction group.
    /// </summary>
    /// <param name="document">The document of the group.</param>
    /// <param name="name">The name of the changes in the undo list.</param>
    /// <returns>The group. <see cref="IDisposable.Dispose" /> undoes the changes of a group that didn't end.</returns>
    ITransactionGroup StartGroup(TDocument document, string name);

    /// <summary>
    ///     Reports the messages of Revit about the transactions of a script and ends a failed transaction without a dialog.
    /// </summary>
    /// <param name="onFailure">The method that receives the messages.</param>
    /// <returns>The subscription. <see cref="IDisposable.Dispose" /> ends it.</returns>
    IDisposable CollectFailures(Action<FailureOutput> onFailure);
}

/// <summary>
///     Defines a contract that ends the transaction group of one document.
/// </summary>
public interface ITransactionGroup : IDisposable
{
    /// <summary>
    ///     Saves the changes in the model as one entry of the undo list.
    /// </summary>
    /// <exception cref="InvalidOperationException">The script didn't end its transaction or its transaction group.</exception>
    void Assimilate();

    /// <summary>
    ///     Undoes the changes.
    /// </summary>
    /// <exception cref="InvalidOperationException">The script didn't end its transaction or its transaction group.</exception>
    void RollBack();
}
#endif
