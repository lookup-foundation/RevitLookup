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

using RevitLookup.Cli.Members;
using RevitLookup.Cli.Paths;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Members;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Copying;

[TestExecutor<SeparateThreadTestExecutor>]
internal sealed class MemberJsonTests
{
    [Test]
    public async Task FormatArray_MembersOfEmulatedModel_ReturnsSameTextAsCommandLine(CancellationToken cancellationToken)
    {
        // Arrange
        const string path = "850211";
        using var walk = await ModelWalk.StartAsync(cancellationToken);
        var differences = new List<string>();

        // Act
        await walk.VisitAsync(rows =>
        {
            foreach (var member in rows.OfType<MemberRow>().Select(row => row.Member))
            {
                var text = MemberJson.FormatArray([MemberJson.FormatObject(path, [member])]);
                var expectedText = MemberText.FormatJson([(path, [member])], [PathText.CreateMemberPath(member)]).TrimEnd();

                if (text != expectedText)
                {
                    differences.Add($"{expectedText} -> {text}");
                }
            }

            return Task.CompletedTask;
        }, cancellationToken);

        // Assert
        await Assert.That(differences).IsEmpty();
    }
}
