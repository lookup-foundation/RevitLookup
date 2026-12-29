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

using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.ExternalService;
using Autodesk.Revit.UI;
using Autodesk.Windows;
using RibbonItem = Autodesk.Windows.RibbonItem;
using RibbonPanel = Autodesk.Windows.RibbonPanel;

namespace RevitLookup.Inspection.EntryPoints;

/// <summary>
///     Provides the classes whose objects belong to the application and to no document.
/// </summary>
internal static class ApplicationObjects
{
    /// <summary>
    ///     Checks whether an object belongs to the application.
    /// </summary>
    /// <param name="value">The object, or a collection with the objects of one class.</param>
    /// <returns><see langword="true" /> if the object belongs to the application; otherwise, <see langword="false" />.</returns>
    public static bool Contains(object value)
    {
        return value switch
        {
            Type type => type == typeof(ComponentManager),
            RunningRevit or Application or ControlledApplication or UIApplication or UIControlledApplication => true,
            RibbonTab or RibbonPanel or RibbonItem or Autodesk.Revit.UI.RibbonPanel or Autodesk.Revit.UI.RibbonItem => true,
            RevitCommandId or PerformanceAdviser or PerformanceAdviserRuleId or UpdaterInfo or Schema or ExternalService => true,
            IEnumerable<RibbonTab> or IEnumerable<RibbonPanel> or IEnumerable<RibbonItem> or IEnumerable<Autodesk.Revit.UI.RibbonPanel> or IEnumerable<Autodesk.Revit.UI.RibbonItem> => true,
            IEnumerable<RevitCommandId> or IEnumerable<PerformanceAdviserRuleId> or IEnumerable<UpdaterInfo> or IEnumerable<Schema> or IEnumerable<ExternalService> => true,
            _ => false
        };
    }
}
