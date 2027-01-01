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

using RevitLookup.Contracts.Modules;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Modules;

/// <summary>
///     Represents the assemblies of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the version.</param>
/// <param name="productVersion">The installed version of RevitLookup.</param>
internal sealed class EmulatedModules(EmulatedRevit revit, string productVersion) : IModules
{
    /// <inheritdoc />
    public Task<GetModulesResult> GetAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetModulesResult { Modules = RevitModules.Create(revit.Session.RevitVersion, productVersion) });
    }
}
