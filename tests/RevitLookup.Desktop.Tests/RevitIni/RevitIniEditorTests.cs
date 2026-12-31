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
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Identifiers;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;
using RevitLookup.Desktop.RevitIni;
using RevitLookup.Desktop.RevitIni.Format;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.RevitIni;

internal sealed class RevitIniEditorTests : IDisposable
{
    private const string Text = "\r\n; Office standard\r\n[Graphics]\r\nAntiAliasing=1\r\n;Shadows=0\r\nunknown line\r\n[Selection]\r\nAllowPressAndDrag=0\r\n";

    private static readonly EntryKey AntiAliasing = new("Graphics", "AntiAliasing");
    private static readonly EntryKey Shadows = new("Graphics", "Shadows");
    private static readonly EntryKey TextSize = new("Graphics", "TemporaryDimTextSize");
    private static readonly EntryKey PressAndDrag = new("Selection", "AllowPressAndDrag");

    private readonly RevitConfiguration _configuration;
    private readonly RevitIniEditor _editor;
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Desktop.Tests.");

    public RevitIniEditorTests()
    {
        _configuration = new RevitConfiguration
        {
            Path = Path.Combine(_folder.FullName, "Revit.ini"),
            DefaultPath = Path.Combine(_folder.CreateSubdirectory("UserDataCache").FullName, "Revit.ini"),
            JournalPath = Path.Combine(_folder.CreateSubdirectory("Journals").FullName, "journal.0002.txt")
        };

        File.WriteAllText(_configuration.Path, Text, Encoding.Unicode);
        File.WriteAllText(_configuration.DefaultPath, "\r\n[Graphics]\r\nAntiAliasing=0\r\n", Encoding.Unicode);
        File.WriteAllText(Path.Combine(_folder.FullName, "Journals", "journal.0001.txt"), "' [Jrn.SessionOptions] Rvt.Attr.Graphics.AntiAliasing: 1 Rvt.Attr.Graphics.Shadows: 1 Rvt.Attr.Graphics.TemporaryDimTextSize: 8 Rvt.Attr.Selection.AllowPressAndDrag: 0\r\n");

        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 28, 9, 30, 15, TimeSpan.Zero));
        _editor = new RevitIniEditor(new FakeTools(_configuration), clock, NullLogger<RevitIniEditor>.Instance);
    }

    [Before(Test)]
    public Task LoadAsync()
    {
        return _editor.LoadAsync();
    }

    [After(Test)]
    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }

    [Test]
    public async Task GetEntries_EverySource_ReturnsValuesWithDefaults()
    {
        // Act
        var entries = _editor.GetEntries();

        // Assert
        await Assert.That(entries.Values).IsEquivalentTo(
        [
            new SettingState(AntiAliasing, "1") { DefaultValue = "0", IsEnabled = true, IsInFile = true },
            new SettingState(Shadows, "0") { DefaultValue = "1", IsInFile = true },
            new SettingState(TextSize, "8") { DefaultValue = "8" },
            new SettingState(PressAndDrag, "0") { IsEnabled = true, IsInFile = true }
        ]);
    }

    [Test]
    public async Task LoadAsync_MissingSourcesOfDefaults_ReturnsEntriesOfFile()
    {
        // Arrange
        var configuration = _configuration with { DefaultPath = Path.Combine(_folder.FullName, "Missing", "Revit.ini"), JournalPath = string.Empty };
        var editor = new RevitIniEditor(new FakeTools(configuration), TimeProvider.System, NullLogger<RevitIniEditor>.Instance);

        // Act
        await editor.LoadAsync();

        // Assert
        await Assert.That(editor.GetEntries().Keys).IsEquivalentTo([AntiAliasing, Shadows, PressAndDrag]);
    }

    [Test]
    public async Task Set_UnknownLines_ChangesOnlyTheEntry(CancellationToken cancellationToken)
    {
        // Act
        _editor.Set(new IniEntry(AntiAliasing, "2", IsEnabled: true));

        // Assert
        var content = await File.ReadAllBytesAsync(_configuration.Path, cancellationToken);
        byte[] expectedContent = [0xFF, 0xFE, ..Encoding.Unicode.GetBytes(Text.Replace("AntiAliasing=1", "AntiAliasing=2", StringComparison.Ordinal))];
        await Assert.That(content).IsEquivalentTo(expectedContent, CollectionOrdering.Matching);
        await Assert.That(_editor.GetEntries()[AntiAliasing].Note?.Text).IsEqualTo("Previous: 1");
        await Assert.That(_editor.ChangeCount).IsEqualTo(1);
    }

    [Test]
    public async Task Set_SeveralChanges_CopiesTheOriginalFileOnce(CancellationToken cancellationToken)
    {
        // Act
        _editor.Set(new IniEntry(AntiAliasing, "2", IsEnabled: true));
        _editor.Set(new IniEntry(AntiAliasing, "3", IsEnabled: true));

        // Assert
        var files = _folder.GetFiles().Select(static file => file.Name);
        var copy = await File.ReadAllBytesAsync(Path.Combine(_folder.FullName, "Revit_RevitLookupBackup_20261228093015.ini"), cancellationToken);
        byte[] expectedCopy = [..Encoding.Unicode.Preamble, ..Encoding.Unicode.GetBytes(Text)];

        using (Assert.Multiple())
        {
            await Assert.That(files).IsEquivalentTo(["Revit.ini", "Revit_RevitLookupBackup_20261228093015.ini"]);
            await Assert.That(copy).IsEquivalentTo(expectedCopy, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Undo_SeveralChanges_RestoresTheFile(CancellationToken cancellationToken)
    {
        // Arrange
        var content = await File.ReadAllBytesAsync(_configuration.Path, cancellationToken);
        var entries = _editor.GetEntries();
        _editor.Set(new IniEntry(AntiAliasing, "2", IsEnabled: true));
        _editor.Set(new IniEntry(Shadows, "0", IsEnabled: true), new IniEntry(TextSize, "10", IsEnabled: true));
        _editor.Set(new IniEntry(new EntryKey("Colors", "BackgroundColor"), "0", IsEnabled: true));
        _editor.Replace(AntiAliasing, new IniEntry(new EntryKey("Graphics", "Smoothing"), "2", IsEnabled: true));
        _editor.Remove([PressAndDrag]);
        var changeCount = _editor.ChangeCount;

        // Act
        _editor.Undo();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(changeCount).IsEqualTo(5);
            await Assert.That(_editor.ChangeCount).IsEqualTo(0);
            await Assert.That(await File.ReadAllBytesAsync(_configuration.Path, cancellationToken)).IsEquivalentTo(content, CollectionOrdering.Matching);
            await Assert.That(_editor.GetEntries().Values).IsEquivalentTo(entries.Values);
        }
    }

    [Test]
    public async Task Undo_ChangeOfAnotherProgram_PreservesIt(CancellationToken cancellationToken)
    {
        // Arrange
        _editor.Set(new IniEntry(AntiAliasing, "2", IsEnabled: true));
        var changedText = await File.ReadAllTextAsync(_configuration.Path, cancellationToken) + "[Windows]\r\nMaximized=1\r\n";
        await File.WriteAllTextAsync(_configuration.Path, changedText, Encoding.Unicode, cancellationToken);
        _editor.Set(new IniEntry(PressAndDrag, "1", IsEnabled: true));
        _editor.Set(new IniEntry(TextSize, "10", IsEnabled: true));

        // Act
        _editor.Undo();

        // Assert
        await Assert.That(await File.ReadAllTextAsync(_configuration.Path, cancellationToken)).IsEqualTo(Text + "[Windows]\r\nMaximized=1\r\n");
    }

    [Test]
    public async Task Refresh_ChangeOfAnotherProgram_ReadsItWithoutAChangeOfTheSession(CancellationToken cancellationToken)
    {
        // Arrange
        var changeEventCount = 0;
        _editor.Changed += (_, _) => changeEventCount++;
        await File.WriteAllTextAsync(_configuration.Path, Text.Replace("AntiAliasing=1", "AntiAliasing=5", StringComparison.Ordinal), Encoding.Unicode, cancellationToken);

        // Act
        _editor.Refresh();
        _editor.Refresh();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_editor.GetEntries()[AntiAliasing].Value).IsEqualTo("5");
            await Assert.That(_editor.GetEntries()[AntiAliasing].Note).IsNull();
            await Assert.That(_editor.ChangeCount).IsEqualTo(0);
            await Assert.That(changeEventCount).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Set_ReadOnlyFile_ChangesNothing()
    {
        // Arrange
        File.SetAttributes(_configuration.Path, FileAttributes.ReadOnly);

        // Act
        var exception = Assert.Throws<IniFileException>(() => _editor.Set(new IniEntry(AntiAliasing, "2", IsEnabled: true)));

        // Assert
        File.SetAttributes(_configuration.Path, FileAttributes.Normal);
        using (Assert.Multiple())
        {
            await Assert.That(exception.Message).StartsWith("Revit.ini is read-only.");
            await Assert.That(await File.ReadAllTextAsync(_configuration.Path)).IsEqualTo(Text);
            await Assert.That(_folder.GetFiles().Length).IsEqualTo(1);
            await Assert.That(_editor.GetEntries()[AntiAliasing].Value).IsEqualTo("1");
            await Assert.That(_editor.ChangeCount).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Set_CharacterOutsideEncoding_ChangesNothing()
    {
        // Arrange
        await File.WriteAllTextAsync(_configuration.Path, Text, Encoding.Latin1);

        // Act
        var exception = Assert.Throws<IniFileException>(() => _editor.Set(new IniEntry(AntiAliasing, "\U0001F600", IsEnabled: true)));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exception.Message).IsEqualTo($"Encoding '{SystemEncoding.Create().WebName}' does not support some characters from the text");
            await Assert.That(await File.ReadAllTextAsync(_configuration.Path, Encoding.Latin1)).IsEqualTo(Text);
            await Assert.That(_folder.GetFiles().Length).IsEqualTo(1);
            await Assert.That(_editor.ChangeCount).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Refresh_MissingFile_NamesTheProblem()
    {
        // Arrange
        File.Delete(_configuration.Path);

        // Act
        var exception = Assert.Throws<IniFileException>(_editor.Refresh);

        // Assert
        await Assert.That(exception.Message).IsEqualTo("Revit.ini is missing. Revit creates the file at its next start.");
    }

    [Test]
    public async Task GetEntries_ChangesOfEveryKind_DescribeThePreviousState()
    {
        // Arrange
        var smoothing = new EntryKey("Graphics", "Smoothing");
        var background = new EntryKey("Colors", "BackgroundColor");

        // Act
        _editor.Replace(AntiAliasing, new IniEntry(smoothing, "1", IsEnabled: true));
        _editor.Set(new IniEntry(Shadows, "0", IsEnabled: true));
        _editor.Set(new IniEntry(PressAndDrag, "0", IsEnabled: false));
        _editor.Set(new IniEntry(TextSize, "10", IsEnabled: true));
        _editor.Set(new IniEntry(background, "", IsEnabled: true));
        var entries = _editor.GetEntries();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(entries[smoothing].Note).IsEqualTo(new SettingNote("Previous: Graphics, AntiAliasing", "Previous name: Graphics, AntiAliasing"));
            await Assert.That(entries[AntiAliasing].Note).IsNull();
            await Assert.That(entries[Shadows].Note).IsEqualTo(new SettingNote("Previous: disabled", "Previous state: disabled"));
            await Assert.That(entries[PressAndDrag].Note?.Text).IsEqualTo("Previous: enabled");
            await Assert.That(entries[TextSize].Note).IsEqualTo(new SettingNote("Previous: 8", "Previous value: 8"));
            await Assert.That(entries[background].Note).IsEqualTo(SettingNote.Added);
        }
    }

    [Test]
    public async Task Replace_OriginalName_IsNoChange()
    {
        // Arrange
        var smoothing = new EntryKey("Graphics", "Smoothing");
        var antialias = new EntryKey("Graphics", "Antialias");

        // Act
        _editor.Replace(AntiAliasing, new IniEntry(smoothing, "1", IsEnabled: true));
        _editor.Replace(smoothing, new IniEntry(antialias, "1", IsEnabled: true));
        var changeCount = _editor.ChangeCount;
        var note = _editor.GetEntries()[antialias].Note;
        _editor.Replace(antialias, new IniEntry(AntiAliasing, "1", IsEnabled: true));

        // Assert
        await Assert.That(changeCount).IsEqualTo(1);
        await Assert.That(note?.Text).IsEqualTo("Previous: Graphics, AntiAliasing");
        await Assert.That(_editor.ChangeCount).IsEqualTo(0);
    }

    /// <summary>
    ///     Represents the add-in that returns only the paths of the settings.
    /// </summary>
    private sealed class FakeTools(RevitConfiguration configuration) : ITools
    {
        /// <inheritdoc />
        public Task<GetModulesResult> GetModulesAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<GetIdentifiersResult> GetIdentifiersAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<IdentifierClass> ReadIdentifiersAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(configuration);
        }

        /// <inheritdoc />
        public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
