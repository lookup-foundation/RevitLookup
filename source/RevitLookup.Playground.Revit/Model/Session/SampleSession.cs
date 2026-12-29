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

using System.Collections.ObjectModel;
using Autodesk.Revit.Exceptions;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevitLookup.Geometry.Rendering;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using Application = Autodesk.Revit.ApplicationServices.Application;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Represents the application with its documents.
/// </summary>
internal sealed class SampleSession
{
    /// <summary>
    ///     The handle of the window of the emulated Revit, which no window of the computer has.
    /// </summary>
    public const int MainWindowHandle = 1_312_466;

    private const string FileName = "Snowdon Towers Sample Architectural.rvt";

    /// <summary>
    ///     The measured times of the slow members of a wall and a category in a project with 5,000 elements.
    /// </summary>
    private static readonly Dictionary<string, double> SlowMembers = new()
    {
        ["BoundingBox"] = 2.21,
        ["FindInserts"] = 1.47,
        ["Geometry"] = 21.4,
        ["GetDependentElements"] = 5.9,
        ["GetElements"] = 68.3,
        ["GetEntity"] = 0.61,
        ["GetJoinedElements"] = 0.84,
        ["GetMaterialArea"] = 1.1,
        ["GetValidTypes"] = 3.1,
        ["Location"] = 0.31,
        ["Parameters"] = 0.42
    };

    /// <summary>
    ///     The numbers of the calls with different arguments that return one member.
    /// </summary>
    private static readonly Dictionary<string, int> CallCounts = new() { ["BoundingBox"] = 2, ["Geometry"] = 10 };

    /// <summary>
    ///     The shortest time that a timer measures. The default resolution of a timer in Windows is 15.6 ms.
    /// </summary>
    private static readonly TimeSpan TimerResolution = TimeSpan.FromMilliseconds(16);

    private readonly List<SampleDocument> _documents = [];
    private readonly ModelSize _modelSize;
    private int _documentCount;
    private long _waitEnd;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleSession" /> class.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <param name="modelSize">The size of the document.</param>
    public SampleSession(int revitVersion, ModelSize modelSize)
    {
        RevitVersion = revitVersion;
        _modelSize = modelSize;

        Application = new Application(this);
        UiApplication = new UIApplication(this);

        OpenDocument();
    }

    /// <summary>
    ///     An event that is raised when a document commits a transaction.
    /// </summary>
    public event EventHandler<ModelTransaction>? TransactionCommitted;

    /// <summary>
    ///     Occurs when a transaction ends, before Revit accepts its changes.
    /// </summary>
    public event EventHandler<TransactionFailures>? FailuresProcessing;

    /// <summary>
    ///     Occurs after a document closes.
    /// </summary>
    public event EventHandler? DocumentClosed;

    /// <summary>
    ///     Occurs after a change of <see cref="Selection" />.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    ///     Occurs after an add-in starts a command.
    /// </summary>
    public event EventHandler? CommandPosted;

    /// <summary>
    ///     Gets the year in the name of the version.
    /// </summary>
    public int RevitVersion { get; }

    /// <summary>
    ///     Gets the application of the database.
    /// </summary>
    public Application Application { get; }

    /// <summary>
    ///     Gets the application of the user interface.
    /// </summary>
    public UIApplication UiApplication { get; }

    /// <summary>
    ///     Gets the active document, or <see langword="null" /> if a person closed it.
    /// </summary>
    public SampleDocument? Document { get; private set; }

    /// <summary>
    ///     Gets the new project that is open together with <see cref="Document" />, or <see langword="null" /> if a person closed it.
    /// </summary>
    public SampleDocument? NewProject { get; private set; }

    /// <summary>
    ///     Gets the open documents without the documents of the links.
    /// </summary>
    public IReadOnlyList<SampleDocument> Documents => _documents;

    /// <summary>
    ///     Gets the handlers of the events of the applications.
    /// </summary>
    public EventHandlers Handlers { get; } = new();

    /// <summary>
    ///     Gets the selected objects and their document.
    /// </summary>
    public (SampleDocument? Document, IReadOnlyList<Reference> References) Selection { get; private set; } = (null, []);

    /// <summary>
    ///     Gets or sets the function that waits until a person picks an object. It returns <see langword="null" /> if the person cancels the pick.
    /// </summary>
    public Func<ObjectType, Reference?> PickObject { get; set; } = static _ => null;

    /// <summary>
    ///     Gets the transactions that a person can undo, in the order of their end.
    /// </summary>
    public List<ModelTransaction> Transactions { get; } = [];

    /// <summary>
    ///     Gets the shapes that the views contain in addition to the model.
    /// </summary>
    public List<ShapeServer> Shapes { get; } = [];

    /// <summary>
    ///     Gets or sets a value indicating whether the drawing of each shape in the views fails.
    /// </summary>
    public bool ShouldFailDrawing { get; set; }

    /// <summary>
    ///     Gets or sets the units of the documents.
    /// </summary>
    public ProjectUnits Units
    {
        get;
        set
        {
            field = value;
            _documents.ForEach(document => document.Units = value);
        }
    } = ProjectUnits.Metric;

    /// <summary>
    ///     Gets or sets a value indicating whether the slow members take the same time as in Revit.
    /// </summary>
    public bool HasSlowMembers { get; set; } = true;

    /// <summary>
    ///     Gets or initializes the clock that measures the times of the members.
    /// </summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>
    ///     Gets a value indicating whether a member waits for the clock.
    /// </summary>
    public bool IsWaiting => TimeProvider.GetTimestamp() < Volatile.Read(ref _waitEnd);

    /// <summary>
    ///     Gets or sets the additional times of the members by their names.
    /// </summary>
    public IReadOnlyDictionary<string, TimeSpan> MemberDurations { get; set; } = ReadOnlyDictionary<string, TimeSpan>.Empty;

    /// <summary>
    ///     Gets or sets a value indicating whether Revit rolls back each transaction.
    /// </summary>
    public bool ShouldRejectTransactions { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit throws an exception when a client opens an element.
    /// </summary>
    public bool ShouldFailReading { get; set; }

    /// <summary>
    ///     Gets or sets the elements whose opening throws an exception.
    /// </summary>
    public IReadOnlyCollection<SampleElement> UnreadableElements { get; set; } = [];

    /// <summary>
    ///     Gets or sets the color behind the model in the views, for example <c>#FFFFFF</c>.
    /// </summary>
    public string BackgroundColor { get; set; } = "#FFFFFF";

    /// <summary>
    ///     Checks that Revit reads an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <exception cref="InternalException">A person selected the failure of the reading.</exception>
    public void EnsureReadable(SampleElement element)
    {
        if (ShouldFailReading || UnreadableElements.Contains(element))
        {
            throw new InternalException("A managed exception was thrown by Revit or by one of its external applications.");
        }
    }

    /// <summary>
    ///     Selects objects.
    /// </summary>
    /// <param name="document">The document with the objects.</param>
    /// <param name="references">The references to the objects.</param>
    public void Select(SampleDocument? document, IReadOnlyList<Reference> references)
    {
        if (document != Selection.Document || !references.Select(GetKey).SequenceEqual(Selection.References.Select(GetKey)))
        {
            Selection = (document, references);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        static (SampleElement, string, SampleElement?) GetKey(Reference reference)
        {
            return (reference.m_proxy.Element, reference.ConvertToStableRepresentation(reference.m_proxy.Element.Document.Object), reference.m_proxy.Link);
        }
    }

    /// <summary>
    ///     Draws the shapes in the views of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    public void DrawShapes(Document document)
    {
        if (ShouldFailDrawing)
        {
            foreach (var shape in Shapes.FindAll(shape => shape.Document == document))
            {
                shape.Fail();
            }
        }
    }

    /// <summary>
    ///     Starts a command.
    /// </summary>
    public void PostCommand()
    {
        CommandPosted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Opens the document.
    /// </summary>
    public void OpenDocument()
    {
        Document = Open(_modelSize is ModelSize.Empty ? "Project1" : FileName, _modelSize);
    }

    /// <summary>
    ///     Closes the document.
    /// </summary>
    public void CloseDocument()
    {
        Close(Document);
        Document = null;
    }

    /// <summary>
    ///     Opens a new project without elements.
    /// </summary>
    public void OpenNewProject()
    {
        NewProject = Open(_modelSize is ModelSize.Empty ? "Project2" : "Project1", ModelSize.Empty);
    }

    /// <summary>
    ///     Closes the new project.
    /// </summary>
    public void CloseNewProject()
    {
        Close(NewProject);
        NewProject = null;
    }

    /// <summary>
    ///     Finds an open document or a document that it links.
    /// </summary>
    /// <param name="id">The identifier of the document.</param>
    /// <returns>The document, or <see langword="null" /> if no open document has the identifier.</returns>
    public SampleDocument? FindDocument(string id)
    {
        return _documents.Select(document => document.FindDocument(id)).FirstOrDefault(static document => document is not null);
    }

    /// <summary>
    ///     Reports the failures of a transaction to the handlers of the add-ins.
    /// </summary>
    /// <param name="failures">The failures, whose result the handlers change.</param>
    public void ProcessFailures(TransactionFailures failures)
    {
        FailuresProcessing?.Invoke(this, failures);
    }

    /// <summary>
    ///     Reports a transaction that a document committed.
    /// </summary>
    /// <param name="transaction">The description of the change.</param>
    public void Commit(ModelTransaction transaction)
    {
        if (transaction.Undo is not null)
        {
            Transactions.Add(transaction);
        }

        TransactionCommitted?.Invoke(this, transaction);
        RemoveMissingReferences();
    }

    /// <summary>
    ///     Undoes a transaction.
    /// </summary>
    /// <param name="transaction">The last one of <see cref="Transactions" /> in its document.</param>
    public void Undo(ModelTransaction transaction)
    {
        Transactions.Remove(transaction);
        transaction.Undo!.Invoke();
        Commit(new ModelTransaction { Name = transaction.Name, Document = transaction.Document, AddedElements = transaction.DeletedElements, ModifiedElements = transaction.ModifiedElements, IsUndone = true });
    }

    /// <summary>
    ///     Blocks the thread of Revit during the time that a member needs.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    public void Wait(string memberName)
    {
        var slowTime = HasSlowMembers ? TimeSpan.FromMilliseconds(SlowMembers.GetValueOrDefault(memberName)) : TimeSpan.Zero;
        var duration = slowTime + MemberDurations.GetValueOrDefault(memberName);

        if (duration == TimeSpan.Zero)
        {
            return;
        }

        duration /= CallCounts.GetValueOrDefault(memberName, 1);
        var startTime = TimeProvider.GetTimestamp();
        if (duration > TimerResolution)
        {
            var delayTask = Task.Delay(duration, TimeProvider);
            Volatile.Write(ref _waitEnd, startTime + (long)(duration.TotalSeconds * TimeProvider.TimestampFrequency));
            delayTask.Wait();
        }

        // The timer can fire a fraction of a millisecond too early
        var spinWait = new SpinWait();

        while (TimeProvider.GetElapsedTime(startTime) < duration)
        {
            spinWait.SpinOnce(sleep1Threshold: -1);
        }
    }

    private SampleDocument Open(string name, ModelSize modelSize)
    {
        var document = new SampleDocument($"d:{++_documentCount}", name, modelSize, this) { Units = Units };
        _documents.Add(document);

        return document;
    }

    private void Close(SampleDocument? document)
    {
        if (document is not null)
        {
            document.IsClosed = true;
            _documents.Remove(document);
            Transactions.RemoveAll(transaction => transaction.Document == document);
            DocumentClosed?.Invoke(this, EventArgs.Empty);
            RemoveMissingReferences();
        }
    }

    private void RemoveMissingReferences()
    {
        Select(Selection.Document, [.. Selection.References.Where(static reference => reference.m_proxy is { Element: { IsDeleted: false, Document.IsValid: true }, Link: null or { IsDeleted: false } })]);
    }
}
