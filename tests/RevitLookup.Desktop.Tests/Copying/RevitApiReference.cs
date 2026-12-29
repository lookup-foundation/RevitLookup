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
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RevitLookup.Desktop.Tests.Copying;

/// <summary>
///     Represents the reference assemblies and the documentation of the Revit API of one version.
/// </summary>
/// <param name="revitVersion">The year in the name of the version.</param>
internal sealed class RevitApiReference(int revitVersion)
{
    /// <summary>
    ///     The namespaces that the .NET SDK and the template of an add-in import.
    /// </summary>
    private const string Usings = """
                                  using System;
                                  using System.Collections.Generic;
                                  using System.IO;
                                  using System.Linq;
                                  using System.Net.Http;
                                  using System.Threading;
                                  using System.Threading.Tasks;
                                  using Autodesk.Revit.DB;
                                  using Autodesk.Revit.UI;
                                  """;

    /// <summary>
    ///     Gets the paths of the files with the documentation.
    /// </summary>
    public IEnumerable<string> DocumentationPaths => RevitPackages.SelectMany(package => FindFiles(package, "*.xml"));

    private CSharpCompilation References => field ??= CSharpCompilation.Create("Expressions", references: AssemblyPaths.Select(path => MetadataReference.CreateFromFile(path)), options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    // Revit 2021-2024 run on .NET Framework 4.8, Revit 2025 and 2026 on .NET 8, and Revit 2027 on .NET 10
    private IEnumerable<string> AssemblyPaths => (revitVersion switch
    {
        <= 2024 => FindFiles("microsoft.netframework.referenceassemblies.net48", "*.dll").Where(path => !Path.GetFileName(path).StartsWith("System.EnterpriseServices.", StringComparison.Ordinal)),
        <= 2026 => FindPlatformFiles("8."),
        _ => FindPlatformFiles("10.")
    }).Concat(RevitPackages.SelectMany(package => FindFiles(package, "*.dll")));

    private IEnumerable<string> RevitPackages => new[] { "revitapi", "revitapiui", "adwindows" }.Select(name => $"nice3point.revit.api.{name}/{ReadMetadata("RevitApi").Split(';').Single(version => version.StartsWith($"{revitVersion}.", StringComparison.Ordinal))}");

    /// <summary>
    ///     Compiles expressions as the code of an add-in.
    /// </summary>
    /// <param name="expressions">The expressions. A method without a result is also an expression.</param>
    /// <returns>The errors and the warnings with the expressions that caused them. The list excludes the warnings about the members that Autodesk marked as obsolete.</returns>
    public IReadOnlyList<string> Compile(IReadOnlyList<string> expressions)
    {
        var source = $$"""
                       {{Usings}}

                       internal static class Expressions
                       {
                           private static void Use<T>(Func<T> expression) { }
                           private static void Use(Action expression) { }

                           public static void Run(Document doc, Autodesk.Revit.ApplicationServices.Application app, UIApplication uiapp)
                           {
                       {{string.Join('\n', expressions.Select((expression, index) => $"#line {index + 1}\nUse(() => {expression});"))}}
                           }
                       }
                       """;

        return References.AddSyntaxTrees(CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest)))
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning && (diagnostic.Id is not "CS0618" || diagnostic.GetMessage().Contains("ElementId.ElementId(", StringComparison.Ordinal)))
            .Select(diagnostic => $"{expressions[diagnostic.Location.GetMappedLineSpan().StartLinePosition.Line]} -> {diagnostic.Id} {diagnostic.GetMessage()}")
            .ToArray();
    }

    /// <summary>
    ///     Determines whether the version of the API contains a member.
    /// </summary>
    /// <param name="typeName">The full name of the declaring type.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns><see langword="true" /> if the type declares a member with this name; otherwise, <see langword="false" />.</returns>
    public bool HasMember(string typeName, string memberName)
    {
        return References.GetTypeByMetadataName(typeName.Split('[')[0]) is { } type && type.GetMembers().Any(member => member.Name == memberName || member.Name == $"get_{memberName}");
    }

    private static IEnumerable<string> FindPlatformFiles(string version)
    {
        return new[] { "microsoft.netcore.app.ref", "microsoft.windowsdesktop.app.ref" }
            .Select(name => Directory.EnumerateDirectories(Path.Combine(ReadMetadata("NuGetPackageRoot"), name), $"{version}*").Max()!)
            .SelectMany(path => Directory.EnumerateFiles(Path.Combine(path, "ref"), "*.dll", SearchOption.AllDirectories));
    }

    private static IEnumerable<string> FindFiles(string package, string pattern)
    {
        return Directory.EnumerateFiles(Path.Combine(ReadMetadata("NuGetPackageRoot"), package), pattern, SearchOption.AllDirectories);
    }

    private static string ReadMetadata(string key)
    {
        return typeof(RevitApiReference).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(metadata => metadata.Key == key).Value!;
    }
}
