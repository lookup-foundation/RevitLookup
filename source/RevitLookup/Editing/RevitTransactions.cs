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

using RevitLookup.Backend.Editing;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Editing;

/// <summary>
///     Represents the transactions of this Revit.
/// </summary>
internal sealed class RevitTransactions : IRevitTransactions<Document>
{
    /// <inheritdoc />
    public bool IsTransactionRequired(Exception exception)
    {
        return exception is Autodesk.Revit.Exceptions.ModificationOutsideTransactionException;
    }

    /// <inheritdoc />
    /// <remarks>Revit shows its warnings to the person, as after each other change.</remarks>
    public IReadOnlyList<string> RunInTransaction(Document document, string name, Func<bool> call)
    {
        var failures = new FailureCollector();
        using var transaction = Start(document, name);

        if (!call.Invoke())
        {
            transaction.RollBack();
            return [];
        }

        transaction.SetFailureHandlingOptions(transaction.GetFailureHandlingOptions()
            .SetFailuresPreprocessor(failures)
            .SetClearAfterRollback(true));

        if (transaction.Commit() is not TransactionStatus.Committed)
        {
            throw new ContractException(new RevitRejectedError { Messages = failures.Errors });
        }

        return failures.Warnings;
    }

    private static Transaction Start(Document document, string name)
    {
        Transaction? transaction = null;

        try
        {
            transaction = new Transaction(document, name);
            transaction.Start();

            return transaction;
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException exception)
        {
            transaction?.Dispose();
            throw new ContractException(new RevitRejectedError { Messages = [exception.Message] });
        }
    }

    /// <summary>
    ///     Collects the messages of a transaction and rolls it back after an error without a dialog.
    /// </summary>
    private sealed class FailureCollector : IFailuresPreprocessor
    {
        /// <summary>
        ///     Gets the texts of the errors.
        /// </summary>
        public List<string> Errors { get; } = [];

        /// <summary>
        ///     Gets the texts of the warnings.
        /// </summary>
        public List<string> Warnings { get; } = [];

        /// <inheritdoc />
        public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
        {
            foreach (var failure in failuresAccessor.GetFailureMessages())
            {
                var messages = failure.GetSeverity() is FailureSeverity.Warning ? Warnings : Errors;
                messages.Add(failure.GetDescriptionText());
            }

            return Errors.Count == 0 ? FailureProcessingResult.Continue : FailureProcessingResult.ProceedWithRollBack;
        }
    }
}
