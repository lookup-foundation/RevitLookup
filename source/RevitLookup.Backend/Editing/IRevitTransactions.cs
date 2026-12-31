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

namespace RevitLookup.Backend.Editing;

/// <summary>
///     Defines a contract that runs the changes of a document in a transaction.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitTransactions<in TDocument> where TDocument : class
{
    /// <summary>
    ///     Checks whether Revit rejected a call because no transaction is open.
    /// </summary>
    /// <param name="exception">The exception of the call.</param>
    /// <returns><see langword="true" /> if the call requires a transaction; otherwise, <see langword="false" />.</returns>
    bool IsTransactionRequired(Exception exception);

    /// <summary>
    ///     Runs a call in a transaction.
    /// </summary>
    /// <param name="document">The document that the call changes.</param>
    /// <param name="name">The name of the transaction.</param>
    /// <param name="call">The call, which returns <see langword="true" /> to commit the transaction.</param>
    /// <returns>The warnings of Revit.</returns>
    /// <exception cref="Contracts.Errors.ContractException">Revit rolled back the transaction.</exception>
    /// <remarks>An exception of the call rolls back the transaction.</remarks>
    IReadOnlyList<string> RunInTransaction(TDocument document, string name, Func<bool> call);
}
