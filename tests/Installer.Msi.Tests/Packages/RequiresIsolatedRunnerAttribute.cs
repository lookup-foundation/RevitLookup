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
///     Specifies that a test runs only on a runner of GitHub Actions, because it changes the installed products of the computer.
/// </summary>
internal sealed class RequiresIsolatedRunnerAttribute() : SkipAttribute("The test installs packages on the computer. It runs only in the workflow.")
{
    /// <inheritdoc />
    public override Task<bool> ShouldSkip(TestRegisteredContext context)
    {
        return Task.FromResult(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true");
    }
}
