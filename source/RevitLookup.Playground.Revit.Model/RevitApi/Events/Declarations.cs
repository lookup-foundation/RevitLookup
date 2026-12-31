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
        public event EventHandler<IdlingEventArgs> Idling { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DialogBoxShowingEventArgs> DialogBoxShowing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ViewActivatedEventArgs> ViewActivated { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<SelectionChangedEventArgs> SelectionChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<ThemeChangedEventArgs> ThemeChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
    }
}

namespace Autodesk.Revit.ApplicationServices
{
    public partial class Application
    {
        public event EventHandler<ProgressChangedEventArgs> ProgressChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentOpenedEventArgs> DocumentOpened { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FileExportedEventArgs> FileExported { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FileExportingEventArgs> FileExporting { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentClosedEventArgs> DocumentClosed { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentClosingEventArgs> DocumentClosing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavedEventArgs> DocumentSaved { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavingEventArgs> DocumentSaving { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<FailuresProcessingEventArgs> FailuresProcessing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentChangedEventArgs> DocumentChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
    }
}

namespace Autodesk.Revit.DB
{
    public partial class Document
    {
        public event EventHandler<DocumentClosingEventArgs> DocumentClosing { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavedEventArgs> DocumentSaved { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
        public event EventHandler<DocumentSavingEventArgs> DocumentSaving { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
    }
}
