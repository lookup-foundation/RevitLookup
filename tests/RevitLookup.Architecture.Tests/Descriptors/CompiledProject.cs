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

using System.Reflection;
using Sourcy.DotNet;

namespace RevitLookup.Architecture.Tests.Descriptors;

/// <summary>
///     Represents a project of the <c>source</c> folder that is compiled for one version of Revit.
/// </summary>
/// <param name="AssemblyPath">The path to the assembly of the project.</param>
/// <param name="ReferencePaths">The paths to the assemblies that the compiler received.</param>
internal sealed record CompiledProject(string AssemblyPath, string[] ReferencePaths)
{
    /// <summary>
    ///     The build configuration of the tests, for example, <c>Release</c>.
    /// </summary>
    private static readonly string BuildConfiguration = typeof(CompiledProject).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;

    /// <summary>
    ///     Finds the versions of Revit for which the solution is compiled in the configuration of the tests.
    /// </summary>
    /// <returns>The years of the versions, for example, 2027.</returns>
    /// <exception cref="InvalidOperationException">The solution isn't compiled in this configuration.</exception>
    public static int[] FindRevitVersions()
    {
        var versions = GetOutputDirectory("RevitLookup.Descriptors")
            .EnumerateDirectories($"{BuildConfiguration}.R*")
            .Where(static directory => directory.EnumerateFiles("*.references.txt").Any())
            .Select(static directory => 2000 + int.Parse(directory.Name.Split(".R")[1]))
            .ToArray();

        if (versions.Length == 0)
        {
            throw new InvalidOperationException($"Cannot find a compiled version of RevitLookup.Descriptors. Build the solution in the {BuildConfiguration} configuration before the tests.");
        }

        return versions;
    }

    /// <summary>
    ///     Reads the output of a project.
    /// </summary>
    /// <param name="name">The name of the project.</param>
    /// <param name="revitVersion">The year of the version of Revit, for example, 2027.</param>
    public static CompiledProject Read(string name, int revitVersion)
    {
        var directory = Path.Combine(GetOutputDirectory(name).FullName, $"{BuildConfiguration}.R{revitVersion - 2000}");
        return new CompiledProject(Path.Combine(directory, $"{name}.dll"), File.ReadAllLines(Path.Combine(directory, $"{name}.references.txt")));
    }

    private static DirectoryInfo GetOutputDirectory(string name)
    {
        return new DirectoryInfo(Path.Combine(Solutions.RevitLookup.DirectoryName!, "source", name, "obj"));
    }
}
