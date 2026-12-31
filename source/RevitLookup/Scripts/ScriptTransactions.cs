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

namespace RevitLookup.Scripts;

/// <summary>
///     Starts the transaction groups around a script in the documents of this Revit.
/// </summary>
internal sealed class ScriptTransactions : IScriptTransactions<Document>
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
    public bool IsReadOnly(Document document)
    {
        return document.IsReadOnly;
    }

    /// <inheritdoc />
    public bool HasOpenTransaction(Document document)
    {
        return document.IsModifiable;
    }

    /// <inheritdoc />
    /// <remarks>Without the forced modal handling, the script continues before Revit processes the failures of its transaction.</remarks>
    public ITransactionGroup StartGroup(Document document, string name)
    {
        var group = new TransactionGroup(document, name) { IsFailureHandlingForcedModal = true };
        group.Start();

        return new ScriptTransactionGroup(group);
    }

    /// <inheritdoc />
    public IDisposable CollectFailures(Action<FailureOutput> onFailure)
    {
        return new FailureSubscription(onFailure);
    }

    /// <summary>
    ///     Represents the transaction group of one document.
    /// </summary>
    /// <param name="group">The started group.</param>
    private sealed class ScriptTransactionGroup(TransactionGroup group) : ITransactionGroup
    {
        /// <inheritdoc />
        public void Assimilate()
        {
            End(group.Assimilate);
        }

        /// <inheritdoc />
        public void RollBack()
        {
            End(group.RollBack);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            group.Dispose();
        }

        private static void End(Func<TransactionStatus> end)
        {
            try
            {
                end.Invoke();
            }
            catch (Autodesk.Revit.Exceptions.InvalidOperationException exception)
            {
                throw new InvalidOperationException(exception.Message, exception);
            }
        }
    }

    /// <summary>
    ///     Represents the messages of Revit about the transactions of one script.
    /// </summary>
    private sealed class FailureSubscription : IDisposable
    {
        private readonly Action<FailureOutput> _onFailure;

        /// <summary>
        ///     Initializes a new instance of the <see cref="FailureSubscription" /> class.
        /// </summary>
        /// <param name="onFailure">The method that receives the messages.</param>
        public FailureSubscription(Action<FailureOutput> onFailure)
        {
            _onFailure = onFailure;
            RevitApiContext.Application.FailuresProcessing += OnApplicationFailuresProcessing;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            RevitApiContext.Application.FailuresProcessing -= OnApplicationFailuresProcessing;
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
