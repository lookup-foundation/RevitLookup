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
using Nice3point.Revit.Toolkit.External;
using RevitLookup.Abstractions.Settings;
using RevitLookup.Commands.Controllers;

namespace RevitLookup.Commands;

/// <summary>
///     Provides the RevitLookup ribbon panel and buttons in the Revit ribbon.
/// </summary>
/// <param name="settingsService">The settings service that determines which ribbon layout to create.</param>
public sealed partial class RevitRibbonService(ISettingsService settingsService)
{
    private readonly List<RibbonPanel> _createdPanels = new(2);

    /// <summary>
    ///     Creates the RevitLookup ribbon panel and its buttons, removing any panel created by a previous call first.
    /// </summary>
    public void CreateRibbon()
    {
        RemovePanelsEvent.Raise();
        CreatePanelsEvent.Raise();
    }

    [ExternalEvent(AllowDirectInvocation = true)]
    private void CreatePanels(UIApplication uiApplication)
    {
        var application = uiApplication.AsControlledApplication();
        var addinsPanel = application.CreatePanel("Revit Lookup");
        var pullButton = addinsPanel.AddPullDownButton("RevitLookupButton", "RevitLookup");
        pullButton.SetImage("/RevitLookup;component/Resources/Images/RibbonIcon16.png");
        pullButton.SetLargeImage("/RevitLookup;component/Resources/Images/RibbonIcon32.png");

        pullButton.AddPushButton<ShowDashboardCommand>("Dashboard").SetAvailabilityController<CommandAlwaysAvailableController>();

        if (!settingsService.ApplicationSettings.UseModifyTab)
        {
            pullButton.AddPushButton<DecomposeSelectionCommand>("Snoop Selection").TryAddShortcuts("Fn12");
        }

        pullButton.AddPushButton<DecomposeViewCommand>("Snoop Active view");
        pullButton.AddPushButton<DecomposeDocumentCommand>("Snoop Document");
        pullButton.AddPushButton<DecomposeDatabaseCommand>("Snoop Database");
        pullButton.AddPushButton<DecomposeFaceCommand>("Snoop Face");
        pullButton.AddPushButton<DecomposeEdgeCommand>("Snoop Edge");
        pullButton.AddPushButton<DecomposePointCommand>("Snoop Point");
        pullButton.AddPushButton<DecomposeSubElementCommand>("Snoop Sub-element");
        pullButton.AddPushButton<DecomposeLinkedElementCommand>("Snoop Linked element");
        pullButton.AddPushButton<SearchElementsCommand>("Search Elements");
        pullButton.AddPushButton<ShowEventMonitorCommand>("Event monitor").SetAvailabilityController<CommandAlwaysAvailableController>();

        if (settingsService.ApplicationSettings.UseModifyTab)
        {
            var modifyPanel = application.CreatePanel("Revit Lookup", "Modify");
            modifyPanel.AddPushButton<DecomposeSelectionCommand>("\u00a0Snoop\u00a0\nSelection")
                .AddShortcuts("SS")
                .SetImage("/RevitLookup;component/Resources/Images/RibbonIcon16.png")
                .SetLargeImage("/RevitLookup;component/Resources/Images/RibbonIcon32.png");

            _createdPanels.Add(modifyPanel);
        }

        _createdPanels.Add(addinsPanel);
    }

    [ExternalEvent(AllowDirectInvocation = true)]
    private void RemovePanels()
    {
        if (_createdPanels.Count == 0)
        {
            return;
        }

        foreach (var ribbonPanel in _createdPanels)
        {
            ribbonPanel.RemovePanel();
        }

        _createdPanels.Clear();
    }
}
