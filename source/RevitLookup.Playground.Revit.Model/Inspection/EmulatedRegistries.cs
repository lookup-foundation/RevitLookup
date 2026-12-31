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
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.ExternalService;
using Autodesk.Revit.UI;
using Autodesk.Windows;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Finds the objects of the emulated Revit that belong to no document.
/// </summary>
/// <param name="session">The session of the emulated Revit.</param>
internal sealed class EmulatedRegistries(SampleSession session) : IRevitRegistries
{
    private readonly RunningRevit _revit = new(session);

    /// <inheritdoc />
    public object Revit => _revit;

    /// <inheritdoc />
    public object Application => _revit.Application;

    /// <inheritdoc />
    public object UIApplication => _revit.UIApplication;

    /// <inheritdoc />
    public object UIControlledApplication => _revit.UIControlledApplication;

    /// <inheritdoc />
    public object Ribbon => typeof(ComponentManager);

    /// <inheritdoc />
    public IEnumerable Commands => _revit.Commands;

    /// <inheritdoc />
    public object PerformanceAdviser => _revit.PerformanceAdviser;

    /// <inheritdoc />
    public IEnumerable Rules => _revit.PerformanceAdviser.GetAllRuleIds();

    /// <inheritdoc />
    public IEnumerable Updaters => _revit.Updaters;

    /// <inheritdoc />
    public IEnumerable Schemas => _revit.Schemas;

    /// <inheritdoc />
    public IEnumerable ExternalServices => _revit.ExternalServices;

    /// <inheritdoc />
    public string? GetName(object registeredObject)
    {
        return registeredObject switch
        {
            RibbonTab tab => tab.Title,
            RibbonPanel panel => panel.Source.Title,
            RibbonButton button => button.Text,
            PerformanceAdviserRuleId ruleId => _revit.PerformanceAdviser.GetRuleName(ruleId),
            UpdaterInfo updater => updater.UpdaterName,
            Schema schema => schema.SchemaName,
            ExternalService service => service.Name,
            _ => null
        };
    }

    /// <inheritdoc />
    public string GetKey(object registeredObject)
    {
        return registeredObject is Schema schema ? $"{schema.GUID}" : $"{((RevitCommandId)registeredObject).m_proxy}";
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return value switch
        {
            IEnumerable<object> items => items.FirstOrDefault() is { } item && IsApplicationObject(item),
            Type type => type == typeof(ComponentManager),
            RunningRevit or Autodesk.Revit.ApplicationServices.Application or Autodesk.Revit.UI.UIApplication or Autodesk.Revit.UI.UIControlledApplication => true,
            RibbonTab or RibbonPanel or RibbonButton => true,
            _ => value is RevitCommandId or Autodesk.Revit.DB.PerformanceAdviser or PerformanceAdviserRuleId or UpdaterInfo or Schema or ExternalService
        };
    }
}
