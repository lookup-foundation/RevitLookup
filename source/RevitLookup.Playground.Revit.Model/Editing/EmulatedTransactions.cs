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
using RevitLookup.Playground.Revit.Model.Documents;

namespace RevitLookup.Playground.Revit.Model.Editing;

/// <summary>
///     Runs the changes of a document of the emulated Revit in a transaction.
/// </summary>
internal sealed class EmulatedTransactions : IRevitTransactions<Document>
{
    /// <inheritdoc />
    public bool IsTransactionRequired(Exception exception)
    {
        return exception is Autodesk.Revit.Exceptions.ModificationOutsideTransactionException;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> RunInTransaction(Document document, string name, Func<bool> call)
    {
        using var transaction = Start(document.m_proxy, name);

        if (!call.Invoke())
        {
            return [];
        }

        var status = transaction.Commit();
        string[] messages = [..transaction.Failures.Select(static failure => failure.GetDescriptionText())];

        return status is TransactionStatus.Committed ? messages : throw new ContractException(new RevitRejectedError { Messages = messages });
    }

    private static SampleTransaction Start(SampleDocument document, string name)
    {
        try
        {
            var transaction = new SampleTransaction(document, name);
            transaction.Start();

            return transaction;
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException exception)
        {
            throw new ContractException(new RevitRejectedError { Messages = [exception.Message] });
        }
    }
}
