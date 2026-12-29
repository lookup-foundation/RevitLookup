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
using CommunityToolkit.Mvvm.ComponentModel;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the control panel of the emulated Revit.
/// </summary>
internal sealed partial class ControlPanelViewModel : ObservableObject, IDisposable
{
    private const int DocumentTabIndex = 1;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ControlPanelViewModel" /> class.
    /// </summary>
    /// <param name="commands">The commands on the ribbon.</param>
    /// <param name="document">The document in Revit.</param>
    /// <param name="revit">The settings and the state of Revit.</param>
    /// <param name="gitHub">The releases of RevitLookup.</param>
    public ControlPanelViewModel(CommandsViewModel commands, DocumentViewModel document, RevitViewModel revit, GitHubViewModel gitHub)
    {
        Commands = commands;
        Document = document;
        Revit = revit;
        GitHub = gitHub;

        document.PropertyChanged += OnDocumentPropertyChanged;
    }

    /// <summary>
    ///     Gets the commands on the ribbon.
    /// </summary>
    public CommandsViewModel Commands { get; }

    /// <summary>
    ///     Gets the document in Revit.
    /// </summary>
    public DocumentViewModel Document { get; }

    /// <summary>
    ///     Gets the settings and the state of Revit.
    /// </summary>
    public RevitViewModel Revit { get; }

    /// <summary>
    ///     Gets the releases of RevitLookup.
    /// </summary>
    public GitHubViewModel GitHub { get; }

    /// <summary>
    ///     Gets or sets the index of the visible tab in the order commands, document, Revit, GitHub.
    /// </summary>
    /// <remarks>If the window asks a person to pick an object, the tab with the pick opens.</remarks>
    [ObservableProperty]
    public partial int SelectedTabIndex { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        Document.PropertyChanged -= OnDocumentPropertyChanged;
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(DocumentViewModel.IsPickActive) && Document.IsPickActive)
        {
            SelectedTabIndex = DocumentTabIndex;
        }
    }
}
