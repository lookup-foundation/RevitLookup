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

using System.Text.RegularExpressions;
using RevitLookup.Playground.GitHub.Releases;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.GitHub.Tests.Releases;

internal sealed partial class ReleaseNotesTests
{
    [Test]
    public async Task CreateLarge_SameVersion_ReturnsSameNotes()
    {
        // Act
        var notes = ReleaseNotes.CreateLarge(new ReleaseChanges(), ReleaseCatalog.FirstVersion, ReleaseCatalog.NewVersion);

        // Assert
        await Assert.That(notes).IsEqualTo(ReleaseNotes.CreateLarge(new ReleaseChanges(), ReleaseCatalog.FirstVersion, ReleaseCatalog.NewVersion));
    }

    [Test]
    public async Task Catalog_AllReleases_NameEachChangeOnce()
    {
        // Act
        var changes = ReleaseCatalog.CreateReleases(address: string.Empty, hasNewVersion: true).SelectMany(static release => ReadChanges(release.Body ?? string.Empty)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(changes.Distinct()).Count().IsEqualTo(changes.Length);
            await Assert.That(changes).All(static change => Verb.IsMatch(change));
        }
    }

    [Test]
    public async Task Catalog_EachRelease_HasNotesOfItsSize()
    {
        // Act
        var notes = ReleaseCatalog.CreateReleases(address: string.Empty, hasNewVersion: true).Select(static release => release.Body ?? string.Empty).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(notes.Select(static text => ReadLines(text, "## ").Length)).IsEquivalentTo([0, 3, 2, 0, 2, 0], CollectionOrdering.Matching);
            await Assert.That(notes.Select(static text => ReadLines(text, "![").Length)).IsEquivalentTo([0, 1, 0, 0, 0, 0], CollectionOrdering.Matching);
            await Assert.That(ReadChanges(notes[1]).Length).IsGreaterThan(notes.Except([notes[1]]).Max(static text => ReadChanges(text).Length));
            await Assert.That(notes[^1]).IsEmpty();
        }
    }

    [Test]
    public async Task Catalog_EachReleaseWithNotes_EndsWithComparison()
    {
        // Act
        var releases = ReleaseCatalog.CreateReleases(address: string.Empty, hasNewVersion: true);

        // Assert
        foreach (var (release, previousRelease) in releases.Zip(releases.Skip(1)))
        {
            await Assert.That(release.Body!).EndsWith($"**Full changelog**: https://github.com/lookup-foundation/RevitLookup/compare/{previousRelease.TagName}...{release.TagName}");
        }
    }

    private static string[] ReadChanges(string notes)
    {
        return [.. ReadLines(notes, "- ").Select(static line => line.Split(" https://")[0].TrimEnd('.'))];
    }

    private static string[] ReadLines(string notes, string start)
    {
        return [.. notes.Split('\n').Where(line => line.StartsWith(start, StringComparison.Ordinal))];
    }

    [GeneratedRegex(@"^- (Added|Changed|Disabled|Fixed|Improved|Updated|\*\*.+?\*\*\.) ")]
    private static partial Regex Verb { get; }
}
