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

using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Testing.Contracts;

namespace RevitLookup.Backend.Tests.Scripts;

[InheritsTests]
internal sealed class FakeScriptTransactionsTests : ScriptTransactionsContract<SampleDocument>
{
    private readonly FakeScriptTransactions _transactions = new() { HasChanges = false };

    protected override IScriptTransactions<SampleDocument> Transactions => _transactions;

    protected override void Change()
    {
        _transactions.HasChanges = true;
    }

    protected override void Reject()
    {
        _transactions.RejectionMessage = "The wall is too short.";
    }

    protected override IDisposable? OpenTransaction()
    {
        _transactions.HasOpenTransaction = true;

        return null;
    }
}
