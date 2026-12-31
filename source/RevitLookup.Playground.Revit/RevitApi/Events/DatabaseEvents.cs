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

using RevitLookup.Playground.Revit.Events;

namespace Autodesk.Revit.DB.Events;

/// <summary>The data of a group of events.</summary>
public abstract class RevitAPIEventArgs : EventArgs, IDisposable
{
    internal EventValues m_proxy = EventValues.Empty;
    public bool Cancellable => m_proxy.Get<bool>();
    public bool IsCancelled() => m_proxy.Get<bool>();
    public void Dispose() { }
}

/// <summary>The data of a group of events.</summary>
public abstract class RevitAPISingleEventArgs : RevitAPIEventArgs;

/// <summary>The data of a group of events.</summary>
public abstract class RevitAPIPreEventArgs : RevitAPIEventArgs
{
    public void Cancel() { }
}

/// <summary>The data of a group of events.</summary>
public abstract class RevitAPIPreDocEventArgs : RevitAPIPreEventArgs
{
    public Document? Document => m_proxy.Get<Document>();
}

/// <summary>The data of a group of events.</summary>
public abstract class RevitAPIPostEventArgs : RevitAPIEventArgs
{
    public RevitAPIEventStatus Status => m_proxy.Get<RevitAPIEventStatus>();
}

/// <summary>The data of a group of events.</summary>
public abstract class RevitAPIPostDocEventArgs : RevitAPIPostEventArgs
{
    public Document? Document => m_proxy.Get<Document>();
}

/// <summary>The data of the event ProgressChanged.</summary>
public class ProgressChangedEventArgs : RevitAPISingleEventArgs
{
    public string? Caption => m_proxy.Get<string>();
    public int UpperRange => m_proxy.Get<int>();
    public int LowerRange => m_proxy.Get<int>();
    public int Position => m_proxy.Get<int>();
    public ProgressStage Stage => m_proxy.Get<ProgressStage>();
    public void Cancel() { }
}

/// <summary>The data of the event DocumentOpened.</summary>
public class DocumentOpenedEventArgs : RevitAPIPostDocEventArgs;

/// <summary>The data of the event FileExported.</summary>
public class FileExportedEventArgs : RevitAPIPostDocEventArgs
{
    public ImportExportFileFormat Format => m_proxy.Get<ImportExportFileFormat>();
    public string? Path => m_proxy.Get<string>();
    public bool BackgroundOperation => m_proxy.Get<bool>();
}

/// <summary>The data of the event FileExporting.</summary>
public class FileExportingEventArgs : RevitAPIPreDocEventArgs
{
    public ImportExportFileFormat Format => m_proxy.Get<ImportExportFileFormat>();
    public string? Path => m_proxy.Get<string>();
    public bool BackgroundOperation => m_proxy.Get<bool>();
}

/// <summary>The data of the event DocumentClosed.</summary>
public class DocumentClosedEventArgs : RevitAPIPostEventArgs
{
    public int DocumentId => m_proxy.Get<int>();
}

/// <summary>The data of the event DocumentClosing.</summary>
public class DocumentClosingEventArgs : RevitAPIPreDocEventArgs
{
    public int DocumentId => m_proxy.Get<int>();
}

/// <summary>The data of the event DocumentSaved.</summary>
public class DocumentSavedEventArgs : RevitAPIPostDocEventArgs;

/// <summary>The data of the event DocumentSaving.</summary>
public class DocumentSavingEventArgs : RevitAPIPreDocEventArgs;

/// <summary>The data of the event FailuresProcessing.</summary>
public class FailuresProcessingEventArgs : RevitAPISingleEventArgs
{
    public FailuresAccessor GetFailuresAccessor() => m_proxy.Get<FailuresAccessor>()!;
    public FailureProcessingResult GetProcessingResult() => m_proxy.Get<FailuresAccessor>(nameof(GetFailuresAccessor))?.m_proxy.Result ?? m_proxy.Get<FailureProcessingResult>();
    public void SetProcessingResult(FailureProcessingResult failureProcessingResult) => GetFailuresAccessor().m_proxy.Result = failureProcessingResult;
}

/// <summary>The data of the event DocumentChanged.</summary>
public class DocumentChangedEventArgs : RevitAPISingleEventArgs
{
    public UndoOperation Operation => m_proxy.Get<UndoOperation>();
    public ICollection<ElementId> GetAddedElementIds() => [.. m_proxy.GetItems<ElementId>()];
    public ICollection<ElementId> GetDeletedElementIds() => [.. m_proxy.GetItems<ElementId>()];
    public ICollection<ElementId> GetModifiedElementIds() => [.. m_proxy.GetItems<ElementId>()];
    public Document GetDocument() => m_proxy.Get<Document>()!;
    public IList<string> GetTransactionNames() => [.. m_proxy.GetItems<string>()];
}

/// <summary>The stage of an operation.</summary>
public enum ProgressStage { Started, RangeChanged, PositionChanged, CaptionChanged, Unchanged, Finished }

/// <summary>The result of the operation of an event.</summary>
public enum RevitAPIEventStatus { Failed = -1, Succeeded, Cancelled }

/// <summary>The operation that changed a document.</summary>
public enum UndoOperation { TransactionCommitted, TransactionRolledBack, TransactionGroupRolledBack, TransactionUndone, TransactionRedone }
