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

using RevitLookup.Playground.Revit.Updates;

namespace RevitLookup.Playground.Revit.Tests.Updates;

internal sealed class EmulatedNotesTests
{
    [Test]
    [MethodDataSource(nameof(EnumerateKinds))]
    public async Task Create_SameVersion_ReturnsSameNotes(Func<string, string> createNotes)
    {
        await Assert.That(createNotes("1.1.0")).IsEqualTo(createNotes("1.1.0"));
        await Assert.That(createNotes("1.1.0")).IsNotEqualTo(createNotes("1.2.0"));
    }

    public static IEnumerable<Func<Func<string, string>>> EnumerateKinds()
    {
        yield return static () => EmulatedNotes.CreateComplete;
        yield return static () => EmulatedNotes.CreateWide;
        yield return static () => EmulatedNotes.CreateGroups;
        yield return static () => EmulatedNotes.CreateList;
    }
}
