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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RevitLookup.Backend;

namespace RevitLookup.Descriptors.Tests;

/// <summary>
///     Represents a new project in the window of Revit and the services of the add-in that read it.
/// </summary>
/// <remarks>The project contains one level, a floor plan of this level, and one wall with a length of 10 feet.</remarks>
internal sealed class WindowProject : IDisposable
{
    private readonly UIApplication _application;
    private readonly IServiceScope _connection;
    private readonly IHost _host;

    /// <summary>
    ///     Initializes a new instance of the <see cref="WindowProject" /> class. The project becomes the active document.
    /// </summary>
    /// <param name="application">The application with the window.</param>
    public WindowProject(UIApplication application)
    {
        _application = application;

        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddBackend<Document>();
        builder.Services.AddRevit(application.AsControlledApplication());

        _host = builder.Build();
        _host.Start();
        _connection = _host.Services.CreateScope();
        Document = application.OpenAndActivateDocument(SaveProject()).Document;
    }

    /// <summary>
    ///     Gets the services of one client.
    /// </summary>
    public IServiceProvider Services => _connection.ServiceProvider;

    /// <summary>
    ///     Gets the project.
    /// </summary>
    public Document Document { get; }

    /// <summary>
    ///     Gets the wall of the project.
    /// </summary>
    public Wall Wall => FindWall(Document);

    /// <summary>
    ///     Finds the wall of a project that this class created.
    /// </summary>
    /// <param name="document">The project itself or its link.</param>
    /// <returns>The only wall.</returns>
    public static Wall FindWall(Document document)
    {
        return new FilteredElementCollector(document).OfClass(typeof(Wall)).Cast<Wall>().Single();
    }

    /// <summary>
    ///     Links another project with the same content.
    /// </summary>
    /// <returns>The element that shows the linked project.</returns>
    public RevitLinkInstance CreateLink()
    {
        var path = ModelPathUtils.ConvertUserVisiblePathToModelPath(SaveProject());
        using var transaction = new Transaction(Document, "Link the document");
        transaction.Start();
        var linkType = RevitLinkType.Create(Document, path, new RevitLinkOptions(relative: false));
        var link = RevitLinkInstance.Create(Document, linkType.ElementId);
        transaction.Commit();

        return link;
    }

    /// <summary>
    ///     Closes the project.
    /// </summary>
    /// <remarks>Revit doesn't close the active document, therefore the method opens another one.</remarks>
    public void Close()
    {
        _application.OpenAndActivateDocument(SaveProject());
        Document.Close(saveModified: false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _connection.Dispose();

        _host.StopAsync()
            .GetAwaiter()
            .GetResult();

        _host.Dispose();
    }

    private string SaveProject()
    {
        var path = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.rvt");
        var document = _application.Application.NewProjectDocument(UnitSystem.Metric);

        using (var transaction = new Transaction(document, "Prepare the model"))
        {
            transaction.Start();
            var level = Level.Create(document, elevation: 0);
            var planType = new FilteredElementCollector(document).OfClass(typeof(ViewFamilyType)).Cast<ViewFamilyType>().First(static familyType => familyType.ViewFamily == ViewFamily.FloorPlan);
            StartingViewSettings.GetStartingViewSettings(document).ViewId = ViewPlan.Create(document, planType.Id, level.Id).Id;
            Wall.Create(document, Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0)), level.Id, structural: false);
            transaction.Commit();
        }

        document.SaveAs(path);
        document.Close(saveModified: false);

        return path;
    }
}
