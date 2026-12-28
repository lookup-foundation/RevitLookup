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

using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Descriptors.Commands;
using RevitLookup.Descriptors.Ribbon;
using RevitLookup.Descriptors.Wpf;
using DrawingImage = System.Drawing.Image;
using MediaColor = System.Windows.Media.Color;
using WindowsRibbonItem = Autodesk.Windows.RibbonItem;
using WindowsRibbonPanel = Autodesk.Windows.RibbonPanel;
using WindowsRibbonTab = Autodesk.Windows.RibbonTab;

namespace RevitLookup.Descriptors;

/// <summary>
///     Represents the descriptors of the interface of Revit.
/// </summary>
internal static class RevitUiDescriptors
{
    /// <summary>
    ///     Gets the map of the types of <c>RevitAPIUI.dll</c>, the ribbon, WPF, and the images of <c>System.Drawing</c>.
    /// </summary>
    public static DescriptorMap Default { get; } = new DescriptorMapBuilder()
        // Application
        .Add<UIApplication>(static _ => new UiApplicationDescriptor())
        .Add<UIDocument>(static _ => new UiDocumentDescriptor())
        .Add<Autodesk.Revit.UI.Selection.Selection>(static _ => new SelectionDescriptor())
        .Add<RevitCommandId>(static commandId => new RevitCommandIdDescriptor(commandId))

        // Ribbon
        .Add<RibbonItem>(static item => new RibbonItemDescriptor(item))
        .Add<RibbonPanel>(static panel => new RibbonPanelDescriptor(panel))
        .Add<WindowsRibbonItem>(static item => new RibbonItemDescriptor(item))
        .Add<WindowsRibbonPanel>(static panel => new RibbonPanelDescriptor(panel))
        .Add<WindowsRibbonTab>(static tab => new RibbonTabDescriptor(tab))

        // WPF
        .Add<DependencyObject>(static dependencyObject => new DependencyObjectDescriptor(dependencyObject))
        .Add<UIElement>(static _ => new UiElementDescriptor())
        .Add<MediaColor>(static color => new MediaColorDescriptor(color))
        .Add<BitmapSource>(static image => new ImageDescriptor(image))
        .Add<DrawingImage>(static image => new ImageDescriptor(image))
        .Add<INotifyPropertyChanged>(static _ => new NotifyPropertyChangedDescriptor())
        .Build();
}
