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

using RevitLookup.Contracts.Errors;

namespace RevitLookup.Inspection.Members;

/// <summary>
///     Runs a change of a document in a transaction.
/// </summary>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal static class MemberTransaction
{
    /// <summary>
    ///     Runs a call and commits its changes.
    /// </summary>
    /// <param name="document">The document that the call changes.</param>
    /// <param name="name">The name of the transaction in the undo list.</param>
    /// <param name="call">The call, which returns <see langword="true" /> to commit the transaction.</param>
    /// <returns>The warnings of Revit, or an empty list if the call rolled back the transaction.</returns>
    /// <exception cref="ContractException">The document accepts no transaction, or Revit rolled back the changes.</exception>
    /// <remarks>An exception of the call rolls back the transaction. Revit shows its warnings to the person, as after each other change.</remarks>
    public static IReadOnlyList<string> Run(Document document, string name, Func<bool> call)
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
