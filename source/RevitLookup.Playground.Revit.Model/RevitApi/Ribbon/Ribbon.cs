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

using Bogus;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Registries;

namespace Autodesk.Windows;

/// <summary>The user interface of Revit.</summary>
public static class ComponentManager
{
    public static RibbonControl Ribbon { get; } = new();
}

public class RibbonControl
{
    public IReadOnlyList<RibbonTab> Tabs { get; } = SampleRibbon.CreateTabs();
}

/// <summary>A tab of the ribbon.</summary>
public class RibbonTab
{
    internal readonly (string Title, RibbonPanel[] Panels) m_proxy;

    internal RibbonTab(string title, RibbonPanel[] panels)
    {
        m_proxy = (title, panels);
    }

    public string Title => m_proxy.Title;
    public string Id => SampleRibbon.CreateIdentifier(Title);
    public IReadOnlyList<RibbonPanel> Panels => m_proxy.Panels;
}

/// <summary>A panel of a tab.</summary>
public class RibbonPanel
{
    internal readonly RibbonPanelSource m_proxy;

    internal RibbonPanel(RibbonPanelSource source)
    {
        m_proxy = source;
    }

    public string? UID => SampleRibbon.CreateIdentifier(m_proxy.Title).OrNull(SampleRandom.Create($"Ribbon/{m_proxy.Title}/{nameof(UID)}").Faker, 0.75f);
    public RibbonPanelSource Source => m_proxy;
}

public class RibbonPanelSource
{
    internal readonly (string Title, RibbonButton[] Buttons) m_proxy;

    internal RibbonPanelSource(string title, RibbonButton[] buttons)
    {
        m_proxy = (title, buttons);
    }

    public string Title => m_proxy.Title;
    public string Id => SampleRibbon.CreateIdentifier(Title);
    public IReadOnlyList<RibbonButton> Items => m_proxy.Buttons;
}

/// <summary>A button that starts a command.</summary>
public class RibbonButton
{
    internal readonly string m_proxy;

    internal RibbonButton(string title)
    {
        m_proxy = title;
    }

    public string Text => m_proxy;
    public string Id => SampleRibbon.CreateIdentifier(Text);
}
