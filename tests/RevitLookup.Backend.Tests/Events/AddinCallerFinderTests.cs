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
using RevitLookup.Backend.Events;
using RevitLookup.Contracts.Events;

namespace RevitLookup.Backend.Tests.Events;

internal sealed class AddinCallerFinderTests
{
    [Test]
    [Arguments("Execute", "DoorTools.RenumberCommand.Execute")]
    [Arguments("ExecuteAsync", "DoorTools.RenumberCommand.CommitAsync")]
    [Arguments("ExecuteAnonymous", "DoorTools.RenumberCommand.ExecuteAnonymous")]
    public async Task FindCaller_CommitOfAddin_ReturnsItsMethod(string methodName, string expectedCaller)
    {
        // Arrange
        var finder = new AddinCallerFinder(typeof(RecordedEvent).Assembly);
        string? caller = null;

        // Act
        SampleAddin.Run(methodName, () => caller = finder.FindCaller());

        // Assert
        await Assert.That(caller).IsEqualTo(expectedCaller);
    }

    [Test]
    public async Task FindCaller_CallOfRevit_ReturnsNull()
    {
        // Arrange
        var finder = new AddinCallerFinder(typeof(RecordedEvent).Assembly);

        // Act
        var caller = finder.FindCaller();

        // Assert
        await Assert.That(caller).IsNull().Because("the tests are in the folder of the assembly that represents the Revit API");
    }
}
#endif
