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

using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Cli.Updates;

namespace RevitLookup.Cli.Tests.Updates;

internal sealed class BackgroundUpdatesTests
{
    [Test]
    public async Task Create_OutputOfBuild_ReturnsNull()
    {
        await Assert.That(BackgroundUpdates.Create("2027", static () => [], NullLogger.Instance)).IsNull().Because("a test and the playground start the output of the build");
    }
}
