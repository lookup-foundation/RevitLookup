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
using Nice3point.TUnit.Revit;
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
    private WindowProject _project = null!;

    /// <summary>
    ///     Gets the active document, which contains one level and one wall with a length of 10 feet.
    /// </summary>
    protected Document Document => _project.Document;

    /// <summary>
    ///     Gets the wall of the document.
    /// </summary>
    protected Wall Wall => _project.Wall;

    /// <summary>
    ///     Gets the inspection of the client.
    /// </summary>
    protected IInspection Inspection => _project.Services.GetRequiredService<IInspection>();

    /// <summary>
    ///     Gets the search of the client.
    /// </summary>
    protected ISearch Search => _project.Services.GetRequiredService<ISearch>();

    /// <summary>
    ///     Gets the selection of the client.
    /// </summary>
    protected ISelection Selection => _project.Services.GetRequiredService<ISelection>();

    /// <summary>
    ///     Gets the identifiers, the files with the settings, and the commands of the objects of the client.
    /// </summary>
    protected ITools Tools => _project.Services.GetRequiredService<ITools>();

    /// <summary>
    ///     Gets the tree of the client.
    /// </summary>
    protected ITree Tree => _project.Services.GetRequiredService<ITree>();

    [Before(Test)]
    public void OpenProject()
    {
        _project = new WindowProject(UiApplication);
    }

    [After(Test)]
    public void ReleaseProject()
    {
        _project.Dispose();
    }

    /// <summary>
    ///     Links another project with the same content.
    /// </summary>
    protected RevitLinkInstance CreateLink()
    {
        return _project.CreateLink();
    }

    /// <summary>
    ///     Opens the object at a path.
    /// </summary>
    protected Task<InspectedObject> OpenAsync(string path, CancellationToken cancellationToken)
    {
        return Task.Run(() => Inspection.OpenAsync(new OpenObjectRequest { Path = path }, cancellationToken), cancellationToken);
    }
}
