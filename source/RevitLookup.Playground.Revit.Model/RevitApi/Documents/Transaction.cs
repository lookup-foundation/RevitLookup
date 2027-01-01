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
using RevitLookup.Playground.Revit.Model.Elements;

namespace Autodesk.Revit.DB;

/// <summary>A change of a document that a person can undo.</summary>
public class Transaction : IDisposable
{
    internal readonly SampleTransaction m_proxy;

    public Transaction(Document document, string name)
    {
        m_proxy = new SampleTransaction(document.m_proxy, name);
    }

    public TransactionStatus Start()
    {
        return m_proxy.Start();
    }

    public TransactionStatus Commit()
    {
        return m_proxy.Commit();
    }

    public TransactionStatus RollBack()
    {
        return m_proxy.RollBack();
    }

    public void Dispose()
    {
        m_proxy.Dispose();
    }
}

/// <summary>The failures of a transaction.</summary>
public class FailuresAccessor
{
    internal readonly SampleTransaction m_proxy;

    internal FailuresAccessor(SampleTransaction transaction)
    {
        m_proxy = transaction;
    }

    public IList<FailureMessageAccessor> GetFailureMessages()
    {
        return [.. m_proxy.Failures.Select(static failure => new FailureMessageAccessor(failure))];
    }
}

/// <summary>A failure of a transaction.</summary>
public class FailureMessageAccessor
{
    internal readonly FailureMessage m_proxy;

    internal FailureMessageAccessor(FailureMessage failure)
    {
        m_proxy = failure;
    }

    public string GetDescriptionText()
    {
        return m_proxy.GetDescriptionText();
    }

    public FailureSeverity GetSeverity()
    {
        return m_proxy.GetSeverity();
    }
}

/// <summary>A warning or an error of a document.</summary>
public class FailureMessage
{
    internal readonly (string Text, FailureSeverity Severity, SampleElement[] Elements) m_proxy;

    internal FailureMessage(string text, FailureSeverity severity, params SampleElement[] elements)
    {
        m_proxy = (text, severity, elements);
    }

    public string GetDescriptionText()
    {
        return m_proxy.Text;
    }

    public FailureSeverity GetSeverity()
    {
        return m_proxy.Severity;
    }

    public ICollection<ElementId> GetFailingElements()
    {
        return [.. m_proxy.Elements.Select(static element => element.ObjectId)];
    }
}
