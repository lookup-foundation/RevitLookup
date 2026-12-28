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

using Autodesk.Revit.UI;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using RevitLookup.Commands;

namespace RevitLookup.Ribbon;

/// <summary>
///     Represents the buttons of RevitLookup on the ribbon.
/// </summary>
/// <param name="application">The application with the ribbon.</param>
/// <param name="settings">The settings of the ribbon.</param>
internal sealed partial class RevitRibbon(UIControlledApplication application, RibbonSettings settings)
{
    private const string PanelName = "RevitLookup";
    private const string SelectionShortcut = "Fn12";
    private const string SelectionText = "Inspect Selection";
    private const string SelectionToolTip = "Shows the properties and methods of the selected elements. If the selection is empty, the window shows the active view.";

    private RibbonPanel? _modifyPanel;

    /// <summary>
    ///     Adds the button to the tab Add-Ins and, if the settings contain it, to the tab Modify.
    /// </summary>
    /// <remarks>The add-in calls the method once when Revit starts.</remarks>
    public void Create()
    {
        var button = application.CreatePanel(PanelName).AddSplitButton("RevitLookup", "RevitLookup");

        var openButton = button.AddPushButton<OpenWindowCommand>("Open RevitLookup").SetAvailabilityController<AlwaysAvailableController>();
        SetProductIcon(openButton);
        openButton.SetToolTip("Opens the window or brings it to the front.");

        var selectionButton = AddCommand<OpenSelectionCommand>(button, SelectionText, "Selection", SelectionToolTip);
        AddCommand<OpenActiveViewCommand>(button, "Inspect Active View", "ActiveView", "Shows the properties and methods of the active view.");
        AddCommand<OpenDocumentCommand>(button, "Inspect Document", "Document", "Shows the properties and methods of the active document.");
        AddCommand<PickFaceCommand>(button, "Pick Face", "Face", "Select a face in the view to see its properties and methods.");
        AddCommand<PickEdgeCommand>(button, "Pick Edge", "Edge", "Select an edge in the view to see its properties and methods.");
        AddCommand<PickPointCommand>(button, "Pick Point", "Point", "Select a point on an element to see its coordinates.");
        AddCommand<PickSubelementCommand>(button, "Pick Subelement", "Subelement", "Select a subelement in the view to see its properties and methods.");
        AddCommand<PickLinkedElementCommand>(button, "Pick Linked Element", "LinkedElement", "Select an element of a link to see its properties and methods.");

        // A click on the button runs its first command, whatever command of the menu ran last
        button.IsSynchronizedWithCurrentItem = false;

        UpdateModifyTab();
        settings.Changed += (_, _) => UpdateModifyTabEvent.Raise();

        // After this event, the ribbon contains the commands of every add-in, and one of them can have the same shortcut
        application.ControlledApplication.ApplicationInitialized += (_, _) => selectionButton.TryAddShortcuts(SelectionShortcut);
    }

    [ExternalEvent]
    private void UpdateModifyTab()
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

    private static PushButton AddCommand<TCommand>(SplitButton button, string text, string iconName, string toolTip) where TCommand : IExternalCommand, new()
    {
        var command = button.AddPushButton<TCommand>(text);
        command.SetToolTip(toolTip);

        // Before Revit 2024, the only theme is light. Later, the extension replaces the name of the theme.
        command.SetImage($"/RevitLookup;component/Ribbon/Icons/{iconName}16-Light.png");
        command.SetLargeImage($"/RevitLookup;component/Ribbon/Icons/{iconName}32-Light.png");

        return command;
    }

    private static void SetProductIcon(PushButton button)
    {
        button.SetImage("/RevitLookup;component/Ribbon/Icons/RevitLookup16.png");
        button.SetLargeImage("/RevitLookup;component/Ribbon/Icons/RevitLookup32.png");
    }
}
