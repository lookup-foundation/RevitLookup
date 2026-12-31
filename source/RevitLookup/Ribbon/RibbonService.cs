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
using Autodesk.Revit.UI;
using Microsoft.Extensions.Hosting;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using RevitLookup.Commands;

namespace RevitLookup.Ribbon;

/// <summary>
///     Represents the buttons of RevitLookup on the ribbon.
/// </summary>
/// <param name="application">The application with the ribbon.</param>
/// <param name="settings">The settings of the ribbon.</param>
internal sealed partial class RibbonService(UIControlledApplication application, RibbonSettings settings) : IHostedService
{
    private const string PanelName = "RevitLookup";
    private const string SelectionShortcut = "Fn12";
    private const string SelectionText = "Inspect Selection";
    private const string SelectionToolTip = "Shows the properties and methods of the selected elements, or of the active view if the selection is empty.";

    private RibbonPanel? _modifyPanel;
    private PushButton? _selectionButton;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        CreateAddInsPanel();
        UpdateModifyPanel();

        settings.Changed += OnSettingsChanged;
        application.ControlledApplication.ApplicationInitialized += OnApplicationInitialized;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        settings.Changed -= OnSettingsChanged;
        application.ControlledApplication.ApplicationInitialized -= OnApplicationInitialized;

        return Task.CompletedTask;
    }

    private void CreateAddInsPanel()
    {
        var menu = application.CreatePanel(PanelName).AddPullDownButton("RevitLookup", "RevitLookup");
        SetProductIcon(menu);

        menu.AddPushButton<OpenWindowCommand>("Open RevitLookup")
            .SetAvailabilityController<AlwaysAvailableController>()
            .SetToolTip("Shows the RevitLookup window.");

        _selectionButton = menu.AddPushButton<OpenSelectionCommand>(SelectionText);
        _selectionButton.SetToolTip(SelectionToolTip);

        menu.AddPushButton<OpenActiveViewCommand>("Inspect Active View").SetToolTip("Shows the properties and methods of the active view.");
        menu.AddPushButton<OpenDocumentCommand>("Inspect Document").SetToolTip("Shows the properties and methods of the active document.");
        menu.AddPushButton<PickFaceCommand>("Pick Face").SetToolTip("Select a face in the view to see its properties and methods.");
        menu.AddPushButton<PickEdgeCommand>("Pick Edge").SetToolTip("Select an edge in the view to see its properties and methods.");
        menu.AddPushButton<PickPointCommand>("Pick Point").SetToolTip("Select a point on an element to see its coordinates.");
        menu.AddPushButton<PickSubelementCommand>("Pick Subelement").SetToolTip("Select a subelement in the view to see its properties and methods.");
        menu.AddPushButton<PickLinkedElementCommand>("Pick Linked Element").SetToolTip("Select a linked element to see its properties and methods.");
    }

    [ExternalEvent]
    private void UpdateModifyPanel()
    {
        if (settings.HasModifyTabButton && _modifyPanel is null)
        {
            _modifyPanel = application.CreatePanel(PanelName, "Modify");

            var button = _modifyPanel.AddPushButton<OpenSelectionCommand>(SelectionText);
            SetProductIcon(button);
            button.SetToolTip(SelectionToolTip);
        }
        else if (!settings.HasModifyTabButton && _modifyPanel is not null)
        {
            _modifyPanel.RemovePanel();
            _modifyPanel = null;
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        UpdateModifyPanelEvent.Raise();
    }

    /// <summary>
    ///     Adds the keyboard shortcut after every add-in added its commands to the ribbon.
    /// </summary>
    private void OnApplicationInitialized(object? sender, ApplicationInitializedEventArgs eventArgs)
    {
        _selectionButton?.TryAddShortcuts(SelectionShortcut);
    }

    private static void SetProductIcon(RibbonButton button)
    {
        button.SetImage("/RevitLookup;component/Ribbon/Icons/RevitLookup16.png");
        button.SetLargeImage("/RevitLookup;component/Ribbon/Icons/RevitLookup32.png");
    }
}
