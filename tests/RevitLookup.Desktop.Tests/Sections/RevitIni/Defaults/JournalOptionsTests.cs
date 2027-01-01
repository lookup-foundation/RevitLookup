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
using RevitLookup.Desktop.Sections.RevitIni.Defaults;
using RevitLookup.Desktop.Sections.RevitIni.Format;

namespace RevitLookup.Desktop.Tests.Sections.RevitIni.Defaults;

internal sealed class JournalOptionsTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Desktop.Tests.");

    [After(Test)]
    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }

    [Test]
    public async Task Parse_LineOfRevit_ReturnsEachValue()
    {
        // Act
        var options = JournalOptions.Parse(@"  ' [Jrn.SessionOptions] Rvt.Attr.Graphics.AntiAliasing: 1 Rvt.Attr.Directories.HelpFileLocation:  Rvt.Attr.Directories.ProjectPath: C:\My Projects, D:\Work Rvt.Attr.damaged");

        // Assert
        await Assert.That(options.Select(static option => (option.Key, option.Value))).IsEquivalentTo(
        [
            (new EntryKey("Graphics", "AntiAliasing"), "1"),
            (new EntryKey("Directories", "HelpFileLocation"), string.Empty),
            (new EntryKey("Directories", "ProjectPath"), @"C:\My Projects, D:\Work")
        ]);
    }

    [Test]
    public async Task FindLast_CrashedSession_ReadsTheFinishedSessionBeforeIt()
    {
        // Arrange
        WriteJournal(1, "' [Jrn.SessionOptions] Rvt.Attr.Graphics.AntiAliasing: 1");
        WriteJournal(2, "' [Jrn.SessionOptions] Rvt.Attr.Graphics.AntiAliasing: 2\r\n' [Jrn.SessionOptions] Rvt.Attr.Graphics.AntiAliasing: 3");
        WriteJournal(3, "' 0:< Session started");
        var currentJournal = WriteJournal(4, "' [Jrn.SessionOptions] Rvt.Attr.Graphics.AntiAliasing: 4");

        // Act
        var options = JournalOptions.FindLast(currentJournal);

        // Assert
        await Assert.That(options[new EntryKey("Graphics", "AntiAliasing")]).IsEqualTo("3");
    }

    [Test]
    [Arguments("utf-8")]
    [Arguments("latin1")]
    public async Task FindLast_EncodingOfRevit_ReadsTheCharacters(string encodingName)
    {
        // Arrange
        WriteJournal(1, "' [Jrn.SessionOptions] Rvt.Attr.Directories.ProjectPath: C:\\Büro", Encoding.GetEncoding(encodingName));
        var currentJournal = WriteJournal(2, string.Empty);

        // Act
        var options = JournalOptions.FindLast(currentJournal);

        // Assert
        await Assert.That(options.Values).IsEquivalentTo([@"C:\Büro"]);
    }

    [Test]
    public async Task FindLast_FirstStart_ReturnsNoValues()
    {
        // Act
        var options = JournalOptions.FindLast(WriteJournal(1, string.Empty));

        // Assert
        await Assert.That(options.Count).IsEqualTo(0);
    }

    private string WriteJournal(int number, string text, Encoding? encoding = null)
    {
        var path = Path.Combine(_folder.FullName, $"journal.{number:0000}.txt");
        File.WriteAllText(path, text, encoding ?? Encoding.Latin1);
        File.SetLastWriteTimeUtc(path, DateTime.UnixEpoch.AddDays(number));

        return path;
    }
}
