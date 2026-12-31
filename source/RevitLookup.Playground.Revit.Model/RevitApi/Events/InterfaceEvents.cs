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

/// <summary>The data of the event Idling.</summary>
public class IdlingEventArgs : RevitAPIPreEventArgs;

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

/// <summary>The data of the event SelectionChanged.</summary>
public class SelectionChangedEventArgs : RevitAPISingleEventArgs
{
    public IList<Reference> GetReferences()
    {
        return [.. m_proxy.GetItems<Reference>()];
    }

    public ISet<ElementId> GetSelectedElements()
    {
        return m_proxy.GetItems<ElementId>().ToHashSet();
    }

    public Document GetDocument()
    {
        return m_proxy.Get<Document>()!;
    }
}

/// <summary>The data of the event ThemeChanged.</summary>
public class ThemeChangedEventArgs : RevitAPISingleEventArgs;
