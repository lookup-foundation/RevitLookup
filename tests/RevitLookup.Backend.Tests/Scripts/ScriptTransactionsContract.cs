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
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Tests.Scripts;

/// <summary>
///     Defines the tests that each implementation of <see cref="IScriptTransactions{TDocument}" /> passes.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal abstract class ScriptTransactionsContract<TDocument> where TDocument : class
{
    /// <summary>
    ///     Gets the tested transaction groups.
    /// </summary>
    protected abstract IScriptTransactions<TDocument> Transactions { get; }

    /// <summary>
    ///     Gets the open document that the tests change.
    /// </summary>
    protected abstract TDocument Document { get; }

    /// <summary>
    ///     Gets a value indicating whether the document contains the change of <see cref="Change" />.
    /// </summary>
    protected abstract bool IsChanged { get; }

    [Test]
    [Arguments(nameof(ITransactionGroup.Assimilate), true)]
    [Arguments(nameof(ITransactionGroup.RollBack), false)]
    [Arguments(nameof(ITransactionGroup.Dispose), false)]
    public async Task StartGroup_ChangedDocument_SavesChangeOnlyAfterAssimilate(string end, bool isSaved)
    {
        // Act
        var isChanged = Run(() =>
        {
            using (var group = Transactions.StartGroup(Document, "check-walls"))
            {
                Change();

                switch (end)
                {
                    case nameof(ITransactionGroup.Assimilate):
                        group.Assimilate();
                        break;
                    case nameof(ITransactionGroup.RollBack):
                        group.RollBack();
                        break;
                }
            }

            return IsChanged;
        });

        // Assert
        await Assert.That(isChanged).IsEqualTo(isSaved);
    }

    [Test]
    public async Task CollectFailures_RejectedTransaction_ReportsItsMessage()
    {
        // Arrange
        var failures = new List<FailureOutput>();
        Reject();

        // Act
        var messages = Run(() =>
        {
            using var subscription = Transactions.CollectFailures(failures.Add);
            Change();

            return failures.ToArray();
        });

        // Assert
        await Assert.That(messages).IsNotEmpty().And.All(static failure => failure is { IsRolledBack: true, Text.Length: > 0 });
    }

    [Test]
    public async Task HasOpenTransaction_TransactionOfScript_IsTrueUntilItsEnd()
    {
        // Act
        var (during, after) = Run(() =>
        {
            bool isOpen;

            using (OpenTransaction())
            {
                isOpen = Transactions.HasOpenTransaction(Document);
            }

            return (isOpen, Transactions.HasOpenTransaction(Document));
        });

        // Assert
        await Assert.That(during).IsTrue();
        await Assert.That(after).IsFalse();
    }

    /// <summary>
    ///     Changes the document in a transaction as a script does.
    /// </summary>
    protected abstract void Change();

    /// <summary>
    ///     Makes Revit reject each next transaction.
    /// </summary>
    protected abstract void Reject();

    /// <summary>
    ///     Starts a transaction of a script.
    /// </summary>
    /// <returns>The object that ends the transaction.</returns>
    protected abstract IDisposable OpenTransaction();

    /// <summary>
    ///     Calls the interface on the thread of the implementation.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="call">The function with the calls.</param>
    /// <returns>The result of the function.</returns>
    protected virtual TResult Run<TResult>(Func<TResult> call)
    {
        return call();
    }
}
