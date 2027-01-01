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

namespace RevitLookup.Backend.Modules;

/// <summary>
///     Represents the assemblies of this Revit.
/// </summary>
/// <remarks>The thread that receives a request reads the assemblies, therefore an open dialog of Revit doesn't delay it.</remarks>
internal sealed class ModuleService : IModules
{
    /// <inheritdoc />
    public Task<GetModulesResult> GetAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetModulesResult
        {
            Modules = [..AppDomain.CurrentDomain.GetAssemblies().Select(static assembly => assembly.ToContract())]
        });
    }
}
