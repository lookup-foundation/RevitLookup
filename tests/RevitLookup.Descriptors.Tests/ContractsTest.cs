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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nice3point.TUnit.Revit;
using RevitLookup.Backend;
using RevitLookup.Backend.Selection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Tools;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Descriptors.Tests;

/// <summary>
///     Represents a test of the contracts with a project in the window of Revit.
/// </summary>
internal abstract class ContractsTest : RevitApiUiTest
{
    private readonly string _documentPath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.rvt");

    private IServiceScope _connection = null!;
    private IHost _host = null!;

    /// <summary>
    ///     Gets the active document, which contains one level and one wall with a length of 10 feet.
    /// </summary>
    protected Document Document { get; private set; } = null!;

    /// <summary>
    ///     Gets the wall of the document.
    /// </summary>
    protected Wall Wall => new FilteredElementCollector(Document).OfClass(typeof(Wall)).Cast<Wall>().Single();

    /// <summary>
    ///     Gets the inspection of the client.
    /// </summary>
    protected IInspection Inspection { get; private set; } = null!;

    /// <summary>
    ///     Gets the search of the client.
    /// </summary>
    protected ISearch Search { get; private set; } = null!;

    /// <summary>
    ///     Gets the selection of the client.
    /// </summary>
    protected ISelection Selection { get; private set; } = null!;

    /// <summary>
    ///     Gets the selection in the window of Revit.
    /// </summary>
    protected IRevitSelection<Document> WindowSelection { get; private set; } = null!;

    /// <summary>
    ///     Gets the identifiers, the files with the settings, and the commands of the objects of the client.
    /// </summary>
    protected ITools Tools { get; private set; } = null!;

    /// <summary>
    ///     Gets the tree of the client.
    /// </summary>
    protected ITree Tree { get; private set; } = null!;

    [Before(Test)]
    public void OpenProject()
    {
        SaveProject();

        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddBackend<Document>();
        builder.Services.AddRevit(UiApplication.AsControlledApplication());

        _host = builder.Build();
        _host.Start();

        _connection = _host.Services.CreateScope();
        WindowSelection = _connection.ServiceProvider.GetRequiredService<IRevitSelection<Document>>();
        Tree = _connection.ServiceProvider.GetRequiredService<ITree>();
        Inspection = _connection.ServiceProvider.GetRequiredService<IInspection>();
        Search = _connection.ServiceProvider.GetRequiredService<ISearch>();
        Selection = _connection.ServiceProvider.GetRequiredService<ISelection>();
        Tools = _connection.ServiceProvider.GetRequiredService<ITools>();

        Document = UiApplication.OpenAndActivateDocument(_documentPath).Document;
    }

    [After(Test)]
    public void ReleaseContracts()
    {
        _connection.Dispose();

        _host.StopAsync()
            .GetAwaiter()
            .GetResult();

        _host.Dispose();
    }

    /// <summary>
    ///     Opens the object at a path.
    /// </summary>
    protected Task<InspectedObject> OpenAsync(string path, CancellationToken cancellationToken)
    {
        return Task.Run(() => Inspection.OpenAsync(new OpenObjectRequest { Path = path }, cancellationToken), cancellationToken);
    }

    private void SaveProject()
    {
        var document = UiApplication.Application.NewProjectDocument(Autodesk.Revit.DB.UnitSystem.Metric);

        using (var transaction = new Transaction(document, "Prepare the model"))
        {
            transaction.Start();
            var level = Level.Create(document, elevation: 0);
            Wall.Create(document, Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0)), level.Id, structural: false);
            transaction.Commit();
        }

        document.SaveAs(_documentPath);
        document.Close(saveModified: false);
    }
}
