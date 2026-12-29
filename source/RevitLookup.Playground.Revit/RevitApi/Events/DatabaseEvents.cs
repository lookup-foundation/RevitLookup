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
    public bool IsValidObject => true;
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

/// <summary>The data of the event DocumentReloadedLatest.</summary>
public class DocumentReloadedLatestEventArgs : RevitAPIPostDocEventArgs
{
    public string? Location => m_proxy.Get<string>();
}

/// <summary>The data of the event DocumentReloadingLatest.</summary>
public class DocumentReloadingLatestEventArgs : RevitAPIPreDocEventArgs;

/// <summary>The data of the event ElementTypeDuplicated.</summary>
public class ElementTypeDuplicatedEventArgs : RevitAPIPostDocEventArgs
{
    public ElementId NewElementTypeId => m_proxy.GetId();
    public string? NewName => m_proxy.Get<string>();
    public ElementId OriginalElementTypeId => m_proxy.GetId();
}

/// <summary>The data of the event ElementTypeDuplicating.</summary>
public class ElementTypeDuplicatingEventArgs : RevitAPIPreDocEventArgs
{
    public ElementId ElementTypeId => m_proxy.GetId();
}

/// <summary>The data of the event FamilyLoadedIntoDocument.</summary>
public class FamilyLoadedIntoDocumentEventArgs : RevitAPIPostDocEventArgs
{
    public ElementId NewFamilyId => m_proxy.GetId();
    public ElementId OriginalFamilyId => m_proxy.GetId();
    public string? FamilyPath => m_proxy.Get<string>();
    public string? FamilyName => m_proxy.Get<string>();
}

/// <summary>The data of the event FamilyLoadingIntoDocument.</summary>
public class FamilyLoadingIntoDocumentEventArgs : RevitAPIPreDocEventArgs
{
    public string? FamilyPath => m_proxy.Get<string>();
    public string? FamilyName => m_proxy.Get<string>();
}

/// <summary>The data of the event DocumentWorksharingEnabled.</summary>
public class DocumentWorksharingEnabledEventArgs : RevitAPISingleEventArgs
{
    public Document? GetDocument() => m_proxy.Get<Document>();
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

/// <summary>The data of the event WorksharedOperationProgressChanged.</summary>
public class WorksharedOperationProgressChangedEventArgs : RevitAPISingleEventArgs
{
    public RevitAPIEventStatus Status => m_proxy.Get<RevitAPIEventStatus>();
    public string? Location => m_proxy.Get<string>();
}

/// <summary>The data of the event LinkedResourceOpened.</summary>
public class LinkedResourceOpenedEventArgs : RevitAPIPostDocEventArgs
{
    public string? LinkedResourcePathName => m_proxy.Get<string>();
    public ElementId ResourceTypeId => m_proxy.GetId();
}

/// <summary>The data of the event LinkedResourceOpening.</summary>
public class LinkedResourceOpeningEventArgs : RevitAPIPreDocEventArgs
{
    public string? LinkedResourcePathName => m_proxy.Get<string>();
}

/// <summary>The data of the event DocumentSynchronizedWithCentral.</summary>
public class DocumentSynchronizedWithCentralEventArgs : RevitAPIPostDocEventArgs;

/// <summary>The data of the event DocumentSynchronizingWithCentral.</summary>
public class DocumentSynchronizingWithCentralEventArgs : RevitAPIPreDocEventArgs
{
    public string? Comments => m_proxy.Get<string>();
    public string? Location => m_proxy.Get<string>();
}

/// <summary>The data of the event DocumentOpened.</summary>
public class DocumentOpenedEventArgs : RevitAPIPostDocEventArgs;

/// <summary>The data of the event DocumentOpening.</summary>
public class DocumentOpeningEventArgs : RevitAPIPreEventArgs
{
    public string? PathName => m_proxy.Get<string>();
}

/// <summary>The data of the event ViewsExportedByContext.</summary>
public class ViewsExportedByContextEventArgs : RevitAPIPostDocEventArgs
{
    public IList<ElementId> GetViewIds() => [.. m_proxy.GetItems<ElementId>()];
}

/// <summary>The data of the event ViewsExportingByContext.</summary>
public class ViewsExportingByContextEventArgs : RevitAPIPreDocEventArgs
{
    public IList<ElementId> GetViewIds() => [.. m_proxy.GetItems<ElementId>()];
}

/// <summary>The data of the event ViewExported.</summary>
public class ViewExportedEventArgs : RevitAPIPostDocEventArgs
{
    public ElementId ViewId => m_proxy.GetId();
}

/// <summary>The data of the event ViewExporting.</summary>
public class ViewExportingEventArgs : RevitAPIPreDocEventArgs
{
    public ElementId ViewId => m_proxy.GetId();
}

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

/// <summary>The data of the event FileImported.</summary>
public class FileImportedEventArgs : RevitAPIPostDocEventArgs
{
    public ElementId ImportedInstanceId => m_proxy.GetId();
    public ImportExportFileFormat Format => m_proxy.Get<ImportExportFileFormat>();
    public string? Path => m_proxy.Get<string>();
}

/// <summary>The data of the event FileImporting.</summary>
public class FileImportingEventArgs : RevitAPIPreDocEventArgs
{
    public ImportExportFileFormat Format => m_proxy.Get<ImportExportFileFormat>();
    public string? Path => m_proxy.Get<string>();
}

/// <summary>The data of the event DocumentCreated.</summary>
public class DocumentCreatedEventArgs : RevitAPIPostDocEventArgs;

/// <summary>The data of the event DocumentCreating.</summary>
public class DocumentCreatingEventArgs : RevitAPIPreEventArgs
{
    public string? Template => m_proxy.Get<string>();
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

/// <summary>The data of the event ViewPrinted.</summary>
public class ViewPrintedEventArgs : RevitAPIPostDocEventArgs
{
    public View? View => m_proxy.Get<View>();
    public int TotalViews => m_proxy.Get<int>();
    public int Index => m_proxy.Get<int>();
}

/// <summary>The data of the event ViewPrinting.</summary>
public class ViewPrintingEventArgs : RevitAPIPreDocEventArgs
{
    public View? View => m_proxy.Get<View>();
    public int TotalViews => m_proxy.Get<int>();
    public int Index => m_proxy.Get<int>();
}

/// <summary>The data of the event DocumentPrinted.</summary>
public class DocumentPrintedEventArgs : RevitAPIPostDocEventArgs
{
    public IList<ElementId> GetPrintedViewElementIds() => [.. m_proxy.GetItems<ElementId>()];
    public IList<ElementId> GetFailedViewElementIds() => [.. m_proxy.GetItems<ElementId>()];
}

/// <summary>The data of the event DocumentPrinting.</summary>
public class DocumentPrintingEventArgs : RevitAPIPreDocEventArgs
{
    public IList<ElementId> GetViewElementIds() => [.. m_proxy.GetItems<ElementId>()];
}

/// <summary>The data of the event DocumentSavedAs.</summary>
public class DocumentSavedAsEventArgs : RevitAPIPostDocEventArgs
{
    public bool IsSavingAsCentralFile => m_proxy.Get<bool>();
    public string? OriginalPath => m_proxy.Get<string>();
}

/// <summary>The data of the event DocumentSavingAs.</summary>
public class DocumentSavingAsEventArgs : RevitAPIPreDocEventArgs
{
    public bool IsSavingAsCentralFile => m_proxy.Get<bool>();
    public string? PathName => m_proxy.Get<string>();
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

/// <summary>The data of the event ApplicationInitialized.</summary>
public class ApplicationInitializedEventArgs : RevitAPISingleEventArgs;

/// <summary>The stage of an operation.</summary>
public enum ProgressStage { Started, RangeChanged, PositionChanged, CaptionChanged, Unchanged, Finished }

/// <summary>The result of the operation of an event.</summary>
public enum RevitAPIEventStatus { Failed = -1, Succeeded, Cancelled }

/// <summary>The operation that changed a document.</summary>
public enum UndoOperation { TransactionCommitted, TransactionRolledBack, TransactionGroupRolledBack, TransactionUndone, TransactionRedone }
