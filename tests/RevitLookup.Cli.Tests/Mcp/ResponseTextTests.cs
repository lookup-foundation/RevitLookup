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
using RevitLookup.Cli.Model;

namespace RevitLookup.Cli.Tests.Mcp;

internal sealed class ResponseTextTests
{
    private const int MaxLength = 18_000;
    private const string ContinuationHint = "Add conditions.";

    [Test]
    public async Task Create_LongestText_ReturnsWholeText()
    {
        // Arrange
        var text = new string('a', MaxLength);

        // Act
        var texts = ResponseText.Create(new ModelResponse($"{text}{Environment.NewLine}", []), ContinuationHint);

        // Assert
        await Assert.That(texts).IsEquivalentTo([text]);
    }

    [Test]
    public async Task Create_LongerText_EndsAtLineAndStatesFullSize()
    {
        // Arrange
        var firstLine = new string('a', MaxLength - 1);
        var response = new ModelResponse($"{firstLine}{Environment.NewLine}bb{Environment.NewLine}", ["Showing 1 of 2 elements."]);

        // Act
        var texts = ResponseText.Create(response, ContinuationHint);

        // Assert
        await Assert.That(texts).IsEquivalentTo(
        [
            firstLine,
            "The response is cut. Showing 17,999 of 18,002 characters, about 10,000 of 10,002 tokens. Add conditions.",
            "Showing 1 of 2 elements."
        ]);
    }

    [Test]
    public async Task Create_LongLine_EndsAtLimit()
    {
        // Arrange
        var text = new string('a', MaxLength * 2);

        // Act
        var texts = ResponseText.Create(new ModelResponse(text, []), ContinuationHint).ToArray();

        // Assert
        await Assert.That(texts[0].Length).IsEqualTo(MaxLength);
        await Assert.That(texts[1]).Contains("18,000 of 36,000 characters");
    }
}
