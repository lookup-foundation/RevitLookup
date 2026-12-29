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

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents the failures at the end of a transaction.
/// </summary>
/// <param name="transaction">The transaction.</param>
/// <param name="messages">The warnings and the errors.</param>
internal sealed class TransactionFailures(SampleTransaction transaction, List<FailureMessage> messages)
{
    /// <summary>
    ///     Gets the transaction.
    /// </summary>
    public SampleTransaction Transaction => transaction;

    /// <summary>
    ///     Gets the warnings and the errors that no add-in resolved.
    /// </summary>
    public List<FailureMessage> Messages => messages;

    /// <summary>
    ///     Gets or sets the decision of the add-ins.
    /// </summary>
    public FailureProcessingResult Result { get; set; }
}
