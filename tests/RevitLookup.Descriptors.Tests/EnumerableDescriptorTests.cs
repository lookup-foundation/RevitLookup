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

using System.Collections;
using LookupEngine.Abstractions.Enums;

namespace RevitLookup.Descriptors.Tests;

internal sealed class EnumerableDescriptorTests : DocumentTest
{
    [Test]
    public async Task Decompose_Collections_DisablesEnumerator()
    {
        // Arrange
        var wall = CreateWall();
        IEnumerable[] collections = [wall.Parameters, new List<ElementId> { wall.Id }];

        // Act
        var enumerators = collections.Select(collection => Decompose(collection).GetMember(nameof(IEnumerable.GetEnumerator))).ToArray();

        // Assert
        await Assert.That(enumerators.Select(static member => member.State)).All(static state => state == MemberState.Disabled);
    }
}
