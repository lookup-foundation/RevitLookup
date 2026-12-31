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

using RevitLookup.Backend.Scripts;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Scripts;

/// <summary>
///     Represents the transactions of a script in one document that a person undoes together.
/// </summary>
/// <param name="document">The document.</param>
/// <param name="name">The name that the undo list shows.</param>
internal sealed class EmulatedTransactionGroup(SampleDocument document, string name) : ITransactionGroup
{
    /// <summary>
    ///     The number of the transactions that <see cref="RollBack" /> doesn't undo.
    /// </summary>
    private int _savedCount = document.Transactions.Count;

    /// <inheritdoc />
    public void Assimilate()
    {
        var transactions = FindTransactions();
        document.Transactions.RemoveAll(transactions.Contains);
        document.Transactions.Add(new ModelTransaction
        {
            Name = name,
            Document = document,
            ModifiedElements = [.. transactions.SelectMany(static transaction => transaction.ModifiedElements).Distinct()],
            DeletedElements = [.. transactions.SelectMany(static transaction => transaction.DeletedElements)],
            Undo = () => transactions.ForEach(static transaction => transaction.Undo!.Invoke())
        });

        _savedCount = document.Transactions.Count;
    }

    /// <inheritdoc />
    public void RollBack()
    {
        FindTransactions().ForEach(document.Session.Undo);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        document.OpenTransaction?.RollBack();
        RollBack();
    }

    /// <summary>
    ///     Selects the transactions of the script, from the last one to the first one.
    /// </summary>
    private List<ModelTransaction> FindTransactions()
    {
        return [.. document.Transactions.Skip(_savedCount).Reverse()];
    }
}
