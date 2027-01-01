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

using RevitLookup.Cli.Mcp;

namespace RevitLookup.Cli.Tests.Mcp;

internal sealed class OutputWriterTests
{
    private const int MaxLength = 36_000;

    [Test]
    public async Task Write_LongestText_StoresWholeText()
    {
        // Arrange
        await using var writer = new OutputWriter();
        var text = new string('a', MaxLength);

        // Act
        await writer.WriteAsync(text);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(writer.ToString()).IsEqualTo(text);
            await Assert.That(writer.TruncatedLength).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Write_LongerText_CountsTruncatedCharacters()
    {
        // Arrange
        await using var writer = new OutputWriter();
        writer.NewLine = "\n";

        // Act
        await writer.WriteAsync(new string('a', MaxLength - 1));
        await writer.WriteLineAsync("bcd");
        await writer.WriteAsync('e');

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(writer.ToString()).EndsWith("ab");
            await Assert.That(writer.ToString().Length).IsEqualTo(MaxLength);
            await Assert.That(writer.TruncatedLength).IsEqualTo(4);
        }
    }
}
