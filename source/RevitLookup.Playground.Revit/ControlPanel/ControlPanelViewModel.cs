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

using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Playground.Revit.ControlPanel.Documents;
using RevitLookup.Playground.Revit.ControlPanel.Product;
using RevitLookup.Playground.Revit.ControlPanel.Revit;
using RevitLookup.Playground.Revit.ControlPanel.Updates;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the control panel of the emulated Revit.
/// </summary>
/// <param name="revitLookup">The commands of RevitLookup and its window process.</param>
/// <param name="documents">The documents in Revit.</param>
/// <param name="revit">The settings and the state of Revit.</param>
/// <param name="updates">The releases and the installation of RevitLookup.</param>
/// <param name="pick">The pick that RevitLookup waits for.</param>
internal sealed partial class ControlPanelViewModel(RevitLookupViewModel revitLookup, DocumentsViewModel documents, RevitViewModel revit, UpdatesViewModel updates, PickViewModel pick) : ObservableObject
{
    /// <summary>
    ///     Gets the commands of RevitLookup and its window process.
    /// </summary>
    public RevitLookupViewModel RevitLookup { get; } = revitLookup;

    /// <summary>
    ///     Gets the documents in Revit.
    /// </summary>
    public DocumentsViewModel Documents { get; } = documents;

    /// <summary>
    ///     Gets the settings and the state of Revit.
    /// </summary>
    public RevitViewModel Revit { get; } = revit;

    /// <summary>
    ///     Gets the releases and the installation of RevitLookup.
    /// </summary>
    public UpdatesViewModel Updates { get; } = updates;

    /// <summary>
    ///     Gets the pick that RevitLookup waits for.
    /// </summary>
    public PickViewModel Pick { get; } = pick;

    /// <summary>
    ///     Gets or sets the index of the visible tab in the order RevitLookup, documents, Revit, updates.
    /// </summary>
    [ObservableProperty]
    public partial int SelectedTabIndex { get; set; }
}
