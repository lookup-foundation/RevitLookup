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

using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.ExternalService;
using Autodesk.Revit.UI;
using Autodesk.Windows;
using RevitLookup.Playground.Revit.Model.Registries;
using RevitLookup.Playground.Revit.Model.Sessions;
using Application = Autodesk.Revit.ApplicationServices.Application;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Represents the emulated Revit with the objects that exist without a document.
/// </summary>
/// <param name="session">The session of the emulated Revit.</param>
[UsedImplicitly(ImplicitUseTargetFlags.Members)]
internal sealed class RunningRevit(SampleSession session)
{
    public string Version => Application.VersionNumber;
    public Document? ActiveDocument => session.ActiveDocument?.Object;
    public Application Application => session.Application;
    public UIApplication UIApplication => session.UiApplication;
    public UIControlledApplication UIControlledApplication { get; } = new();
    public IReadOnlyList<RibbonTab> Ribbon => ComponentManager.Ribbon.Tabs;
    public IReadOnlyList<RevitCommandId> Commands { get; } = [..Enum.GetValues<PostableCommand>().Select(static command => new RevitCommandId(command))];
    public PerformanceAdviser PerformanceAdviser { get; } = PerformanceAdviser.GetPerformanceAdviser();
    public IReadOnlyList<UpdaterInfo> Updaters { get; } = [..SampleRegistries.Updaters.Select(static updater => new UpdaterInfo(updater))];
    public IReadOnlyList<Schema> Schemas { get; } = [..SampleRegistries.Schemas.Select(static schema => new Schema(schema))];
    public IReadOnlyList<ExternalService> ExternalServices { get; } = [..SampleRegistries.Services.Select(static service => new ExternalService(service))];

    /// <inheritdoc />
    public override string ToString()
    {
        return Application.VersionName;
    }
}
