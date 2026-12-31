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

using System.Collections;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.ExternalService;
using Autodesk.Revit.UI;
using Autodesk.Windows;
using RevitLookup.Backend.Inspection.EntryPoints;
using RibbonItem = Autodesk.Windows.RibbonItem;
using RibbonPanel = Autodesk.Windows.RibbonPanel;

namespace RevitLookup.Inspection.EntryPoints;

/// <summary>
///     Represents the objects of the application and the registered objects of this Revit.
/// </summary>
/// <param name="revit">The running Revit.</param>
internal sealed class RevitRegistries(RunningRevit revit) : IRevitRegistries
{
    /// <inheritdoc />
    public object Revit => revit;

    /// <inheritdoc />
    public object Application => revit.Application;

    /// <inheritdoc />
    public object UIApplication => revit.UIApplication;

    /// <inheritdoc />
    public object UIControlledApplication => revit.UIControlledApplication;

    /// <inheritdoc />
    public object Ribbon => typeof(ComponentManager);

    /// <inheritdoc />
    public IEnumerable Commands => revit.Commands;

    /// <inheritdoc />
    public object PerformanceAdviser => revit.PerformanceAdviser;

    /// <inheritdoc />
    public IEnumerable Rules => revit.PerformanceAdviser.GetAllRuleIds();

    /// <inheritdoc />
    public IEnumerable Updaters => revit.Updaters;

    /// <inheritdoc />
    public IEnumerable Schemas => revit.Schemas;

    /// <inheritdoc />
    public IEnumerable ExternalServices => revit.ExternalServices;

    /// <inheritdoc />
    public string? GetName(object registeredObject)
    {
        return registeredObject switch
        {
            RibbonTab tab => tab.Title,
            RibbonPanel panel => panel.Source?.AutomationName,
            RibbonItem item => item.TextOverride,
            PerformanceAdviserRuleId ruleId => revit.PerformanceAdviser.GetRuleName(ruleId),
            UpdaterInfo updater => updater.UpdaterName,
            Schema schema => schema.SchemaName,
            ExternalService service => service.Name,
            _ => null
        };
    }

    /// <inheritdoc />
    public string GetKey(object registeredObject)
    {
        return registeredObject is Schema schema ? schema.GUID.ToString() : PostableCommands.FindName((RevitCommandId)registeredObject)!;
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return value switch
        {
            Type type => type == typeof(ComponentManager),
            RunningRevit or Autodesk.Revit.ApplicationServices.Application or ControlledApplication or Autodesk.Revit.UI.UIApplication or Autodesk.Revit.UI.UIControlledApplication => true,
            RibbonTab or RibbonPanel or RibbonItem or Autodesk.Revit.UI.RibbonPanel or Autodesk.Revit.UI.RibbonItem => true,
            RevitCommandId or Autodesk.Revit.DB.PerformanceAdviser or PerformanceAdviserRuleId or UpdaterInfo or Schema or ExternalService => true,
            IEnumerable<RibbonTab> or IEnumerable<RibbonPanel> or IEnumerable<RibbonItem> or IEnumerable<Autodesk.Revit.UI.RibbonPanel> or IEnumerable<Autodesk.Revit.UI.RibbonItem> => true,
            IEnumerable<RevitCommandId> or IEnumerable<PerformanceAdviserRuleId> or IEnumerable<UpdaterInfo> or IEnumerable<Schema> or IEnumerable<ExternalService> => true,
            _ => false
        };
    }
}
