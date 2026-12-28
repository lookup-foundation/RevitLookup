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
using RevitLookup.Scripts;
using RevitLookup.Tests.Inspection.Model;

namespace RevitLookup.Tests.Scripts;

/// <summary>
///     Represents the transaction groups of a fake Revit.
/// </summary>
internal sealed class FakeRevitTransactions : IRevitTransactions<SampleDocument>
{
    /// <summary>
    ///     Gets the calls in their order, for example <c>start check-walls</c>.
    /// </summary>
    public List<string> Calls { get; } = [];

    /// <summary>
    ///     Gets or sets a value indicating whether the scripts change a document.
    /// </summary>
    public bool HasChanges { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether the scripts don't end their transactions.
    /// </summary>
    public bool HasOpenTransaction { get; set; }

    /// <summary>
    ///     Gets or sets the message of Revit that rolls back the transaction of a script.
    /// </summary>
    public string? RejectionMessage { get; set; }

    /// <inheritdoc />
    public void Activate(SampleDocument document)
    {
        Calls.Add($"activate {document.Id}");
    }

    /// <inheritdoc />
    public ITransactionScope Start(string name, Action<FailureOutput> onFailure)
    {
        Calls.Add("start");

        if (RejectionMessage is not null)
        {
            onFailure.Invoke(new FailureOutput { Text = RejectionMessage, IsRolledBack = true });
        }

        return new TransactionScope(this);
    }

    private sealed class TransactionScope(FakeRevitTransactions transactions) : ITransactionScope
    {
        public bool HasChanges => transactions.HasChanges;

        public void Commit()
        {
            End("commit");
        }

        public void RollBack()
        {
            End("roll back");
        }

        public void Dispose()
        {
            transactions.Calls.Add("end");
        }

        private void End(string call)
        {
            if (transactions.HasOpenTransaction)
            {
                throw new InvalidOperationException("The transaction is open.");
            }

            transactions.Calls.Add(call);
        }
    }
}
#endif
