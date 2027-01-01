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

#if NET
using RevitLookup.Backend.Scripts.Execution;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Scripts;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Scripts.Execution;

internal sealed class ScriptOutputBufferTests
{
    [Test]
    public async Task ReadAllAsync_TextBeforeObject_ReturnsThemInOrderOfCalls(CancellationToken cancellationToken)
    {
        // Arrange
        var output = new ScriptOutputBuffer(cancellationToken);
        var printedObject = new ObjectOutput { Value = new NumberValue { Value = 4, Text = "4" }, Objects = [] };

        // Act
        output.Write("Walls: ", isError: false);
        output.Write(printedObject);
        output.Complete();
        var outputs = await output.ReadAllAsync().ToListAsync(cancellationToken);

        // Assert
        await Assert.That(outputs).IsEquivalentTo(new ScriptOutput[] { new TextOutput { Text = "Walls: " }, printedObject }, CollectionOrdering.Matching);
    }
}
#endif
