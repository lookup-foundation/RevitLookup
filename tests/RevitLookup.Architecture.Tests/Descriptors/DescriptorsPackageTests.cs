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
using Sourcy.DotNet;

namespace RevitLookup.Architecture.Tests.Descriptors;

/// <summary>
///     Tests the NuGet package of the descriptors with the sample add-in.
/// </summary>
internal sealed class DescriptorsPackageTests
{
    /// <summary>
    ///     The environment variable that contains the path to the folder with the packages.
    /// </summary>
    /// <remarks>The build pipeline sets the variable with the same name after it creates the packages.</remarks>
    private const string PackagesVariable = "REVITLOOKUP_TEST_PACKAGES";

    private static readonly DirectoryInfo SampleDirectory = Projects.RevitLookup_Descriptors_Sample.Directory!;

    [Test]
    public async Task Readme_CSharpExamples_AreCodeOfSample(CancellationToken cancellationToken)
    {
        // Arrange
        var readmePath = Path.Combine(Projects.RevitLookup_Descriptors.DirectoryName!, "README.md");
        var sources = await Task.WhenAll(SampleDirectory.EnumerateFiles("*.cs").Select(file => File.ReadAllLinesAsync(file.FullName, cancellationToken)));
        var sampleCode = sources.Select(RemoveIndentation).ToArray();

        // Act
        var examples = ReadExamples(await File.ReadAllLinesAsync(readmePath, cancellationToken));

        // Assert
        await Assert.That(examples).IsNotEmpty();
        await Assert.That(examples.Where(example => !sampleCode.Any(code => code.Contains(example, StringComparison.Ordinal)))).IsEmpty();
    }

    [Test]
    [NotInParallel(nameof(Sample_CreatedPackage_CompilesAddin))]
    [Arguments(2021, "RevitLookup.Descriptors.Sample.dll")]
    [Arguments(2027, "LookupEngine.Abstractions.dll, LookupEngine.dll, RevitLookup.Descriptors.dll, RevitLookup.Descriptors.Sample.dll")]
    public async Task Sample_CreatedPackage_CompilesAddin(int revitVersion, string expectedLibraries, CancellationToken cancellationToken)
    {
        Skip.When(string.IsNullOrEmpty(Environment.GetEnvironmentVariable(PackagesVariable)), $"The variable {PackagesVariable} isn't set. The 'pack' stage of the build pipeline sets it.");

        // Arrange
        var configuration = $"Release.R{revitVersion - 2000}";
        var publishDirectory = new DirectoryInfo(Path.Combine(SampleDirectory.FullName, "bin", configuration, "publish"));
        if (publishDirectory.Exists)
        {
            publishDirectory.Delete(recursive: true);
        }

        // Act
        var restoreDirectory = Directory.CreateTempSubdirectory("RevitLookup.Descriptors");
        string output;
        int exitCode;
        try
        {
            (exitCode, output) = await BuildSampleAsync(configuration, restoreDirectory.FullName, cancellationToken);
        }
        finally
        {
            restoreDirectory.Delete(recursive: true);
        }

        // Assert
        await Assert.That(exitCode).IsEqualTo(0).Because(output);
        await Assert.That(publishDirectory.EnumerateFiles("*.dll", SearchOption.AllDirectories).Select(static file => file.Name).Order(StringComparer.Ordinal)).IsEquivalentTo(expectedLibraries.Split(", ")).Because("the sample merges its libraries for the versions of Revit that don't isolate an add-in");
    }

    /// <summary>
    ///     Publishes the sample with the created package.
    /// </summary>
    /// <remarks>NuGet never replaces a restored package of the same version. The build therefore restores the created package to an empty folder and reads every other package from the folder of the user.</remarks>
    private static async Task<(int ExitCode, string Output)> BuildSampleAsync(string configuration, string restorePath, CancellationToken cancellationToken)
    {
        var userPackagesPath = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = SampleDirectory.FullName,
            RedirectStandardOutput = true,
            ArgumentList =
            {
                "build",
                "--configuration", configuration,
                "--disable-build-servers",
                "-property:PublishAddin=true",
                $"-property:RestorePackagesPath={restorePath}",
                $"-property:RestoreFallbackFolders={userPackagesPath}"
            }
        };

        using var process = Process.Start(startInfo)!;
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        return (process.ExitCode, output);
    }

    /// <summary>
    ///     Reads the C# code blocks of a Markdown file.
    /// </summary>
    private static List<string> ReadExamples(string[] lines)
    {
        var examples = new List<string>();
        for (var start = Array.IndexOf(lines, "```csharp"); start >= 0; start = Array.IndexOf(lines, "```csharp", start + 1))
        {
            examples.Add(RemoveIndentation(lines.Skip(start + 1).TakeWhile(static line => line != "```")));
        }

        return examples;
    }

    private static string RemoveIndentation(IEnumerable<string> lines)
    {
        return string.Join('\n', lines.Select(static line => line.Trim()));
    }
}
