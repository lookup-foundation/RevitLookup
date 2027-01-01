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
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.ServiceDefaults.Folders;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Settings;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SettingsTransferTests : IDisposable
{
    private readonly ProductFolderOptions _folders;
    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Tests", Guid.NewGuid().ToString("N"));

    public SettingsTransferTests()
    {
        _folders = new ProductFolderOptions { RoamingDataPath = Path.Combine(_path, "Roaming"), LocalDataPath = Path.Combine(_path, "Local") };
    }

    public void Dispose()
    {
        Directory.Delete(_path, recursive: true);
    }

    [Test]
    [Arguments("2026 2, 2025 3", 1)]
    [Arguments("2028 3, 2026 2", 0)]
    [Arguments("2025 1, 2028 1, 2026 1", 1)]
    public async Task Start_SettingsOfSeveralVersions_CopiesLatestChange(string sources, int expectedIndex, CancellationToken cancellationToken)
    {
        // Arrange
        foreach (var (index, source) in sources.Split(", ").Index())
        {
            var parts = source.Split(' ');
            var day = int.Parse(parts[1]);

            await WriteAsync(int.Parse(parts[0]), "General.json", $$"""{ "decimalDigitCount": {{index}} }""", cancellationToken, day);
        }

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop).DecimalDigitCount).IsEqualTo(expectedIndex);
    }

    [Test]
    [Arguments("General.json", WindowTheme.Light)]
    [Arguments("Geometry.json", WindowTheme.Light)]
    [Arguments("MemberList.json", WindowTheme.Light)]
    [Arguments("BottomPanel.json", WindowTheme.Dark)]
    [Arguments("Comparison.json", WindowTheme.Dark)]
    [Arguments("Details.json", WindowTheme.Dark)]
    [Arguments("Events.json", WindowTheme.Dark)]
    [Arguments("PinnedMembers.json", WindowTheme.Dark)]
    [Arguments("Window.json", WindowTheme.Dark)]
    public async Task Start_LaterFileInOneFolder_ComparesOnlySettings(string fileName, WindowTheme expectedTheme, CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "General.json", """{ "theme": "dark" }""", cancellationToken, day: 2);
        await WriteAsync(2025, "General.json", """{ "theme": "light" }""", cancellationToken, day: 1);
        if (fileName is not "General.json")
        {
            await WriteAsync(2025, fileName, "{}", cancellationToken);
        }

        SetChangeTime(GetPath(2025, fileName), day: 3);

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop).Theme).IsEqualTo(expectedTheme);
    }

    [Test]
    public async Task Start_FoldersWithoutGeneralSettings_IgnoresThem(CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "Geometry.json", "{}", cancellationToken, day: 2);
        await WriteAsync(2025, "General.json", """{ "theme": "dark" }""", cancellationToken, day: 1);
        Directory.CreateDirectory(_folders.GetSettingsPath("2028"));

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop).Theme).IsEqualTo(WindowTheme.Dark);
    }

    [Test]
    public async Task Start_SettingsOfEarlierVersion_CopiesEachFileWithUnknownFields(CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "General.json", """{ "theme": "dark", "density": [1, 2] }""", cancellationToken);
        await WriteAsync(2026, "Geometry.json", """{ "solid": { "scalePercent": 200 } }""", cancellationToken);
        await WriteAsync(2026, "Later.json", """{ "field": 5 }""", cancellationToken);
        await WriteAsync(2026, "General.json.1.tmp", "{", cancellationToken);

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.ActualThemeVariant).IsEqualTo(ThemeVariant.Dark);
            await Assert.That((await ReadAsync(2027, "General.json", cancellationToken))["density"]!.ToJsonString()).IsEqualTo("[1,2]");
            await Assert.That(GetSettings<GeometrySettings>(desktop).Solid.ScalePercent).IsEqualTo(200);
            await Assert.That((int?)(await ReadAsync(2027, "Later.json", cancellationToken))["field"]).IsEqualTo(5);
            await Assert.That(File.Exists(GetPath(2027, "General.json.1.tmp"))).IsFalse();
            await Assert.That(desktop.ReadLog()).Contains($"Creating the settings of Revit 2027 from {Path.GetDirectoryName(GetPath(2026, "General.json"))}");
        }
    }

    [Test]
    [Arguments("General.json")]
    [Arguments("Geometry.json")]
    [Arguments("PinnedMembers.json")]
    public async Task Start_DamagedFileOfEarlierVersion_CopiesOtherFiles(string damagedFileName, CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "General.json", """{ "theme": "dark" }""", cancellationToken);
        await WriteAsync(2026, "Geometry.json", """{ "solid": { "scalePercent": 200 } }""", cancellationToken);
        await WriteAsync(2026, damagedFileName, """{ "theme": """, cancellationToken);

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.IsVisible).IsTrue();
            await Assert.That(GetSettings<GeneralSettings>(desktop).Theme).IsEqualTo(damagedFileName is "General.json" ? WindowTheme.System : WindowTheme.Dark);
            await Assert.That(GetSettings<GeometrySettings>(desktop).Solid.ScalePercent).IsEqualTo(damagedFileName is "Geometry.json" ? null : 200);
            await Assert.That(GetSettings<PinnedMembers>(desktop).Members).IsEmpty();
            await Assert.That(desktop.ReadLog()).Contains($"Settings {GetPath(2027, damagedFileName)} could not be parsed; the window replaces the file");
        }
    }

    [Test]
    public async Task Start_AfterReset_DoesNotRepeatTransfer(CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "General.json", """{ "theme": "dark" }""", cancellationToken);
        await WriteAsync(2026, "Geometry.json", """{ "solid": { "scalePercent": 200 } }""", cancellationToken);
        using (var desktop = await StartAsync(2027, cancellationToken))
        {
            desktop.GetService<SettingsFile<GeneralSettings>>().Update(static _ => new GeneralSettings());
            desktop.GetService<GeometryOptions>().Reset();
        }

        // Act
        using var nextDesktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(nextDesktop)).IsEqualTo(new GeneralSettings());
        await Assert.That(GetSettings<GeometrySettings>(nextDesktop)).IsEqualTo(new GeometrySettings());
    }

    [Test]
    [Arguments("")]
    [Arguments("{}")]
    public async Task Start_ExistingSettings_DoesNotTransfer(string text, CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "General.json", """{ "theme": "dark" }""", cancellationToken);
        await WriteAsync(2026, "Geometry.json", """{ "solid": { "scalePercent": 200 } }""", cancellationToken);
        await WriteAsync(2027, "General.json", text, cancellationToken);

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings());
        await Assert.That(GetSettings<GeometrySettings>(desktop)).IsEqualTo(new GeometrySettings());
    }

    [Test]
    public async Task Start_SourceAfterStartWithDefaults_DoesNotTransfer(CancellationToken cancellationToken)
    {
        // Arrange
        using (await StartAsync(2027, cancellationToken))
        {
            await WriteAsync(2026, "General.json", """{ "theme": "dark" }""", cancellationToken);
        }

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings());
        await Assert.That(desktop.ReadLog()).DoesNotContain("Creating the settings");
    }

    [Test]
    public async Task Start_FileInAnotherProgram_RepeatsTransferAtNextStart(CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "Geometry.json", """{ "solid": { "scalePercent": 200 } }""", cancellationToken);
        await WriteAsync(2026, "General.json", """{ "theme": "dark" }""", cancellationToken);

        // Act
        await using (new FileStream(GetPath(2026, "Geometry.json"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            using var desktop = await StartAsync(2027, cancellationToken);
            desktop.GetService<SettingsFile<GeometrySettings>>().Update(static settings => settings with { Solid = settings.Solid with { ScalePercent = 300 } });

            // Assert
            await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings());
            await Assert.That(desktop.ReadLog()).Contains("Settings of Revit 2027 could not be created; the next start repeats the transfer").And.Contains("IOException");
        }

        // Act
        using var nextDesktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(nextDesktop).Theme).IsEqualTo(WindowTheme.Dark);
        await Assert.That(GetSettings<GeometrySettings>(nextDesktop).Solid.ScalePercent).IsEqualTo(300);
    }

    [Test]
    public async Task Start_FolderThatRefusesFiles_OpensWindowWithDefaults(CancellationToken cancellationToken)
    {
        // Arrange
        Directory.CreateDirectory(_path);
        await File.WriteAllTextAsync(_folders.RoamingDataPath, string.Empty, cancellationToken);

        // Act
        using var desktop = await StartAsync(2026, cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(window.IsVisible).IsTrue();
        await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings());
        await Assert.That(desktop.ReadLog()).Contains("Settings of Revit 2026 could not be created");
    }

    [Test]
    public async Task Update_AfterTransferFromEarlierVersion_ChangesOnlyItsVersion(CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "General.json", """{ "theme": "dark", "background": "blur" }""", cancellationToken);
        using var earlierDesktop = await StartAsync(2026, cancellationToken);
        using var desktop = await StartAsync(2027, cancellationToken);

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { Theme = WindowTheme.Light });
        earlierDesktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { Background = WindowBackground.Mica });

        // Assert
        var earlierFields = await ReadAsync(2026, "General.json", cancellationToken);
        var fields = await ReadAsync(2027, "General.json", cancellationToken);

        using (Assert.Multiple())
        {
            await Assert.That((string?)earlierFields["theme"]).IsEqualTo("dark");
            await Assert.That((string?)earlierFields["background"]).IsEqualTo("mica");
            await Assert.That((string?)fields["theme"]).IsEqualTo("light");
            await Assert.That((string?)fields["background"]).IsEqualTo("blur");
        }
    }

    private Task<ConnectedDesktop> StartAsync(int revitVersion, CancellationToken cancellationToken)
    {
        return ConnectedDesktop.StartAsync(cancellationToken, revitVersion, folders: _folders);
    }

    private static TSettings GetSettings<TSettings>(ConnectedDesktop desktop) where TSettings : class, new()
    {
        return desktop.GetService<SettingsFile<TSettings>>().Current;
    }

    private string GetPath(int revitVersion, string fileName)
    {
        return Path.Combine(_folders.GetSettingsPath($"{revitVersion}"), fileName);
    }

    private async Task WriteAsync(int revitVersion, string fileName, string text, CancellationToken cancellationToken, int day = 1)
    {
        var path = GetPath(revitVersion, fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, text, cancellationToken);
        SetChangeTime(path, day);
    }

    private static void SetChangeTime(string path, int day)
    {
        File.SetLastWriteTimeUtc(path, new DateTime(2026, 1, day, 0, 0, 0, DateTimeKind.Utc));
    }

    private async Task<JsonObject> ReadAsync(int revitVersion, string fileName, CancellationToken cancellationToken)
    {
        return JsonNode.Parse(await File.ReadAllTextAsync(GetPath(revitVersion, fileName), cancellationToken))!.AsObject();
    }
}
