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
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Scripts;

/// <summary>
///     Represents the transaction groups of one script.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class ScriptTransactionScope<TDocument> : IDisposable where TDocument : class
{
    private const string OpenTransactionMessage = "The script ended before its transaction. Commit the transaction and declare it with 'using'.";

    private readonly HashSet<TDocument> _changedDocuments = [];
    private readonly IRevitDocuments<TDocument> _documents;
    private readonly IRevitElements<TDocument> _elements;
    private readonly IDisposable _failures;
    private readonly List<(TDocument Document, ITransactionGroup Group)> _groups = [];
    private readonly IScriptTransactions<TDocument> _transactions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ScriptTransactionScope{TDocument}" /> class.
    /// </summary>
    /// <param name="transactions">The transaction groups of Revit.</param>
    /// <param name="documents">The documents of Revit.</param>
    /// <param name="elements">The elements that report the changes of the documents.</param>
    /// <param name="onFailure">The method that receives the messages of Revit about the transactions of the script.</param>
    public ScriptTransactionScope(IScriptTransactions<TDocument> transactions, IRevitDocuments<TDocument> documents, IRevitElements<TDocument> elements, Action<FailureOutput> onFailure)
    {
        _transactions = transactions;
        _documents = documents;
        _elements = elements;
        _elements.DocumentChanged += OnElementsDocumentChanged;
        _failures = transactions.CollectFailures(onFailure);
    }

    /// <summary>
    ///     Gets a value indicating whether the script changed a document.
    /// </summary>
    public bool HasChanges => _changedDocuments.Count > 0;

    /// <summary>
    ///     Starts a transaction group in each open document that a script can change.
    /// </summary>
    /// <param name="name">The name of the changes in the undo list.</param>
    public void Start(string name)
    {
        foreach (var document in _documents.OpenDocuments.Where(document => !_transactions.IsReadOnly(document)))
        {
            _groups.Add((document, _transactions.StartGroup(document, name)));
        }
    }

    /// <summary>
    ///     Saves the changes as one entry of the undo list in each changed document.
    /// </summary>
    /// <exception cref="InvalidOperationException">The script didn't end its transaction.</exception>
    public void Commit()
    {
        End(_changedDocuments.Contains);
    }

    /// <summary>
    ///     Undoes the changes.
    /// </summary>
    /// <exception cref="InvalidOperationException">The script didn't end its transaction.</exception>
    public void RollBack()
    {
        End(static _ => false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _elements.DocumentChanged -= OnElementsDocumentChanged;
        _failures.Dispose();

        foreach (var (_, group) in _groups)
        {
            group.Dispose();
        }
    }

    private void OnElementsDocumentChanged(object? sender, DocumentChangedEventArgs<TDocument> eventArgs)
    {
        _changedDocuments.Add(eventArgs.Document);
    }

    /// <summary>
    ///     Ends the groups of the documents that the script didn't close.
    /// </summary>
    private void End(Func<TDocument, bool> shouldSave)
    {
        var groups = _groups.Where(group => _documents.IsOpen(group.Document)).ToArray();

        // A failure in the second document doesn't undo the ended group of the first one
        if (groups.Any(group => _transactions.HasOpenTransaction(group.Document)))
        {
            throw new InvalidOperationException(OpenTransactionMessage);
        }

        try
        {
            foreach (var (document, group) in groups)
            {
                if (shouldSave.Invoke(document))
                {
                    group.Assimilate();
                }
                else
                {
                    group.RollBack();
                }
            }
        }
        catch (InvalidOperationException exception)
        {
            throw new InvalidOperationException(OpenTransactionMessage, exception);
        }
    }
}
#endif
