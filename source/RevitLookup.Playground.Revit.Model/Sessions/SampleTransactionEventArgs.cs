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

using RevitLookup.Playground.Revit.Model.Documents;

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Represents the data of the <see cref="SampleSession.FailuresProcessing" /> event.
/// </summary>
/// <param name="transaction">The transaction with the failures.</param>
internal sealed class SampleTransactionEventArgs(SampleTransaction transaction) : EventArgs
{
    /// <summary>
    ///     Gets the transaction with the failures.
    /// </summary>
    public SampleTransaction Transaction => transaction;
}
