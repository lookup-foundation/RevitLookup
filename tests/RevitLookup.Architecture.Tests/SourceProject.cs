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

namespace RevitLookup.Architecture.Tests;

/// <summary>
///     Represents a project of the <c>source</c> folder and the assemblies that its compiler receives.
/// </summary>
/// <param name="Name">The name of the project file without the extension.</param>
/// <param name="References">The names of the assemblies in every target framework and every Revit version that is compiled.</param>
internal sealed record SourceProject(string Name, HashSet<string> References)
{
    /// <summary>
    ///     Reads every project of the <c>source</c> folder.
    /// </summary>
    /// <returns>The projects with the references of the configuration in which the tests are compiled.</returns>
    /// <exception cref="InvalidOperationException">A project isn't compiled in this configuration.</exception>
    public static SourceProject[] ReadAll()
    {
        return Solutions.RevitLookup.Directory!
            .GetDirectories("source")
            .SelectMany(source => source.EnumerateFiles("*.csproj", SearchOption.AllDirectories))
            .Select(Read)
            .ToArray();
    }

    private static SourceProject Read(FileInfo projectFile)
    {
        var name = Path.GetFileNameWithoutExtension(projectFile.Name);
        var configuration = typeof(SourceProject).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;

        // A project of the add-in has a folder for each Revit version, for example, Release.R27
        var references = projectFile.Directory!
            .GetDirectories("obj")
            .SelectMany(output => output.EnumerateDirectories($"{configuration}*"))
            .SelectMany(output => output.EnumerateFiles($"{name}.references.txt", SearchOption.AllDirectories))
            .SelectMany(file => File.ReadLines(file.FullName))
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .ToHashSet();

        if (references.Count == 0)
        {
            throw new InvalidOperationException($"Cannot read the references of {name}. The project isn't compiled in the {configuration} configuration. Build the solution in this configuration before the tests.");
        }

        return new SourceProject(name, references);
    }
}
