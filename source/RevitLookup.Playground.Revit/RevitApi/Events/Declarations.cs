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

using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI.Events;

namespace Autodesk.Revit.UI
{
    public partial class UIApplication
    {
        public event EventHandler<TransferredProjectStandardsEventArgs> TransferredProjectStandards { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<TransferringProjectStandardsEventArgs> TransferringProjectStandards { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FabricationPartBrowserChangedEventArgs> FabricationPartBrowserChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DockableFrameFocusChangedEventArgs> DockableFrameFocusChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DockableFrameVisibilityChangedEventArgs> DockableFrameVisibilityChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DisplayingOptionsDialogEventArgs> DisplayingOptionsDialog { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ApplicationClosingEventArgs> ApplicationClosing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<IdlingEventArgs> Idling { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FormulaEditingEventArgs> FormulaEditing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DialogBoxShowingEventArgs> DialogBoxShowing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewActivatedEventArgs> ViewActivated { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewActivatingEventArgs> ViewActivating { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<SelectionChangedEventArgs> SelectionChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ThemeChangedEventArgs> ThemeChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<MacroUpdatedEventArgs> MacroUpdated { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
    }
}

namespace Autodesk.Revit.ApplicationServices
{
    public partial class Application
    {
        public event EventHandler<DocumentReloadedLatestEventArgs> DocumentReloadedLatest { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentReloadingLatestEventArgs> DocumentReloadingLatest { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ElementTypeDuplicatedEventArgs> ElementTypeDuplicated { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ElementTypeDuplicatingEventArgs> ElementTypeDuplicating { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FamilyLoadedIntoDocumentEventArgs> FamilyLoadedIntoDocument { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FamilyLoadingIntoDocumentEventArgs> FamilyLoadingIntoDocument { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentWorksharingEnabledEventArgs> DocumentWorksharingEnabled { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ProgressChangedEventArgs> ProgressChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<WorksharedOperationProgressChangedEventArgs> WorksharedOperationProgressChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<LinkedResourceOpenedEventArgs> LinkedResourceOpened { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<LinkedResourceOpeningEventArgs> LinkedResourceOpening { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSynchronizedWithCentralEventArgs> DocumentSynchronizedWithCentral { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSynchronizingWithCentralEventArgs> DocumentSynchronizingWithCentral { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentOpenedEventArgs> DocumentOpened { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentOpeningEventArgs> DocumentOpening { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewsExportedByContextEventArgs> ViewsExportedByContext { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewsExportingByContextEventArgs> ViewsExportingByContext { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewExportedEventArgs> ViewExported { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewExportingEventArgs> ViewExporting { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FileExportedEventArgs> FileExported { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FileExportingEventArgs> FileExporting { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FileImportedEventArgs> FileImported { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FileImportingEventArgs> FileImporting { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentCreatedEventArgs> DocumentCreated { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentCreatingEventArgs> DocumentCreating { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentClosedEventArgs> DocumentClosed { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentClosingEventArgs> DocumentClosing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewPrintedEventArgs> ViewPrinted { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewPrintingEventArgs> ViewPrinting { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentPrintedEventArgs> DocumentPrinted { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentPrintingEventArgs> DocumentPrinting { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavedAsEventArgs> DocumentSavedAs { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavingAsEventArgs> DocumentSavingAs { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavedEventArgs> DocumentSaved { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavingEventArgs> DocumentSaving { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FailuresProcessingEventArgs> FailuresProcessing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentChangedEventArgs> DocumentChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ApplicationInitializedEventArgs> ApplicationInitialized { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
    }
}

namespace Autodesk.Revit.DB
{
    public partial class Document
    {
        public event EventHandler<DocumentClosingEventArgs> DocumentClosing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewPrintedEventArgs> ViewPrinted { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewPrintingEventArgs> ViewPrinting { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentPrintedEventArgs> DocumentPrinted { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentPrintingEventArgs> DocumentPrinting { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavedAsEventArgs> DocumentSavedAs { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavingAsEventArgs> DocumentSavingAs { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavedEventArgs> DocumentSaved { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavingEventArgs> DocumentSaving { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
    }
}
