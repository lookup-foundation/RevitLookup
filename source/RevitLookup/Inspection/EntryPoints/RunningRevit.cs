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

namespace RevitLookup.Inspection.EntryPoints;

/// <summary>
///     Represents the running Revit with the objects that its API starts from.
/// </summary>
/// <param name="controlledApplication">The application that the add-in received when Revit started.</param>
/// <remarks>The window shows the members of the class to a person.</remarks>
[UsedImplicitly(ImplicitUseTargetFlags.Members)]
internal sealed class RevitSession(UIControlledApplication controlledApplication)
{
    /// <summary>
    ///     Gets the year of Revit.
    /// </summary>
    public string Version => Application.VersionNumber;

    /// <summary>
    ///     Gets the number of the build.
    /// </summary>
    public string Build => Application.VersionBuild;

    /// <summary>
    ///     Gets the language of the interface.
    /// </summary>
    public LanguageType Language => Application.Language;

    /// <summary>
    ///     Gets the name of the user from the options of Revit.
    /// </summary>
    public string User => Application.Username;

    /// <summary>
    ///     Gets the active document, or <see langword="null" /> if no document is open.
    /// </summary>
    public Document? ActiveDocument => RevitContext.ActiveDocument;

    /// <summary>
    ///     Gets the active view, or <see langword="null" /> if no document is open.
    /// </summary>
    public View? ActiveView => ActiveDocument?.ActiveView;

    /// <summary>
    ///     Gets the application without its interface.
    /// </summary>
    public Autodesk.Revit.ApplicationServices.Application Application => RevitApiContext.Application;

    /// <summary>
    ///     Gets the application with its interface.
    /// </summary>
    public UIApplication UIApplication => RevitContext.UiApplication;

    /// <summary>
    ///     Gets the application that an add-in receives when Revit starts.
    /// </summary>
    public UIControlledApplication UIControlledApplication => controlledApplication;

    /// <summary>
    ///     Gets the tabs of the ribbon.
    /// </summary>
    public IReadOnlyList<RibbonTab> Ribbon => RibbonContent.Tabs;

    /// <summary>
    ///     Gets the commands that an add-in can start.
    /// </summary>
    public IReadOnlyList<RevitCommandId> Commands => PostableCommands.CommandIds;

    /// <summary>
    ///     Gets the rules that check the performance of a model.
    /// </summary>
    public PerformanceAdviser PerformanceAdviser => PerformanceAdviser.GetPerformanceAdviser();

    /// <summary>
    ///     Gets the updaters that the add-ins registered.
    /// </summary>
    public IList<UpdaterInfo> Updaters => UpdaterRegistry.GetRegisteredUpdaterInfos();

    /// <summary>
    ///     Gets the schemas of the extensible storage.
    /// </summary>
    public IList<Schema> Schemas => Schema.ListSchemas();

    /// <summary>
    ///     Gets the services that an add-in can extend.
    /// </summary>
    public IList<ExternalService> ExternalServices => ExternalServiceRegistry.GetServices();

    /// <inheritdoc />
    public override string ToString()
    {
        return Application.VersionName;
    }
}
