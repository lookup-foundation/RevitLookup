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

using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Playground.GitHub.Releases;

namespace RevitLookup.Playground.GitHub.Tests.Releases;

internal sealed class ReleaseNotesTests
{
    [Test]
    [MethodDataSource(nameof(EnumerateKinds))]
    public async Task Create_SameVersion_ReturnsSameNotes(Func<ReleaseVersion, string> createNotes)
    {
        await Assert.That(createNotes(ReleaseCatalog.NewVersion)).IsEqualTo(createNotes(ReleaseCatalog.NewVersion));
        await Assert.That(createNotes(ReleaseCatalog.NewVersion)).IsNotEqualTo(createNotes(ReleaseCatalog.FirstVersion));
    }

    public static IEnumerable<Func<Func<ReleaseVersion, string>>> EnumerateKinds()
    {
        yield return static () => ReleaseNotes.CreateComplete;
        yield return static () => ReleaseNotes.CreateWide;
        yield return static () => ReleaseNotes.CreateGroups;
        yield return static () => ReleaseNotes.CreateList;
    }
}
