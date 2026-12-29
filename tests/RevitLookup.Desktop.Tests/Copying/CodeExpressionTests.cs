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

using RevitLookup.Desktop.Copying;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Copying;

[TestExecutor<SeparateThreadTestExecutor>]
internal sealed class CodeExpressionTests
{
    private const int LastRevitVersion = 2027;

    /// <summary>
    ///     The namespace of the samples that only the emulated Revit contains.
    /// </summary>
    private const string SampleNamespace = "Autodesk.RevitSamples.";

    /// <summary>
    ///     The errors of an unknown <see href="https://learn.microsoft.com/dotnet/csharp/language-reference/compiler-messages/cs1061">instance</see> and <see href="https://learn.microsoft.com/dotnet/csharp/misc/cs0117">static</see> member.
    /// </summary>
    private static readonly string[] UnknownMemberErrors = ["-> CS1061 ", "-> CS0117 "];

    [Test]
    [Arguments(2021)]
    [Arguments(2022)]
    [Arguments(2023)]
    [Arguments(2024)]
    [Arguments(2025)]
    [Arguments(2026)]
    [Arguments(LastRevitVersion)]
    public async Task Text_ValuesOfEmulatedModel_CompileInAddin(int revitVersion, CancellationToken cancellationToken)
    {
        // Arrange
        using var walk = await ModelWalk.StartAsync(cancellationToken, revitVersion);
        var expressions = new HashSet<string>();

        // Act
        await walk.VisitAsync(async rows => expressions.UnionWith(await walk.CopyAsync(CopyFormat.Code, rows)), cancellationToken);
        expressions.RemoveWhere(static expression => expression.Contains(SampleNamespace)); // Revit has no such classes

        // Assert
        // The sample classes have the members of the last version, and the previous ones lack some of them
        var errors = new RevitApiReference(revitVersion).Compile([..expressions]).Where(error => revitVersion is LastRevitVersion || !UnknownMemberErrors.Any(error.Contains));

        using (Assert.Multiple())
        {
            await Assert.That(expressions.Count).IsGreaterThan(1300);
            await Assert.That(errors).IsEmpty();
        }
    }
}
