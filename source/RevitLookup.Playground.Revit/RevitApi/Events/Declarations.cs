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
        public event EventHandler<TransferredProjectStandardsEventArgs> TransferredProjectStandards { add { } remove { } }
        public event EventHandler<TransferringProjectStandardsEventArgs> TransferringProjectStandards { add { } remove { } }
        public event EventHandler<FabricationPartBrowserChangedEventArgs> FabricationPartBrowserChanged { add { } remove { } }
        public event EventHandler<DockableFrameFocusChangedEventArgs> DockableFrameFocusChanged { add { } remove { } }
        public event EventHandler<DockableFrameVisibilityChangedEventArgs> DockableFrameVisibilityChanged { add { } remove { } }
        public event EventHandler<DisplayingOptionsDialogEventArgs> DisplayingOptionsDialog { add { } remove { } }
        public event EventHandler<ApplicationClosingEventArgs> ApplicationClosing { add { } remove { } }
        public event EventHandler<IdlingEventArgs> Idling { add { } remove { } }
        public event EventHandler<FormulaEditingEventArgs> FormulaEditing { add { } remove { } }
        public event EventHandler<DialogBoxShowingEventArgs> DialogBoxShowing { add { } remove { } }
        public event EventHandler<ViewActivatedEventArgs> ViewActivated { add { } remove { } }
        public event EventHandler<ViewActivatingEventArgs> ViewActivating { add { } remove { } }
        public event EventHandler<SelectionChangedEventArgs> SelectionChanged { add { } remove { } }
        public event EventHandler<ThemeChangedEventArgs> ThemeChanged { add { } remove { } }
        public event EventHandler<MacroUpdatedEventArgs> MacroUpdated { add { } remove { } }
    }
}

namespace Autodesk.Revit.ApplicationServices
{
    public partial class Application
    {
        public event EventHandler<DocumentReloadedLatestEventArgs> DocumentReloadedLatest { add { } remove { } }
        public event EventHandler<DocumentReloadingLatestEventArgs> DocumentReloadingLatest { add { } remove { } }
        public event EventHandler<ElementTypeDuplicatedEventArgs> ElementTypeDuplicated { add { } remove { } }
        public event EventHandler<ElementTypeDuplicatingEventArgs> ElementTypeDuplicating { add { } remove { } }
        public event EventHandler<FamilyLoadedIntoDocumentEventArgs> FamilyLoadedIntoDocument { add { } remove { } }
        public event EventHandler<FamilyLoadingIntoDocumentEventArgs> FamilyLoadingIntoDocument { add { } remove { } }
        public event EventHandler<DocumentWorksharingEnabledEventArgs> DocumentWorksharingEnabled { add { } remove { } }
        public event EventHandler<ProgressChangedEventArgs> ProgressChanged { add { } remove { } }
        public event EventHandler<WorksharedOperationProgressChangedEventArgs> WorksharedOperationProgressChanged { add { } remove { } }
        public event EventHandler<LinkedResourceOpenedEventArgs> LinkedResourceOpened { add { } remove { } }
        public event EventHandler<LinkedResourceOpeningEventArgs> LinkedResourceOpening { add { } remove { } }
        public event EventHandler<DocumentSynchronizedWithCentralEventArgs> DocumentSynchronizedWithCentral { add { } remove { } }
        public event EventHandler<DocumentSynchronizingWithCentralEventArgs> DocumentSynchronizingWithCentral { add { } remove { } }
        public event EventHandler<DocumentOpenedEventArgs> DocumentOpened { add { } remove { } }
        public event EventHandler<DocumentOpeningEventArgs> DocumentOpening { add { } remove { } }
        public event EventHandler<ViewsExportedByContextEventArgs> ViewsExportedByContext { add { } remove { } }
        public event EventHandler<ViewsExportingByContextEventArgs> ViewsExportingByContext { add { } remove { } }
        public event EventHandler<ViewExportedEventArgs> ViewExported { add { } remove { } }
        public event EventHandler<ViewExportingEventArgs> ViewExporting { add { } remove { } }
        public event EventHandler<FileExportedEventArgs> FileExported { add { } remove { } }
        public event EventHandler<FileExportingEventArgs> FileExporting { add { } remove { } }
        public event EventHandler<FileImportedEventArgs> FileImported { add { } remove { } }
        public event EventHandler<FileImportingEventArgs> FileImporting { add { } remove { } }
        public event EventHandler<DocumentCreatedEventArgs> DocumentCreated { add { } remove { } }
        public event EventHandler<DocumentCreatingEventArgs> DocumentCreating { add { } remove { } }
        public event EventHandler<DocumentClosedEventArgs> DocumentClosed { add { } remove { } }
        public event EventHandler<DocumentClosingEventArgs> DocumentClosing { add { } remove { } }
        public event EventHandler<ViewPrintedEventArgs> ViewPrinted { add { } remove { } }
        public event EventHandler<ViewPrintingEventArgs> ViewPrinting { add { } remove { } }
        public event EventHandler<DocumentPrintedEventArgs> DocumentPrinted { add { } remove { } }
        public event EventHandler<DocumentPrintingEventArgs> DocumentPrinting { add { } remove { } }
        public event EventHandler<DocumentSavedAsEventArgs> DocumentSavedAs { add { } remove { } }
        public event EventHandler<DocumentSavingAsEventArgs> DocumentSavingAs { add { } remove { } }
        public event EventHandler<DocumentSavedEventArgs> DocumentSaved { add { } remove { } }
        public event EventHandler<DocumentSavingEventArgs> DocumentSaving { add { } remove { } }
        public event EventHandler<FailuresProcessingEventArgs> FailuresProcessing { add { } remove { } }
        public event EventHandler<DocumentChangedEventArgs> DocumentChanged { add { } remove { } }
        public event EventHandler<ApplicationInitializedEventArgs> ApplicationInitialized { add { } remove { } }
    }
}

namespace Autodesk.Revit.DB
{
    public partial class Document
    {
        public event EventHandler<DocumentClosingEventArgs> DocumentClosing { add { } remove { } }
        public event EventHandler<ViewPrintedEventArgs> ViewPrinted { add { } remove { } }
        public event EventHandler<ViewPrintingEventArgs> ViewPrinting { add { } remove { } }
        public event EventHandler<DocumentPrintedEventArgs> DocumentPrinted { add { } remove { } }
        public event EventHandler<DocumentPrintingEventArgs> DocumentPrinting { add { } remove { } }
        public event EventHandler<DocumentSavedAsEventArgs> DocumentSavedAs { add { } remove { } }
        public event EventHandler<DocumentSavingAsEventArgs> DocumentSavingAs { add { } remove { } }
        public event EventHandler<DocumentSavedEventArgs> DocumentSaved { add { } remove { } }
        public event EventHandler<DocumentSavingEventArgs> DocumentSaving { add { } remove { } }
    }
}
