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

namespace Autodesk.Revit.UI.Events;

/// <summary>The data of the event TransferredProjectStandards.</summary>
public class TransferredProjectStandardsEventArgs : RevitAPISingleEventArgs
{
    public Document? TargetDocument => m_proxy.Get<Document>();
    public Document? SourceDocument => m_proxy.Get<Document>();
}

/// <summary>The data of the event TransferringProjectStandards.</summary>
public class TransferringProjectStandardsEventArgs : RevitAPIPreDocEventArgs
{
    public Document? TargetDocument => m_proxy.Get<Document>();
    public Document? SourceDocument => m_proxy.Get<Document>();
}

/// <summary>The data of the event FabricationPartBrowserChanged.</summary>
public class FabricationPartBrowserChangedEventArgs : RevitAPISingleEventArgs
{
    public int NumberOfSolutions => m_proxy.Get<int>();
    public int ServiceId => m_proxy.Get<int>();
    public ISet<ElementId> GetFabricationPartTypeIds() => m_proxy.GetItems<ElementId>().ToHashSet();
    public ISet<ElementId> GetRequiredFabricationPartTypeIds() => m_proxy.GetItems<ElementId>().ToHashSet();
    public ISet<ElementId> GetCurrentSolutionPartTypeIds() => m_proxy.GetItems<ElementId>().ToHashSet();
}

/// <summary>The data of the event DockableFrameFocusChanged.</summary>
public class DockableFrameFocusChangedEventArgs : RevitAPISingleEventArgs
{
    public bool FocusGained => m_proxy.Get<bool>();
}

/// <summary>The data of the event DockableFrameVisibilityChanged.</summary>
public class DockableFrameVisibilityChangedEventArgs : RevitAPISingleEventArgs
{
    public bool DockableFrameShown => m_proxy.Get<bool>();
}

/// <summary>The data of the event DisplayingOptionsDialog.</summary>
public class DisplayingOptionsDialogEventArgs : RevitAPIPreEventArgs
{
    public int PagesCount => m_proxy.Get<int>();
}

/// <summary>The data of the event ApplicationClosing.</summary>
public class ApplicationClosingEventArgs : RevitAPIPreEventArgs;

/// <summary>The data of the event Idling.</summary>
public class IdlingEventArgs : RevitAPIPreEventArgs;

/// <summary>The data of the event FormulaEditing.</summary>
public class FormulaEditingEventArgs : RevitAPIPreEventArgs
{
    public string? Formula => m_proxy.Get<string>();
    public ElementId ParameterId => m_proxy.GetId();
    public Document? CurrentDocument => m_proxy.Get<Document>();
}

/// <summary>The data of the event DialogBoxShowing.</summary>
public class DialogBoxShowingEventArgs : RevitAPIPreEventArgs
{
    public string? DialogId => m_proxy.Get<string>();
}

/// <summary>The data of the event ViewActivated.</summary>
public class ViewActivatedEventArgs : RevitAPIPostDocEventArgs
{
    public View? PreviousActiveView => m_proxy.Get<View>();
    public View? CurrentActiveView => m_proxy.Get<View>();
}

/// <summary>The data of the event ViewActivating.</summary>
public class ViewActivatingEventArgs : RevitAPIPreDocEventArgs
{
    public View? CurrentActiveView => m_proxy.Get<View>();
    public View? NewActiveView => m_proxy.Get<View>();
}

/// <summary>The data of the event SelectionChanged.</summary>
public class SelectionChangedEventArgs : RevitAPISingleEventArgs
{
    public IList<Reference> GetReferences() => [.. m_proxy.GetItems<Reference>()];
    public ISet<ElementId> GetSelectedElements() => m_proxy.GetItems<ElementId>().ToHashSet();
    public Document? GetDocument() => m_proxy.Get<Document>();
}

/// <summary>The data of the event ThemeChanged.</summary>
public class ThemeChangedEventArgs : RevitAPISingleEventArgs;

/// <summary>The data of the event MacroUpdated.</summary>
public class MacroUpdatedEventArgs : RevitAPISingleEventArgs;
