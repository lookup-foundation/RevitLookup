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
using RevitLookup.Contracts.Scripts;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Scripts;

/// <summary>
///     Starts the transaction groups around a script in the documents of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the documents.</param>
internal sealed class EmulatedScriptTransactions(EmulatedRevit revit) : IScriptTransactions<Document>
{
    /// <inheritdoc />
    public void Activate(Document document)
    {
        revit.ActivateDocument(document.m_proxy);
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
    public ITransactionGroup StartGroup(Document document, string name)
    {
        return new EmulatedTransactionGroup(document.m_proxy, name);
    }

    /// <inheritdoc />
    public IDisposable CollectFailures(Action<FailureOutput> onFailure)
    {
        return new FailureSubscription(revit.Session, onFailure);
    }

    /// <summary>
    ///     Represents the messages of the emulated Revit about the transactions of one script.
    /// </summary>
    private sealed class FailureSubscription : IDisposable
    {
        private readonly Action<FailureOutput> _onFailure;
        private readonly SampleSession _session;

        /// <summary>
        ///     Initializes a new instance of the <see cref="FailureSubscription" /> class.
        /// </summary>
        /// <param name="session">The session that reports the messages.</param>
        /// <param name="onFailure">The method that receives the messages.</param>
        public FailureSubscription(SampleSession session, Action<FailureOutput> onFailure)
        {
            _onFailure = onFailure;
            _session = session;
            _session.FailuresProcessing += OnSessionFailuresProcessing;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _session.FailuresProcessing -= OnSessionFailuresProcessing;
        }

        private void OnSessionFailuresProcessing(object? sender, SampleTransaction transaction)
        {
            foreach (var failure in transaction.Failures)
            {
                _onFailure.Invoke(new FailureOutput { Text = failure.GetDescriptionText(), IsRolledBack = failure.GetSeverity() is not FailureSeverity.Warning });
            }
        }
    }
}
