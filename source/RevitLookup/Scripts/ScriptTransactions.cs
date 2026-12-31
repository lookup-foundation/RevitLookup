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
using Autodesk.Revit.DB.Events;
using RevitLookup.Backend.Scripts;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Sessions;

namespace RevitLookup.Scripts;

/// <summary>
///     Starts the transactions around a script in the documents of this Revit.
/// </summary>
/// <param name="session">The session with the open documents.</param>
internal sealed class ScriptTransactions(RevitSession session) : IScriptTransactions<Document>
{
    /// <inheritdoc />
    /// <remarks>The Revit API activates a document by the path of its file.</remarks>
    public void Activate(Document document)
    {
        if (document.Equals(RevitContext.ActiveDocument))
        {
            return;
        }

        if (document.PathName.Length == 0)
        {
            throw new InvalidOperationException($"The document '{document.Title}' has no file, and Revit can't activate it. Save the document, or activate it in Revit.");
        }

        RevitContext.UiApplication.OpenAndActivateDocument(document.PathName);
    }

    /// <inheritdoc />
    /// <remarks>Revit prohibits a transaction in a linked and in a read-only document.</remarks>
    public ITransactionScope Start(string name, Action<FailureOutput> onFailure)
    {
        var scope = new TransactionScope(onFailure);

        try
        {
            foreach (var document in session.GetOpenDocuments().Where(static document => !document.IsReadOnly))
            {
                scope.Add(document, name);
            }

            return scope;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }

    /// <summary>
    ///     Represents the transaction groups of one script.
    /// </summary>
    private sealed class TransactionScope : ITransactionScope
    {
        private readonly HashSet<Document> _changedDocuments = [];
        private readonly List<(Document Document, TransactionGroup Group)> _groups = [];
        private readonly Action<FailureOutput> _onFailure;

        /// <summary>
        ///     Initializes a new instance of the <see cref="TransactionScope" /> class.
        /// </summary>
        /// <param name="onFailure">The method that receives the messages of Revit.</param>
        public TransactionScope(Action<FailureOutput> onFailure)
        {
            _onFailure = onFailure;
            RevitContext.Application.DocumentChanged += OnApplicationDocumentChanged;
            RevitContext.Application.FailuresProcessing += OnApplicationFailuresProcessing;
        }

        /// <inheritdoc />
        public bool HasChanges => _changedDocuments.Count > 0;

        /// <summary>
        ///     Starts a transaction group.
        /// </summary>
        /// <param name="document">The document of the group.</param>
        /// <param name="name">The name of the group.</param>
        /// <remarks>Without the forced modal handling, the script continues before Revit processes the failures of its transaction.</remarks>
        public void Add(Document document, string name)
        {
            var group = new TransactionGroup(document, name) { IsFailureHandlingForcedModal = true };
            _groups.Add((document, group));
            group.Start();
        }

        /// <inheritdoc />
        public void Commit()
        {
            End(group =>
            {
                if (_changedDocuments.Contains(group.Document))
                {
                    group.Group.Assimilate();
                }
                else
                {
                    group.Group.RollBack();
                }
            });
        }

        /// <inheritdoc />
        public void RollBack()
        {
            End(static group => group.Group.RollBack());
        }

        /// <inheritdoc />
        /// <remarks>Revit rolls back a disposed group that didn't end.</remarks>
        public void Dispose()
        {
            RevitContext.Application.DocumentChanged -= OnApplicationDocumentChanged;
            RevitContext.Application.FailuresProcessing -= OnApplicationFailuresProcessing;

            foreach (var (_, group) in _groups)
            {
                group.Dispose();
            }
        }

        /// <summary>
        ///     Ends the groups of the documents that the script didn't close.
        /// </summary>
        private void End(Action<(Document Document, TransactionGroup Group)> end)
        {
            const string openTransactionMessage = "The script ended before its transaction. Commit the transaction and declare it with 'using'.";
            var groups = _groups.Where(static group => group.Document.IsValidObject).ToArray();

            // A failure in the second document doesn't undo the ended group of the first one
            if (groups.Any(static group => group.Document.IsModifiable))
            {
                throw new InvalidOperationException(openTransactionMessage);
            }

            try
            {
                foreach (var group in groups)
                {
                    end.Invoke(group);
                }
            }
            catch (Autodesk.Revit.Exceptions.InvalidOperationException)
            {
                throw new InvalidOperationException(openTransactionMessage);
            }
        }

        private void OnApplicationDocumentChanged(object? sender, DocumentChangedEventArgs eventArgs)
        {
            _changedDocuments.Add(eventArgs.GetDocument());
        }

        /// <summary>
        ///     Reports the messages of a transaction and ends it without a dialog.
        /// </summary>
        private void OnApplicationFailuresProcessing(object? sender, FailuresProcessingEventArgs eventArgs)
        {
            var failuresAccessor = eventArgs.GetFailuresAccessor();
            var failures = failuresAccessor.GetFailureMessages();
            var hasErrors = failures.Any(static failure => failure.GetSeverity() is not FailureSeverity.Warning);

            foreach (var failure in failures)
            {
                _onFailure.Invoke(new FailureOutput { Text = failure.GetDescriptionText(), IsRolledBack = failure.GetSeverity() is not FailureSeverity.Warning });
            }

            if (hasErrors)
            {
                failuresAccessor.SetFailureHandlingOptions(failuresAccessor.GetFailureHandlingOptions().SetClearAfterRollback(true));
                eventArgs.SetProcessingResult(FailureProcessingResult.ProceedWithRollBack);
            }
            else
            {
                failuresAccessor.DeleteAllWarnings();
            }
        }
    }
}
#endif
