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

using RevitLookup.Desktop.Appearance;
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
                                                                     "decimalDigitCount": null
                                                                   }
                                                                   """.ReplaceLineEndings("\n"));
    }

    [Test]
    [Arguments("""{ "theme": "light" }""", WindowTheme.Light)]
    [Arguments("""{ "theme": "sepia", "isAboveRevit": true }""", WindowTheme.UnknownFutureValue)]
    [Arguments("""{ "theme": """, WindowTheme.System)]
    [Arguments("", WindowTheme.System)]
    [Arguments("null", WindowTheme.System)]
    public async Task Current_FileOfAnotherVersion_OpensWindow(string text, WindowTheme expectedTheme, CancellationToken cancellationToken)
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
    public async Task Current_DamagedFile_WritesWarningToLog(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => WriteFile(desktop, "{ damaged"));

        // Act
        await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        var logPath = Directory.GetFiles(Path.Combine(desktop.Folders.LocalPath, "Logs")).Single();
        await using var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        var log = await reader.ReadToEndAsync(cancellationToken);

        await Assert.That(log).Contains($"[Warning] RevitLookup.Desktop.Settings.SettingsFile: Settings {GetPath(desktop, "2027")} could not be read; the defaults apply");
    }

    private static void WriteFile(ConnectedDesktop desktop, string text)
    {
        var path = GetPath(desktop, "2027");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static string GetPath(ConnectedDesktop desktop, string revitVersion)
    {
        return Path.Combine(desktop.Folders.RoamingPath, revitVersion, "Settings", "General.json");
    }
}
