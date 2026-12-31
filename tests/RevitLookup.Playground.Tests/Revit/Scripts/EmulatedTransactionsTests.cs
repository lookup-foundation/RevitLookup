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

using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Tests.Scripts;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Scripts;
using RevitLookup.Scripts;
using RevitLookup.Sessions;

namespace RevitLookup.Playground.Tests.Revit.Scripts;

[InheritsTests]
internal sealed class EmulatedTransactionsTests : ScriptTransactionsContract<Document>, IDisposable
{
    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);

    public EmulatedTransactionsTests()
    {
        Transactions = new ScriptTransactions(new RevitSession(_addin.Revit.Session));
    }

    protected override IScriptTransactions<Document> Transactions { get; }

    public void Dispose()
    {
        _addin.Dispose();
    }

    protected override TResult Run<TResult>(Func<TResult> call)
    {
        return _addin.Revit.Run(call);
    }

    protected override void Change()
    {
        EmulatedModel.SetParameter(_addin.Revit.Session.ActiveDocument!.Walls[0].Id, "Mark", "W-1");
    }

    protected override void Reject()
    {
        _addin.Revit.Session.ShouldRejectTransactions = true;
    }

    protected override IDisposable OpenTransaction()
    {
        var transaction = new Transaction(_addin.Revit.Session.ActiveDocument!.Object, "Edit parameters");
        transaction.Start();

        return transaction;
    }
}
