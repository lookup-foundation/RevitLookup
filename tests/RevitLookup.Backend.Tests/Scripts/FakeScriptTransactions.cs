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
using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Tests.Scripts;

/// <summary>
///     Represents the transaction groups of a fake Revit.
/// </summary>
/// <param name="elements">The elements that report the changes of the scripts.</param>
internal sealed class FakeScriptTransactions(FakeRevitElements elements) : IScriptTransactions<SampleDocument>
{
    private Action<FailureOutput>? _onFailure;

    /// <summary>
    ///     Gets the calls in their order, for example <c>start d:1</c>.
    /// </summary>
    public List<string> Calls { get; } = [];

    /// <summary>
    ///     Gets or sets a value indicating whether the scripts change each document.
    /// </summary>
    public bool HasChanges { get; set; } = true;

    /// <summary>
    ///     Gets the documents with changes that no group undid.
    /// </summary>
    public HashSet<SampleDocument> ChangedDocuments { get; } = [];

    /// <summary>
    ///     Gets the documents that prohibit a transaction.
    /// </summary>
    public HashSet<SampleDocument> ReadOnlyDocuments { get; } = [];

    /// <summary>
    ///     Gets the documents with a transaction that the scripts don't end.
    /// </summary>
    public HashSet<SampleDocument> OpenTransactions { get; } = [];

    /// <summary>
    ///     Gets the documents with a transaction group that the scripts don't end.
    /// </summary>
    public HashSet<SampleDocument> OpenGroups { get; } = [];

    /// <summary>
    ///     Gets or sets the message of Revit that rolls back the transaction of a script.
    /// </summary>
    public string? RejectionMessage { get; set; }

    /// <summary>
    ///     Changes a document as a script does.
    /// </summary>
    /// <param name="document">The document.</param>
    public void Change(SampleDocument document)
    {
        if (RejectionMessage is not null)
        {
            _onFailure?.Invoke(new FailureOutput { Text = RejectionMessage, IsRolledBack = true });
        }

        ChangedDocuments.Add(document);
        elements.Change(document);
    }

    /// <inheritdoc />
    public void Activate(SampleDocument document)
    {
        Calls.Add($"activate {document.Id}");
    }

    /// <inheritdoc />
    public bool IsReadOnly(SampleDocument document)
    {
        return ReadOnlyDocuments.Contains(document);
    }

    /// <inheritdoc />
    public bool HasOpenTransaction(SampleDocument document)
    {
        return OpenTransactions.Contains(document);
    }

    /// <inheritdoc />
    public ITransactionGroup StartGroup(SampleDocument document, string name)
    {
        Calls.Add($"start {document.Id}");

        if (HasChanges)
        {
            Change(document);
        }

        return new TransactionGroup(this, document);
    }

    /// <inheritdoc />
    public IDisposable CollectFailures(Action<FailureOutput> onFailure)
    {
        _onFailure = onFailure;

        return new FailureSubscription(this);
    }

    private sealed class FailureSubscription(FakeScriptTransactions transactions) : IDisposable
    {
        public void Dispose()
        {
            transactions._onFailure = null;
        }
    }

    private sealed class TransactionGroup(FakeScriptTransactions transactions, SampleDocument document) : ITransactionGroup
    {
        private bool _isEnded;

        public void Assimilate()
        {
            End("assimilate");
        }

        public void RollBack()
        {
            End("roll back");
            transactions.ChangedDocuments.Remove(document);
        }

        public void Dispose()
        {
            transactions.Calls.Add($"dispose {document.Id}");

            if (!_isEnded)
            {
                transactions.ChangedDocuments.Remove(document);
            }
        }

        private void End(string call)
        {
            if (transactions.OpenGroups.Contains(document))
            {
                throw new InvalidOperationException("The transaction group of the script is open.");
            }

            transactions.Calls.Add($"{call} {document.Id}");
            _isEnded = true;
        }
    }
}
#endif
