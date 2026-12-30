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

namespace RevitLookup.Architecture.Tests;

internal sealed class ProjectReferenceTests
{
    [Test]
    [Arguments("RevitAPI", "RevitLookup", "RevitLookup.Descriptors")]
    [Arguments("RevitAPIUI", "RevitLookup")]
    [Arguments("AdWindows", "RevitLookup")]
    [Arguments("PresentationCore", "RevitLookup")]
    [Arguments("PresentationFramework", "RevitLookup")]
    public async Task References_RestrictedAssembly_AreInAllowedProjects(string assembly, params string[] allowedProjects)
    {
        var forbiddenProjects = SourceProject.ReadAll()
            .Where(project => project.References.Contains(assembly))
            .Select(project => project.Name)
            .Except(allowedProjects);

        await Assert.That(forbiddenProjects).IsEmpty().Because($"only {string.Join(" and ", allowedProjects)} can reference {assembly}");
    }

    [Test]
    [Arguments("RevitLookup", "RevitLookup.Backend", "RevitLookup.Contracts", "RevitLookup.Descriptors")]
    [Arguments("RevitLookup.Backend", "RevitLookup.Contracts")]
    [Arguments("RevitLookup.Cli", "RevitLookup.Contracts")]
    [Arguments("RevitLookup.Contracts")]
    [Arguments("RevitLookup.Descriptors")]
    [Arguments("RevitLookup.Desktop", "RevitLookup.Contracts")]
    [Arguments("RevitLookup.Launcher")]
    [Arguments("RevitLookup.Playground", "RevitLookup.Contracts")]
    [Arguments("RevitLookup.Playground.Gallery", "RevitLookup.Backend", "RevitLookup.Contracts", "RevitLookup.Desktop", "RevitLookup.Playground.GitHub", "RevitLookup.Playground.Revit")]
    [Arguments("RevitLookup.Playground.GitHub", "RevitLookup.Contracts")]
    [Arguments("RevitLookup.Playground.Revit", "RevitLookup.Backend", "RevitLookup.Contracts", "RevitLookup.Playground.GitHub")]
    public async Task References_SourceProject_MatchDependencies(string project, params string[] dependencies)
    {
        var projects = SourceProject.ReadAll();
        var references = projects.Single(sourceProject => sourceProject.Name == project).References;

        var referencedProjects = projects
            .Select(sourceProject => sourceProject.Name)
            .Where(references.Contains);

        await Assert.That(referencedProjects).IsEquivalentTo(dependencies);
    }
}
