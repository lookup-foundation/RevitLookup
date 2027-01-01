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
using RevitLookup.Playground.Revit.Model.Parameters;
using ArgumentException = Autodesk.Revit.Exceptions.ArgumentException;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace RevitLookup.Playground.Revit.Model.Documents;

/// <summary>
///     Represents the changes of a document that a person undoes together.
/// </summary>
internal sealed class SampleTransaction : IDisposable
{
    private readonly List<SampleElement> _deletedElements = [];
    private readonly SampleDocument _document;
    private readonly List<(SampleElement Element, string MemberName)> _modifiedMembers = [];
    private readonly Stack<Action> _restorations = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleTransaction" /> class.
    /// </summary>
    /// <param name="document">The document that the transaction changes.</param>
    /// <param name="name">The name that the undo list shows.</param>
    /// <exception cref="ArgumentException">Another document links the document.</exception>
    public SampleTransaction(SampleDocument document, string name)
    {
        if (document.Link is not null)
        {
            throw new ArgumentException("Document is a linked file. Transactions can only be used in primary documents (projects or families.)");
        }

        _document = document;
        Name = name;
    }

    /// <summary>
    ///     Gets the name that the undo list shows.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     Gets the state of the transaction.
    /// </summary>
    public TransactionStatus Status { get; private set; } = TransactionStatus.Uninitialized;

    /// <summary>
    ///     Gets the warnings and the errors that Revit found at the end of the transaction.
    /// </summary>
    public IReadOnlyList<FailureMessage> Failures { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the method of an add-in that changes the model, or <see langword="null" /> for a person.
    /// </summary>
    public string? CalledFrom { get; set; }

    /// <summary>
    ///     Starts the transaction.
    /// </summary>
    /// <returns>The state of the transaction.</returns>
    /// <exception cref="InvalidOperationException">The document has another open transaction.</exception>
    public TransactionStatus Start()
    {
        if (_document.OpenTransaction is not null)
        {
            throw new InvalidOperationException("Starting a new transaction is not permitted. It could be because another transaction already started and has not been completed yet.");
        }

        _document.OpenTransaction = this;

        return Status = TransactionStatus.Started;
    }

    /// <summary>
    ///     Adds a changed value.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="memberName">The name of the changed member.</param>
    /// <param name="restore">The function that writes the previous value.</param>
    public void Modify(SampleElement element, string memberName, Action restore)
    {
        _modifiedMembers.Add((element, memberName));
        _restorations.Push(restore);
    }

    /// <summary>
    ///     Adds deleted elements.
    /// </summary>
    /// <param name="elements">The elements.</param>
    /// <param name="restore">The function that returns the elements to the document.</param>
    public void Delete(IReadOnlyCollection<SampleElement> elements, Action restore)
    {
        _deletedElements.AddRange(elements);
        _restorations.Push(restore);
    }

    /// <summary>
    ///     Accepts the changes if the model has no error.
    /// </summary>
    /// <returns>The state of the transaction.</returns>
    public TransactionStatus Commit()
    {
        Failures = [.. FindFailures()];
        _document.Session.ProcessFailures(this);

        if (Failures.Any(static failure => failure.GetSeverity() is not FailureSeverity.Warning))
        {
            return RollBack();
        }

        _document.OpenTransaction = null;
        _document.Session.Commit(new ModelTransaction
        {
            Name = Name,
            Document = _document,
            ModifiedElements = [.. _modifiedMembers.Select(static member => member.Element).Distinct()],
            DeletedElements = _deletedElements,
            CalledFrom = CalledFrom,
            Undo = Restore
        });

        return Status = TransactionStatus.Committed;
    }

    /// <summary>
    ///     Returns the document to the state before the start.
    /// </summary>
    /// <returns>The state of the transaction.</returns>
    public TransactionStatus RollBack()
    {
        Restore();
        _document.OpenTransaction = null;

        return Status = TransactionStatus.RolledBack;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Status is TransactionStatus.Started)
        {
            RollBack();
        }
    }

    private void Restore()
    {
        while (_restorations.TryPop(out var restore))
        {
            restore.Invoke();
        }
    }

    private IEnumerable<FailureMessage> FindFailures()
    {
        if (_document.Session.Settings.ShouldRejectTransactions)
        {
            yield return new FailureMessage("Can't keep elements joined.", FailureSeverity.Error);
        }

        var markedElements = _modifiedMembers.Where(static member => member is { MemberName: SampleParameter.MarkKey, Element.Mark.Length: > 0 }).Select(static member => member.Element).ToArray();
        if (markedElements.Any(element => _document.GetElements(element.Category.Name).Any(other => other != element && other.Mark == element.Mark)))
        {
            yield return new FailureMessage("Elements have duplicate \"Mark\" values.", FailureSeverity.Warning, markedElements);
        }
    }
}
