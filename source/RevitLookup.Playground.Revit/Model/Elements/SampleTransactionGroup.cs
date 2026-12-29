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

using RevitLookup.Playground.Revit.Model.Session;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents the transactions of a document that a person undoes together.
/// </summary>
/// <param name="document">The document.</param>
/// <param name="name">The name that the undo list shows.</param>
internal sealed class SampleTransactionGroup(SampleDocument document, string name) : IDisposable
{
    private int _startIndex;

    /// <summary>
    ///     Gets the name that the undo list shows.
    /// </summary>
    public string Name => name;

    /// <summary>
    ///     Gets the state of the group.
    /// </summary>
    public TransactionStatus Status { get; private set; } = TransactionStatus.Uninitialized;

    /// <summary>
    ///     Starts the group.
    /// </summary>
    /// <returns>The state of the group.</returns>
    public TransactionStatus Start()
    {
        _startIndex = document.Session.Transactions.Count;

        return Status = TransactionStatus.Started;
    }

    /// <summary>
    ///     Replaces the transactions of the group with one entry of the undo list.
    /// </summary>
    /// <returns>The state of the group.</returns>
    public TransactionStatus Assimilate()
    {
        var transactions = FindTransactions();
        document.Session.Transactions.RemoveAll(transactions.Contains);
        document.Session.Transactions.Add(new ModelTransaction
        {
            Name = name,
            Document = document,
            ModifiedElements = [.. transactions.SelectMany(static transaction => transaction.ModifiedElements).Distinct()],
            DeletedElements = [.. transactions.SelectMany(static transaction => transaction.DeletedElements)],
            Undo = () => transactions.ForEach(static transaction => transaction.Undo!.Invoke())
        });

        return Status = TransactionStatus.Committed;
    }

    /// <summary>
    ///     Undoes the transactions of the group.
    /// </summary>
    /// <returns>The state of the group.</returns>
    public TransactionStatus RollBack()
    {
        FindTransactions().ForEach(document.Session.Undo);

        return Status = TransactionStatus.RolledBack;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Status is TransactionStatus.Started)
        {
            RollBack();
        }
    }

    /// <summary>
    ///     Selects the transactions after the start, from the last one to the first one.
    /// </summary>
    private List<ModelTransaction> FindTransactions()
    {
        return [.. document.Session.Transactions.Skip(_startIndex).Where(transaction => transaction.Document == document).Reverse()];
    }
}
