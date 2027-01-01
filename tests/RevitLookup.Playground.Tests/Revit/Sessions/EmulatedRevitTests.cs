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

using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Tests.Revit.Sessions;

internal sealed class EmulatedRevitTests
{
    private readonly EmulatedRevit _revit = new(version: 2027, TimeProvider.System);

    [Test]
    public async Task WaitForPerson_NestedRun_Throws()
    {
        // Act
        var wait = () => _revit.Run(() => _revit.Run(() => _revit.WaitForPerson(Task.FromResult("wall"))));

        // Assert
        await Assert.That(wait).Throws<InvalidOperationException>().Because("another thread can't use the document until the outer function ends");
    }
}
