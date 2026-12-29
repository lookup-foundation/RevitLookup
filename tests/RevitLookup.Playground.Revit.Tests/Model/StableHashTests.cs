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

using RevitLookup.Playground.Revit.Model;

namespace RevitLookup.Playground.Revit.Tests.Model;

internal sealed class StableHashTests
{
    /// <remarks>The <see href="http://www.isthe.com/chongo/src/fnv/test_fnv.c">test vectors</see> of the algorithm.</remarks>
    [Test]
    [Arguments("", 0x811c9dc5)]
    [Arguments("a", 0xe40c292c)]
    [Arguments("foobar", 0xbf9cf968)]
    public async Task Compute_PublishedText_ReturnsPublishedHash(string text, uint expectedHash)
    {
        // Assert
        await Assert.That(StableHash.Compute(text)).IsEqualTo(expectedHash);
    }
}
