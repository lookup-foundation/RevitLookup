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

using Nice3point.Revit.Extensions.UI;
using Nice3point.TUnit.Revit;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Search;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Threading;
using RevitLookup.Backend.Tools;
using RevitLookup.Backend.Tree;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Inspection;
using RevitLookup.Inspection.Elements;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Inspection.Identifiers;
using RevitLookup.Inspection.Values;
using RevitLookup.Selection;
using RevitLookup.Sessions;
using RevitLookup.Threading;
using RevitLookup.Tools;

namespace RevitLookup.Descriptors.Tests;

/// <summary>
///     Represents a test of the contracts with a project in the window of Revit.
/// </summary>
internal abstract class ContractsTest : RevitApiUiTest
{
    private readonly string _documentPath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.rvt");

    private RevitQueue _queue = null!;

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
    protected RevitInspection<Document> Inspection { get; private set; } = null!;

    /// <summary>
    ///     Gets the search of the client.
    /// </summary>
    protected RevitSearch<Document> Search { get; private set; } = null!;

    /// <summary>
    ///     Gets the selection of the client.
    /// </summary>
    protected RevitSelection<Document> Selection { get; private set; } = null!;

    /// <summary>
    ///     Gets the selection in the window of Revit.
    /// </summary>
    protected WindowSelection WindowSelection { get; private set; } = null!;

    /// <summary>
    ///     Gets the identifiers, the files with the settings, and the commands of the objects of the client.
    /// </summary>
    protected RevitTools<Document> Tools { get; private set; } = null!;

    /// <summary>
    ///     Gets the tree of the client.
    /// </summary>
    protected RevitTree<Document> Tree { get; private set; } = null!;

    [Before(Test)]
    public void OpenProject()
    {
        SaveProject();

        var application = UiApplication.AsControlledApplication();
        var revitThread = new RevitThread(UiApplication.MainWindowHandle);
        _queue = new RevitQueue(revitThread, TimeProvider.System);

        var units = new RevitUnits();
        var session = new RevitSession(application, _queue, units);
        var entryPoints = new RevitEntryPoints(new RunningRevit(application));
        var identifiers = new RevitIdentifiers();
        var model = new RevitModel(session, entryPoints, identifiers, units);
        var elements = new RevitElements(application.ControlledApplication, session);
        WindowSelection = new WindowSelection(application, revitThread, model);
        var objects = new OpenObjects<Document>(_queue, model, WindowSelection);

        Tree = new RevitTree<Document>(objects, elements, entryPoints);
        Inspection = new RevitInspection<Document>(objects, TimeProvider.System);
        Search = new RevitSearch<Document>(objects, elements);
        Selection = new RevitSelection<Document>(objects, WindowSelection);
        Tools = new RevitTools<Document>(objects, model, identifiers, application.ControlledApplication.FindConfiguration());

        Document = UiApplication.OpenAndActivateDocument(_documentPath).Document;
    }

    [After(Test)]
    public void ReleaseContracts()
    {
        Selection.Dispose();
        Tree.Dispose();
        Inspection.Dispose();
        _queue.Dispose();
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
