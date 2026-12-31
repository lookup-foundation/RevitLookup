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
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Tests.Scripts;

namespace RevitLookup.Descriptors.Tests.Scripts;

[InheritsTests]
internal sealed class ScriptTransactionsTests : ScriptTransactionsContract<Document>
{
    private const string Mark = "W-1";

    private bool _isRejected;

    protected override IScriptTransactions<Document> Transactions => Project.Services.GetRequiredService<IScriptTransactions<Document>>();
    protected override Document Document => Project.Document;
    protected override bool IsChanged => Project.Wall.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString() == Mark;

    protected override void Change()
    {
        using var transaction = new Transaction(Document, "Edit parameters");
        transaction.Start();
        Project.Wall.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(Mark);

        if (_isRejected)
        {
            var error = Autodesk.Revit.ApplicationServices.Application.GetFailureDefinitionRegistry().ListAllFailureDefinitions().First(static definition => definition.GetSeverity() is FailureSeverity.Error);
            Document.PostFailure(new FailureMessage(error.GetId()));
        }

        transaction.Commit();
    }

    protected override void Reject()
    {
        _isRejected = true;
    }

    protected override IDisposable OpenTransaction()
    {
        var transaction = new Transaction(Document, "Edit parameters");
        transaction.Start();

        return transaction;
    }
}
#endif
