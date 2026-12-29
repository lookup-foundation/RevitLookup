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

using RevitLookup.Playground.Revit.Model.Elements;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>A change of a document that a person can undo.</summary>
public class Transaction : IDisposable
{
    internal readonly SampleTransaction m_proxy;

    public Transaction(Document document, string name)
    {
        m_proxy = new SampleTransaction(document.m_proxy, name);
    }

    public string GetName() => m_proxy.Name;
    public TransactionStatus GetStatus() => m_proxy.Status;
    public FailureHandlingOptions GetFailureHandlingOptions() => m_proxy.FailureOptions;
    public void SetFailureHandlingOptions(FailureHandlingOptions options) => m_proxy.FailureOptions = options;
    public TransactionStatus Start() => m_proxy.Start();
    public TransactionStatus Commit() => m_proxy.Commit();
    public TransactionStatus RollBack() => m_proxy.RollBack();
    public void Dispose() => m_proxy.Dispose();
}

/// <summary>The reaction of a transaction to a failure.</summary>
public class FailureHandlingOptions
{
    internal IFailuresPreprocessor? m_proxy;

    internal FailureHandlingOptions()
    {
    }

    public FailureHandlingOptions SetClearAfterRollback(bool bFlag) => this;

    public FailureHandlingOptions SetFailuresPreprocessor(IFailuresPreprocessor preprocessor)
    {
        m_proxy = preprocessor;
        return this;
    }
}

/// <summary>Reads the failures of a transaction before Revit shows them.</summary>
public interface IFailuresPreprocessor
{
    FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor);
}

/// <summary>The failures of a transaction.</summary>
public class FailuresAccessor
{
    internal readonly FailureMessage[] m_proxy;

    internal FailuresAccessor(FailureMessage[] failures)
    {
        m_proxy = failures;
    }

    public IList<FailureMessageAccessor> GetFailureMessages() => [.. m_proxy.Select(static failure => new FailureMessageAccessor(failure))];
    public FailureSeverity GetSeverity() => m_proxy.Select(static failure => failure.GetSeverity()).DefaultIfEmpty().Max();
}

/// <summary>A failure of a transaction.</summary>
public class FailureMessageAccessor
{
    internal readonly FailureMessage m_proxy;

    internal FailureMessageAccessor(FailureMessage failure)
    {
        m_proxy = failure;
    }

    public string GetDescriptionText() => m_proxy.GetDescriptionText();
    public FailureSeverity GetSeverity() => m_proxy.GetSeverity();
}

/// <summary>A warning or an error of a document.</summary>
public class FailureMessage : IDisposable
{
    internal readonly (string Text, FailureSeverity Severity, SampleElement[] Elements) m_proxy;

    internal FailureMessage(string text, FailureSeverity severity, params SampleElement[] elements)
    {
        m_proxy = (text, severity, elements);
    }

    public string GetDescriptionText() => m_proxy.Text;
    public FailureSeverity GetSeverity() => m_proxy.Severity;
    public ICollection<ElementId> GetFailingElements() => [.. m_proxy.Elements.Select(static element => element.ObjectId)];
    public ICollection<ElementId> GetAdditionalElements() => [];
    public bool HasResolutions() => false;
    public string GetDefaultResolutionCaption() => throw new InvalidOperationException("The failure has no resolutions.");
    public void Dispose() { }
}
