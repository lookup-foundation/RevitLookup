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

using RevitLookup.Backend.Inspection.Actions;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tools;
using RevitLookup.Contracts.Identifiers;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;
using RevitLookup.Playground.Revit.Model.Modules;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Tools;

/// <summary>
///     Represents the modules and the files with the settings of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="objects">The open objects.</param>
/// <param name="actions">The commands of the objects.</param>
/// <param name="identifiers">The identifiers of the Revit API.</param>
/// <param name="folders">The folders with the settings.</param>
/// <param name="productVersion">The installed version of RevitLookup.</param>
/// <remarks>The class of the add-in, <see cref="RevitTools{TDocument}" />, reads the identifiers and runs the commands.</remarks>
internal sealed class EmulatedTools(EmulatedRevit revit, OpenObjects<Document> objects, ObjectActions<Document> actions, IRevitIdentifiers<Document> identifiers, RevitFolders folders, string productVersion) : ITools
{
    private RevitTools<Document> Tools => field ??= new RevitTools<Document>(objects, actions, identifiers, folders.GetConfiguration());

    /// <inheritdoc />
    public Task<GetModulesResult> GetModulesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetModulesResult { Modules = RevitModules.Create(revit.Session.RevitVersion, productVersion) });
    }

    /// <inheritdoc />
    public Task<GetIdentifiersResult> GetIdentifiersAsync(CancellationToken cancellationToken)
    {
        return Tools.GetIdentifiersAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<IdentifierClass> ReadIdentifiersAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken)
    {
        return Tools.ReadIdentifiersAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return Tools.GetConfigurationAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        return Tools.RunActionAsync(request, cancellationToken);
    }
}
