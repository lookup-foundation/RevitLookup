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
using System.Text.Json;
using Sourcy.DotNet;

namespace RevitLookup.Architecture.Tests;

/// <summary>
///     Tests the difference between a release and a development build of the contracts.
/// </summary>
/// <remarks>The add-in and every program reference the contracts and receive their packages.</remarks>
internal sealed class BuildEnvironmentTests
{
    [Test]
    [Arguments("Production", false)]
    [Arguments("Development", true)]
    public async Task Contracts_Environment_SelectsConstantAndExporter(string environment, bool hasExporter, CancellationToken cancellationToken)
    {
        // Act
        using var evaluation = await EvaluateContractsAsync(environment, cancellationToken);

        // Assert
        var constants = evaluation.RootElement.GetProperty("Properties").GetProperty("DefineConstants").GetString()!.Split(';');
        var packages = evaluation.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray().Select(static package => package.GetProperty("Identity").GetString()!).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(constants).Contains($"ENVIRONMENT_{environment.ToUpperInvariant()}");
            await Assert.That(packages.Any(static package => package.StartsWith("OpenTelemetry", StringComparison.Ordinal))).IsEqualTo(hasExporter);
        }
    }

    private static async Task<JsonDocument> EvaluateContractsAsync(string environment, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            ArgumentList =
            {
                "msbuild",
                Projects.RevitLookup_Contracts.FullName,
                $"-property:Environment={environment}",
                "-property:TargetFramework=net10.0",
                "-getProperty:DefineConstants",
                "-getItem:PackageReference"
            }
        };

        using var process = Process.Start(startInfo)!;
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        return JsonDocument.Parse(output);
    }
}
