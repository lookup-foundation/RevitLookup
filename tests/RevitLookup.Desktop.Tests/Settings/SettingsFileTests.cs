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

using System.Text.Json.Nodes;
using Avalonia.Styling;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Settings;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SettingsFileTests
{
    [Test]
    public async Task Update_Change_WritesFileOfRevitVersion(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, revitVersion: 2025);

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = WindowTheme.Dark, Background = WindowBackground.Mica });

        // Assert
        var text = await File.ReadAllTextAsync(GetPath(desktop, "2025"), cancellationToken);

        await Assert.That(text.ReplaceLineEndings("\n")).IsEqualTo("""
                                                                   {
                                                                     "theme": "dark",
                                                                     "background": "mica",
                                                                     "hasWindowsAccentColor": true,
                                                                     "isAboveRevit": true,
                                                                     "isWindowSizeRemembered": false,
                                                                     "hasModifyTabButton": false,
                                                                     "unitSystem": "project",
                                                                     "decimalDigitCount": null
                                                                   }
                                                                   """.ReplaceLineEndings("\n"));
    }

    [Test]
    [Arguments("""{ "theme": "light" }""", WindowTheme.Light)]
    [Arguments("""{ "theme": "sepia", "isAboveRevit": true }""", WindowTheme.UnknownFutureValue)]
    [Arguments("""{ "theme": "dark", "decimalDigitCount": -3 }""", WindowTheme.Dark)]
    [Arguments("""{ "theme": "dark", "unitSystem": "japanese" }""", WindowTheme.Dark)]
    public async Task Current_FileOfAnotherVersion_ReadsKnownFields(string text, WindowTheme expectedTheme, CancellationToken cancellationToken)
    {
        // Act
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => WriteFile(desktop, text));
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>().Current;

        await Assert.That(window.IsVisible).IsTrue();
        await Assert.That(settings).IsEqualTo(new GeneralSettings { Theme = expectedTheme });
    }

    [Test]
    [Arguments("""{ "theme": """)]
    [Arguments("")]
    [Arguments("null")]
    [Arguments("[]")]
    [Arguments("""{ "isAboveRevit": "yes" }""")]
    [Arguments("""{ "theme": "dark", "theme": "light" }""")]
    public async Task Current_DamagedFile_OpensWindowAndWritesDefaults(string text, CancellationToken cancellationToken)
    {
        // Act
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => WriteFile(desktop, text));
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        var fields = await ReadFieldsAsync(desktop, cancellationToken);

        await Assert.That(window.IsVisible).IsTrue();
        await Assert.That(desktop.GetService<SettingsFile<GeneralSettings>>().Current).IsEqualTo(new GeneralSettings());
        await Assert.That((string?)fields["theme"]).IsEqualTo("system");
        await Assert.That((bool?)fields["isAboveRevit"]).IsTrue();
    }

    [Test]
    public async Task Update_FileOfLaterVersion_PreservesUnknownValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => WriteFile(desktop, """{ "theme": "sepia", "density": { "rows": [1, 2] }, "isAboveRevit": false }"""));
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();

        // Act
        settings.Update(current => current with { HasModifyTabButton = true });

        // Assert
        var fields = await ReadFieldsAsync(desktop, cancellationToken);

        await Assert.That((string?)fields["theme"]).IsEqualTo("sepia");
        await Assert.That(fields["density"]!.ToJsonString()).IsEqualTo("""{"rows":[1,2]}""");
        await Assert.That((bool?)fields["isAboveRevit"]).IsFalse();
        await Assert.That((bool?)fields["hasModifyTabButton"]).IsTrue();

        // Act
        settings.Update(_ => new GeneralSettings());

        // Assert
        var defaultFields = await ReadFieldsAsync(desktop, cancellationToken);

        await Assert.That((string?)defaultFields["theme"]).IsEqualTo("system");
        await Assert.That((bool?)defaultFields["hasModifyTabButton"]).IsFalse();
        await Assert.That(defaultFields["density"]).IsNotNull();
    }

    [Test]
    public async Task Update_FileChangedByAnotherProcess_PreservesBothChanges(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        settings.Update(current => current with { DecimalDigitCount = 3 });
        WriteFile(desktop, """{ "theme": "dark", "decimalDigitCount": 6 }""");

        // Act
        settings.Update(current => current with { HasModifyTabButton = true });

        // Assert
        var fields = await ReadFieldsAsync(desktop, cancellationToken);

        await Assert.That(settings.Current).IsEqualTo(new GeneralSettings { Theme = WindowTheme.Dark, DecimalDigitCount = 6, HasModifyTabButton = true });
        await Assert.That((string?)fields["theme"]).IsEqualTo("dark");
        await Assert.That((int?)fields["decimalDigitCount"]).IsEqualTo(6);
        await Assert.That((bool?)fields["hasModifyTabButton"]).IsTrue();
    }

    [Test]
    public async Task Current_ChangeOfAnotherProcess_AppliesToWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => WriteFile(desktop, """{ "theme": "light" }"""));
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var temporaryPath = $"{GetPath(desktop, "2027")}.tmp";

        // Act
        await File.WriteAllTextAsync(temporaryPath, """{ "theme": "dark", "isAboveRevit": false }""", cancellationToken);
        File.Move(temporaryPath, GetPath(desktop, "2027"), overwrite: true);
        await ConnectedDesktop.WaitAsync(() => window.ActualThemeVariant == ThemeVariant.Dark, cancellationToken);

        // Assert
        await Assert.That(desktop.GetService<SettingsFile<GeneralSettings>>().Current).IsEqualTo(new GeneralSettings { Theme = WindowTheme.Dark, IsAboveRevit = false });
    }

    [Test]
    public async Task Changed_OwnWriteOfList_IsRaisedOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        using var otherDesktop = await ConnectedDesktop.StartAsync(cancellationToken, folders: desktop.Folders);
        var settings = desktop.GetService<SettingsFile<EventSettings>>();
        var otherSettings = otherDesktop.GetService<SettingsFile<EventSettings>>();
        var changeCount = 0;
        settings.Changed += (_, _) => changeCount++;

        // Act
        settings.Update(current => current.Select(["Saving"], isSelected: false));
        await ConnectedDesktop.WaitAsync(() => otherSettings.Current.ExcludedEvents.Contains("Saving"), cancellationToken);
        otherSettings.Update(current => current.Select(["Saved"], isSelected: false));
        await ConnectedDesktop.WaitAsync(() => settings.Current.ExcludedEvents.Contains("Saved"), cancellationToken);

        // Assert
        await Assert.That(changeCount).IsEqualTo(2).Because("the first change is the one of this process and the second change is the one of the other process");
    }

    [Test]
    public async Task Current_FileDamagedByAnotherProcess_PreservesValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => WriteFile(desktop, """{ "theme": "dark" }"""));
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        WriteFile(desktop, "{ damaged");
        await ConnectedDesktop.WaitAsync(() => ReadLog(desktop).Contains($"Settings {GetPath(desktop, "2027")} could not be read after a change; the previous values apply"), cancellationToken);

        // Assert
        await Assert.That(window.ActualThemeVariant).IsEqualTo(ThemeVariant.Dark);
        await Assert.That(await File.ReadAllTextAsync(GetPath(desktop, "2027"), cancellationToken)).IsEqualTo("{ damaged");
    }

    [Test]
    public async Task Update_AnotherRevitVersion_ChangesOnlyItsFile(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, revitVersion: 2026, prepare: desktop => WriteFile(desktop, """{ "theme": "dark" }"""));

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = WindowTheme.Light });

        // Assert
        await Assert.That((string?)(await ReadFieldsAsync(desktop, cancellationToken))["theme"]).IsEqualTo("dark");
        await Assert.That((string?)(await ReadFieldsAsync(desktop, cancellationToken, "2026"))["theme"]).IsEqualTo("light");
    }

    [Test]
    public async Task Update_BlockedFile_WritesChangeWithNextOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => WriteFile(desktop, """{ "theme": "dark" }"""));
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();

        // Act
        await using (new FileStream(GetPath(desktop, "2027"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            settings.Update(current => current with { HasModifyTabButton = true });
        }

        var savedText = await File.ReadAllTextAsync(GetPath(desktop, "2027"), cancellationToken);
        var hasButtonBefore = settings.Current.HasModifyTabButton;
        settings.Update(current => current with { DecimalDigitCount = 2 });

        // Assert
        await Assert.That(savedText).IsEqualTo("""{ "theme": "dark" }""");
        await Assert.That(hasButtonBefore).IsTrue();
        await Assert.That(settings.Current).IsEqualTo(new GeneralSettings { Theme = WindowTheme.Dark, HasModifyTabButton = true, DecimalDigitCount = 2 });
        await Assert.That((string?)(await ReadFieldsAsync(desktop, cancellationToken))["theme"]).IsEqualTo("dark");
        await Assert.That(Directory.GetFiles(Path.GetDirectoryName(GetPath(desktop, "2027"))!, "*.tmp")).IsEmpty();
    }

    [Test]
    public async Task Current_DamagedFile_WritesWarningToLog(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => WriteFile(desktop, "{ damaged"));

        // Act
        await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        var log = ReadLog(desktop);

        await Assert.That(log).Contains($"[Warning] RevitLookup.Desktop.Settings.SettingsFile: Settings {GetPath(desktop, "2027")} could not be parsed; the window replaces the file");
        await Assert.That(log).Contains("System.Text.Json.JsonReaderException");
    }

    private static string ReadLog(ConnectedDesktop desktop)
    {
        if (Directory.Exists(Path.Combine(desktop.Folders.LocalPath, "Logs")) && Directory.GetFiles(Path.Combine(desktop.Folders.LocalPath, "Logs")) is [var logPath])
        {
            using var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);

            return reader.ReadToEnd();
        }

        return "";
    }

    private static void WriteFile(ConnectedDesktop desktop, string text)
    {
        var path = GetPath(desktop, "2027");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static async Task<JsonObject> ReadFieldsAsync(ConnectedDesktop desktop, CancellationToken cancellationToken, string revitVersion = "2027")
    {
        return JsonNode.Parse(await File.ReadAllTextAsync(GetPath(desktop, revitVersion), cancellationToken))!.AsObject();
    }

    private static string GetPath(ConnectedDesktop desktop, string revitVersion)
    {
        return Path.Combine(desktop.Folders.RoamingPath, revitVersion, "Settings", "General.json");
    }
}
