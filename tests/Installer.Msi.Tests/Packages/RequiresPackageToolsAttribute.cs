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

namespace Installer.Msi.Tests.Packages;

/// <summary>
///     Specifies that a test runs only if the build pipeline passes the custom actions and the WiX Toolset to it.
/// </summary>
internal sealed class RequiresPackageToolsAttribute() : SkipAttribute("The creation of a package requires Windows, the WiX Toolset, and the published custom actions. The 'pack' stage of the build pipeline runs this test.")
{
    /// <inheritdoc />
    public override Task<bool> ShouldSkip(TestRegisteredContext context)
    {
        return Task.FromResult(!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable(PackageContent.CustomActionsVariable) is null);
    }
}
