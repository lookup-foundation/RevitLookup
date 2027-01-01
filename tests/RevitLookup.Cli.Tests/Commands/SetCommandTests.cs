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

namespace RevitLookup.Cli.Tests.Commands;

internal sealed class SetCommandTests
{
    [Test]
    public async Task Set_SeveralElementsAndParameters_WritesOneTransaction(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var transactionCount = 0;
        revit.Addin.Revit.TransactionCommitted += (_, _) => transactionCount++;

        // Act
        var result = await registry.RunAsync(["set", "875267", "875344", "--parameter", "Mark=W-12", "--parameter", "Comments=a=b"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(0);
            await Assert.That(result.Output).IsEqualTo("""
                ID      PARAMETER  VALUE
                875267  Mark       W-12
                875267  Comments   a=b
                875344  Mark       W-12
                875344  Comments   a=b

                """.ReplaceLineEndings());

            await Assert.That(result.Error).IsEqualTo($"Warning: Elements have duplicate \"Mark\" values.{Environment.NewLine}");
            await Assert.That(transactionCount).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Set_RejectedValue_ChangesNothing(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await registry.RunAsync(["set", "875267", "--parameter", "Mark=W-1"], cancellationToken);

        // Act
        var result = await registry.RunAsync(["set", "875267", "--parameter", "Mark=W-2", "--parameter", "Length=1000"], cancellationToken);
        var mark = await registry.RunAsync(["get", "875267.Parameters['Mark']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(1);
            await Assert.That(result.Output).IsEmpty();
            await Assert.That(result.Error).StartsWith("Revit rolled back the transaction:");
            await Assert.That(mark.Output).IsEqualTo($"W-1{Environment.NewLine}");
        }
    }

    [Test]
    [Arguments("Comments=", "")]
    [Arguments("Comments=-5", "-5")]
    [Arguments("Comments=@file", "@file")]
    [Arguments("Comments=Level 1, east", "Level 1, east")]
    public async Task Set_SpecialText_WritesText(string parameter, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await registry.RunAsync(["set", "875267", "--parameter", "Comments=Checked"], cancellationToken);

        // Act
        await registry.RunAsync(["set", "875267", "--parameter", parameter], cancellationToken);
        var result = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        await Assert.That(result.Output).IsEqualTo($"{expectedText}{Environment.NewLine}");
    }

    [Test]
    public async Task Set_LongText_PrintsItsStartAndLength(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var text = new string('a', 2000);

        // Act
        var result = await registry.RunAsync(["set", "875267", "--parameter", $"Comments={text}"], cancellationToken);
        var comments = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Output).EndsWith($"{text[..80]}… (2000 characters){Environment.NewLine}");
            await Assert.That(comments.Output).IsEqualTo($"{text}{Environment.NewLine}");
        }
    }
}
