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
    ///     Gets the tested transactions with one open document.
    /// </summary>
    protected abstract IScriptTransactions<TDocument> Transactions { get; }

    [Test]
    public async Task Commit_ChangedDocument_HasChanges()
    {
        // Act
        var (before, after) = Run(() =>
        {
            using var scope = Transactions.Start("check-walls", static _ => { });
            var hasChangesBefore = scope.HasChanges;
            Change();
            scope.Commit();

            return (hasChangesBefore, scope.HasChanges);
        });

        // Assert
        await Assert.That(before).IsFalse();
        await Assert.That(after).IsTrue();
    }

    [Test]
    public async Task Start_RejectedTransaction_ReportsItsMessage()
    {
        // Arrange
        var failures = new List<FailureOutput>();
        Reject();

        // Act
        Run(() =>
        {
            using var scope = Transactions.Start("check-walls", failures.Add);
            Change();
            scope.RollBack();

            return scope;
        });

        // Assert
        await Assert.That(failures).IsNotEmpty().And.All(static failure => failure is { IsRolledBack: true, Text.Length: > 0 });
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task End_OpenTransaction_ThrowsInvalidOperation(bool isCommitted)
    {
        // Act
        var exception = Run(() =>
        {
            using var scope = Transactions.Start("check-walls", static _ => { });
            using var transaction = OpenTransaction();

            try
            {
                (isCommitted ? (Action)scope.Commit : scope.RollBack).Invoke();

                return null;
            }
            catch (Exception caughtException)
            {
                return caughtException;
            }
        });

        // Assert
        await Assert.That(exception).IsTypeOf<InvalidOperationException>();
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
    protected abstract IDisposable? OpenTransaction();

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
