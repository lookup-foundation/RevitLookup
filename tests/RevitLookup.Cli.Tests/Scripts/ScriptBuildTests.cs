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

using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using RevitLookup.Cli.Scripts;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Cli.Tests.Scripts;

internal sealed class ScriptBuildTests
{
    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    [Arguments("2025", "net8.0-windows")]
    [Arguments("2027", "net10.0-windows")]
    public async Task Create_PackagesWithoutVersion_UsesVersionOfRevit(string revitVersion, string targetFramework, CancellationToken cancellationToken)
    {
        // Arrange
        using var script = new ScriptFile("""
                                          #:package Nice3point.Revit.Toolkit
                                          #:package Nice3point.Revit.Api.RevitAPI
                                          #:package Nice3point.Revit.Api.RevitAPIUI
                                          #:property EnableWindowsTargeting=true
                                          using Autodesk.Revit.DB;
                                          using Nice3point.Revit.Toolkit;

                                          var document = RevitContext.ActiveDocument!;
                                          using var transaction = new Transaction(document, "Number the walls");
                                          Console.WriteLine(new System.Windows.Point(1, 2));
                                          """);

        await script.WriteNuGetSettingsAsync(cancellationToken);

        // Act
        using var build = await ScriptBuild.CreateAsync(new FileInfo(script.Path), CreateReferences(revitVersion, targetFramework), cancellationToken);

        // Assert
        await using var stream = File.OpenRead(build.AssemblyPath);
        using var assembly = new PEReader(stream);
        var metadata = assembly.GetMetadataReader();
        var references = metadata.AssemblyReferences.Select(metadata.GetAssemblyReference).ToDictionary(reference => metadata.GetString(reference.Name), static reference => reference.Version.Major);

        using (Assert.Multiple())
        {
            await Assert.That(references["RevitAPI"]).IsEqualTo(int.Parse(revitVersion) - 2000);
            await Assert.That(references["Nice3point.Revit.Toolkit"]).IsEqualTo(int.Parse(revitVersion));
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Create_AssemblyWithOtherName_ReturnsItsPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = new ScriptFile("""
                                          #:property AssemblyName=Walls
                                          Console.WriteLine("Started");
                                          """);

        // Act
        using var build = await ScriptBuild.CreateAsync(new FileInfo(script.Path), CreateReferences("2027", "net11.0"), cancellationToken);

        // Assert
        await Assert.That(Path.GetFileName(build.AssemblyPath)).IsEqualTo("Walls.dll");
        await Assert.That(File.Exists(build.AssemblyPath)).IsTrue();
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Dispose_CompiledScript_DeletesOnlyTemporaryFiles(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = new ScriptFile("""Console.WriteLine("Started");""");
        var build = await ScriptBuild.CreateAsync(new FileInfo(script.Path), CreateReferences("2027", "net11.0"), cancellationToken);

        // Act
        build.Dispose();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(File.Exists(build.AssemblyPath)).IsFalse();
            await Assert.That(Directory.GetFileSystemEntries(Path.GetDirectoryName(script.Path)!)).IsEquivalentTo([script.Path]);
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Create_BuildStartsLongProcess_DoesNotWaitForItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = new ScriptFile("""Console.WriteLine("Started");""");
        var processIdPath = script.GetPath("process.txt");
        var command = OperatingSystem.IsWindows() ? """ "ping", "-n 60 localhost" """ : """ "sleep", "60" """;
        await File.WriteAllTextAsync(script.GetPath("Directory.Build.targets"), $$"""
            <Project>
                <UsingTask TaskName="StartProcess" TaskFactory="RoslynCodeTaskFactory" AssemblyFile="$(MSBuildToolsPath)/Microsoft.Build.Tasks.Core.dll">
                    <Task>
                        <Code Type="Fragment" Language="cs">
                            var startInfo = new System.Diagnostics.ProcessStartInfo({{command}}) { UseShellExecute = false, WorkingDirectory = System.IO.Path.GetTempPath() };
                            System.IO.File.WriteAllText(@"{{processIdPath}}", System.Diagnostics.Process.Start(startInfo).Id.ToString());
                        </Code>
                    </Task>
                </UsingTask>
                <Target Name="StartLongProcess" AfterTargets="Build">
                    <StartProcess/>
                </Target>
            </Project>
            """, cancellationToken);

        // Act
        using var build = await ScriptBuild.CreateAsync(new FileInfo(script.Path), CreateReferences("2027", "net11.0"), cancellationToken);

        // Assert
        using var process = Process.GetProcessById(int.Parse(await File.ReadAllTextAsync(processIdPath, cancellationToken)));
        await Assert.That(process.HasExited).IsFalse();

        process.Kill();
        await process.WaitForExitAsync(cancellationToken);
    }

    private static GetReferencesResult CreateReferences(string revitVersion, string targetFramework)
    {
        return new GetReferencesResult { RevitVersion = revitVersion, TargetFramework = targetFramework, AssemblyPaths = [], DumpSource = string.Empty };
    }
}
