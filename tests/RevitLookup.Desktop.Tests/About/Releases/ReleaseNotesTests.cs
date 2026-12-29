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

using RevitLookup.Desktop.About.Releases;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.About.Releases;

internal sealed class ReleaseNotesTests
{
    [Test]
    public async Task ReadChangelog_Resource_ReturnsReleasesOfLastYear()
    {
        // Act
        var releases = ReleaseNotes.ReadChangelog();

        // Assert
        await Assert.That(releases).IsNotEmpty();
        await Assert.That(releases.Select(release => release.Name.Split('.')[0]).Distinct()).HasSingleItem();
        await Assert.That(releases).All(release => release.Blocks.Count > 0);
        await Assert.That(releases.SelectMany(release => release.Blocks).SelectMany(block => block.Parts).Select(part => part.Text)).All(text => !text.Contains("![") && !text.Contains("br>") && !text.Contains("**"));
    }

    [Test]
    public async Task ParseChangelog_EarlierYear_EndsAtItsFirstRelease()
    {
        // Arrange
        using var reader = new StringReader("""
                                            # Changelog

                                            # **2027.0.1**

                                            Second release

                                            # 2026-05-01 **2027.0.0**

                                            First release

                                            # 2025-07-26 **2026.0.1**

                                            Earlier year
                                            """);

        // Act
        var releases = ReleaseNotes.ParseChangelog(reader);

        // Assert
        await Assert.That(releases.Select(release => $"{release.Name}: {GetText(release.Blocks[0])}")).IsEquivalentTo(["2027.0.1: Second release", "2027.0.0: First release"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ParseChangelog_ReleaseWithoutYear_ReturnsReleasesOfLatestYear()
    {
        // Arrange
        using var reader = new StringReader("""
                                            # Changelog

                                            # **Unreleased**

                                            Next release

                                            # **2027.0.1**

                                            Last release

                                            # 2025-07-26 **2026.0.1**

                                            Earlier year
                                            """);

        // Act
        var releases = ReleaseNotes.ParseChangelog(reader);

        // Assert
        await Assert.That(releases.Select(release => release.Name)).IsEquivalentTo(["Unreleased", "2027.0.1"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_Blocks_ReturnsHeadingsBulletsAndParagraphs()
    {
        // Act
        var blocks = ReleaseNotes.Parse("""
                                        # **2027.1.0**

                                        ## Heading

                                        First line of a paragraph.
                                        Second line of a paragraph.

                                        Line break. </br>
                                        Next paragraph.

                                        - First item<br/>
                                          ![image](https://example.com/image.png)
                                          with a second line.
                                            - Nested item
                                        """);

        // Assert
        await Assert.That(blocks.Select(block => $"{block.Kind}: {GetText(block)}")).IsEquivalentTo(
        [
            "Heading: Heading",
            "Text: First line of a paragraph. Second line of a paragraph.",
            "Text: Line break.",
            "Text: Next paragraph.",
            "Bullet: First item with a second line.",
            "Bullet: Nested item"
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_Parts_ReturnsNamesAndLinks()
    {
        // Act
        var blocks = ReleaseNotes.Parse(@"**Strong**, `code`, [name](https://example.com/page), https://github.com/lookup-foundation/RevitLookup/issues/12, https://example.com/other. And \<null\>");

        // Assert
        await Assert.That(blocks[0].Parts).IsEquivalentTo(
        [
            new NotePart("Strong") { IsStrong = true },
            new NotePart(", "),
            new NotePart("code") { IsStrong = true },
            new NotePart(", "),
            new NotePart("name") { Link = new Uri("https://example.com/page") },
            new NotePart(", "),
            new NotePart("#12") { Link = new Uri("https://github.com/lookup-foundation/RevitLookup/issues/12") },
            new NotePart(", "),
            new NotePart("https://example.com/other") { Link = new Uri("https://example.com/other") },
            new NotePart(". And <null>")
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_EmptyText_ReturnsNoBlocks()
    {
        await Assert.That(ReleaseNotes.Parse(string.Empty)).IsEmpty();
    }

    private static string GetText(NoteBlock block)
    {
        return string.Concat(block.Parts.Select(part => part.Text));
    }
}
