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

using System.Text;
using RevitLookup.Desktop.Sections.RevitIni.Format;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Sections.RevitIni.Format;

internal sealed class IniDocumentTests
{
    private const string Text = "\r\n; Office standard = 12\r\nOrphan=1\r\n[Graphics]\r\n  AntiAliasing = 1 \r\n;Shadows=0\r\nunknown line\r\n\r\n[Selection]\r\nAllowPressAndDrag=0\r\nallowpressanddrag=1\r\n";

    private static readonly EntryKey AntiAliasing = new("Graphics", "AntiAliasing");
    private static readonly EntryKey Shadows = new("Graphics", "Shadows");
    private static readonly EntryKey PressAndDrag = new("Selection", "AllowPressAndDrag");

    [Test]
    public async Task Decode_EntriesOfEveryKind_ReadsTheirValues()
    {
        // Act
        var document = Parse(Text);

        // Assert
        await Assert.That(document.Entries.Values).IsEquivalentTo(
        [
            new IniEntry(new EntryKey(string.Empty, "Office standard"), "12", IsEnabled: false),
            new IniEntry(new EntryKey(string.Empty, "Orphan"), "1", IsEnabled: true),
            new IniEntry(AntiAliasing, "1", IsEnabled: true),
            new IniEntry(Shadows, "0", IsEnabled: false),
            new IniEntry(PressAndDrag, "0", IsEnabled: true)
        ]);
    }

    [Test]
    [Arguments("utf-16LE", true, "\r\n")]
    [Arguments("utf-16LE", false, "\r\n")]
    [Arguments("utf-16BE", true, "\r\n")]
    [Arguments("utf-8", true, "\n")]
    [Arguments("latin1", false, "\r")]
    public async Task Set_FileWithUnknownLines_ChangesOnlyTheValue(string encodingName, bool hasByteOrderMark, string lineEnd)
    {
        // Arrange
        var encoding = Encoding.GetEncoding(encodingName);
        var preamble = hasByteOrderMark ? encoding.GetPreamble() : [];
        var text = Text.Replace("Office standard", "Bürostandard", StringComparison.Ordinal).ReplaceLineEndings(lineEnd);
        byte[] content = [..preamble, ..encoding.GetBytes(text)];
        byte[] expectedContent = [..preamble, ..encoding.GetBytes(text.Replace("AntiAliasing = 1 ", "AntiAliasing = 25", StringComparison.Ordinal))];

        // Act
        var document = IniDocument.Decode(content);
        var changedDocument = document.Set(new IniEntry(AntiAliasing, "25", IsEnabled: true));

        // Assert
        await Assert.That(document.Encode()).IsEquivalentTo(content, CollectionOrdering.Matching);
        await Assert.That(changedDocument.Encode()).IsEquivalentTo(expectedContent, CollectionOrdering.Matching);
        await Assert.That(document.Entries.ContainsKey(new EntryKey(string.Empty, "Bürostandard"))).IsTrue();
    }

    [Test]
    public async Task Set_DisabledAndEnabledAgain_RestoresTheLine()
    {
        // Arrange
        var document = Parse("[Graphics]\r\nAntiAliasing = 1\r\n");

        // Act
        var disabledDocument = document.Set(new IniEntry(AntiAliasing, "1", IsEnabled: false));
        var enabledDocument = disabledDocument.Set(new IniEntry(AntiAliasing, "1", IsEnabled: true));

        // Assert
        await Assert.That(disabledDocument.ToString()).IsEqualTo("[Graphics]\r\n;AntiAliasing = 1\r\n");
        await Assert.That(enabledDocument.HasSameContent(document)).IsTrue();
    }

    [Test]
    public async Task Set_DuplicateEntry_ChangesTheLineThatWindowsReads()
    {
        // Arrange
        var document = Parse("[Selection]\r\n;AllowPressAndDrag=5\r\nAllowPressAndDrag=0\r\nAllowPressAndDrag=1\r\n");

        // Act
        var changedDocument = document.Set(new IniEntry(PressAndDrag, "7", IsEnabled: true));
        var disabledDocument = document.Set(new IniEntry(PressAndDrag, "0", IsEnabled: false));

        // Assert
        await Assert.That(changedDocument.ToString()).IsEqualTo("[Selection]\r\n;AllowPressAndDrag=5\r\nAllowPressAndDrag=7\r\nAllowPressAndDrag=1\r\n");
        await Assert.That(disabledDocument.ToString()).IsEqualTo("[Selection]\r\n;AllowPressAndDrag=5\r\n;AllowPressAndDrag=0\r\n;AllowPressAndDrag=1\r\n");
    }

    [Test]
    [Arguments("[Graphics]\r\nShadows=1\r\n\r\n[Selection]\r\n", "[Graphics]\r\nShadows=1\r\nAntiAliasing=1\r\n\r\n[Selection]\r\n")]
    [Arguments("[graphics]", "[graphics]\r\nAntiAliasing=1")]
    [Arguments("[Selection]\nAllowPressAndDrag=0\n", "[Selection]\nAllowPressAndDrag=0\n[Graphics]\nAntiAliasing=1\n")]
    [Arguments("", "[Graphics]\r\nAntiAliasing=1\r\n")]
    public async Task Set_NewEntry_IsTheLastOneOfItsSection(string text, string expectedText)
    {
        // Act
        var document = Parse(text).Set(new IniEntry(AntiAliasing, "1", IsEnabled: true));

        // Assert
        await Assert.That(document.ToString()).IsEqualTo(expectedText);
    }

    [Test]
    public async Task Set_NewEntryWithoutSection_IsTheFirstLine()
    {
        // Act
        var document = Parse("[Graphics]\r\n").Set(new IniEntry(new EntryKey(string.Empty, "Orphan"), "1", IsEnabled: true));

        // Assert
        await Assert.That(document.ToString()).IsEqualTo("Orphan=1\r\n[Graphics]\r\n");
    }

    [Test]
    public async Task Remove_DuplicateEntry_RemovesEveryLine()
    {
        // Act
        var document = Parse(Text).Remove(PressAndDrag);

        // Assert
        await Assert.That(document.ToString()).IsEqualTo(Text[..Text.IndexOf("Allow", StringComparison.Ordinal)]);
    }

    [Test]
    public async Task Decode_DamagedBytes_Throws()
    {
        // Act & Assert
        await Assert.That(static () => IniDocument.Decode([0xFF, 0xFE, 0x41])).Throws<DecoderFallbackException>();
    }

    private static IniDocument Parse(string text)
    {
        return IniDocument.Decode([..Encoding.Unicode.Preamble, ..Encoding.Unicode.GetBytes(text)]);
    }
}
