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
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Settings.Transfer;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SettingsTransferTests : IDisposable
{
    private readonly WpfFolder _wpf = new();

    public void Dispose()
    {
        _wpf.Dispose();
    }

    [Test]
    public async Task Start_WpfSettingsWithDarkTheme_OpensDarkWindow(CancellationToken cancellationToken)
    {
        // Arrange
        _wpf.AddSample(2026);

        // Act
        using var desktop = await StartAsync(2026, cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.ActualThemeVariant).IsEqualTo(ThemeVariant.Dark);
            await Assert.That(window.Width).IsEqualTo(1310.4).Within(1);
            await Assert.That(window.Height).IsEqualTo(742.4).Within(1);
            await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings { Theme = WindowTheme.Dark, Background = WindowBackground.Blur, IsWindowSizeRemembered = true, HasModifyTabButton = true });
            await Assert.That(GetSettings<GeometrySettings>(desktop).Solid.ScalePercent).IsEqualTo(175);
            await Assert.That(desktop.ReadLog()).Contains($"Creating the settings of Revit 2026 from {Path.GetDirectoryName(_wpf.GetPath(2026, "Application.json"))}").And.DoesNotContain("could not");
        }
    }

    [Test]
    public async Task Start_WpfSettingsOfRevitWithoutThemes_OpensLightWindow(CancellationToken cancellationToken)
    {
        // Arrange
        _wpf.AddSample(2023);

        // Act
        using var desktop = await StartAsync(2023, cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.ActualThemeVariant).IsEqualTo(ThemeVariant.Light);
            await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings { Theme = WindowTheme.Light, Background = WindowBackground.Acrylic });
            await Assert.That(desktop.ReadLog()).DoesNotContain("could not");
        }
    }

    [Test]
    [Arguments("wpf 2027, 2026, 2025, wpf 2026, wpf 2025", WindowBackground.Mica, 0)]
    [Arguments("2026, 2025, wpf 2026, wpf 2025", WindowBackground.Solid, 6)]
    [Arguments("2025, 2021, wpf 2026", WindowBackground.Solid, 5)]
    [Arguments("2028, 2021, wpf 2026", WindowBackground.Solid, 1)]
    [Arguments("2028, wpf 2028, wpf 2026, wpf 2025", WindowBackground.Acrylic, 0)]
    [Arguments("wpf 2025, wpf 2023", WindowBackground.Blur, 0)]
    [Arguments("2028, wpf 2028", WindowBackground.Solid, 0)]
    [Arguments("", WindowBackground.Solid, 0)]
    public async Task Start_SeveralSources_UsesFirstOne(string sources, WindowBackground expectedBackground, int expectedDigitCount, CancellationToken cancellationToken)
    {
        // Arrange
        Dictionary<int, string> wpfBackgrounds = new() { [2028] = "None", [2027] = "Mica", [2026] = "Acrylic", [2025] = "Tabbed", [2023] = "Mica" };
        foreach (var source in sources.Split(", ", StringSplitOptions.RemoveEmptyEntries))
        {
            var version = int.Parse(source[^4..]);
            if (source.StartsWith("wpf", StringComparison.Ordinal))
            {
                _wpf.Write(version, "Application.json", $$"""{ "Background": "{{wpfBackgrounds[version]}}" }""");
            }
            else
            {
                await WriteAsync(version, "General.json", $$"""{ "decimalDigitCount": {{version % 10}} }""", cancellationToken);
            }
        }

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings { Background = expectedBackground, DecimalDigitCount = expectedDigitCount == 0 ? null : expectedDigitCount });
    }

    [Test]
    public async Task Start_FoldersWithoutSettings_IgnoresThem(CancellationToken cancellationToken)
    {
        // Arrange
        await WriteAsync(2026, "Events.json", "{}", cancellationToken);
        Directory.CreateDirectory(Path.Combine(_wpf.Path, "2027", "Settings"));
        Directory.CreateDirectory(Path.Combine(_wpf.Path, "Logs"));
        _wpf.Write(2025, "Application.json", """{ "Theme": "Dark" }""");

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
        var isGeneralDamaged = damagedFileName is "General.json";

        using (Assert.Multiple())
        {
            await Assert.That(window.IsVisible).IsTrue();
            await Assert.That(GetSettings<GeneralSettings>(desktop).Theme).IsEqualTo(isGeneralDamaged ? WindowTheme.System : WindowTheme.Dark);
            await Assert.That(GetSettings<GeometrySettings>(desktop).Solid.ScalePercent).IsEqualTo(isGeneralDamaged ? 200 : null);
            await Assert.That(desktop.ReadLog()).Contains($"Settings {GetPath(2026, damagedFileName)} could not be copied").And.Contains("JsonReaderException");
        }
    }

    [Test]
    public async Task Start_DamagedWpfSettings_ConvertsReadableValuesAndLogsReason(CancellationToken cancellationToken)
    {
        // Arrange
        _wpf.AddSample(2026);
        var applicationPath = _wpf.Write(2026, "Application.json", """{ "Theme": "Dark", "Background": 7, "UseModifyTab": true, "UseSize""");
        var visualizationPath = _wpf.Write(2026, "Visualization.json", "");

        // Act
        using var desktop = await StartAsync(2026, cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.ActualThemeVariant).IsEqualTo(ThemeVariant.Dark);
            await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings { Theme = WindowTheme.Dark, HasModifyTabButton = true });
            await Assert.That(GetSettings<GeometrySettings>(desktop)).IsEqualTo(new GeometrySettings());
            await Assert.That(desktop.ReadLog())
                .Contains($"Settings {applicationPath} could not be parsed after 3 values").And
                .Contains($"Value 7 of Background could not be converted from the settings {applicationPath}").And
                .Contains($"Settings {visualizationPath} could not be parsed after 0 values").And
                .Contains("JsonReaderException");
        }
    }

    [Test]
    public async Task Start_MissingWpfFile_ConvertsOtherFileAndLogsReason(CancellationToken cancellationToken)
    {
        // Arrange
        _wpf.AddSample(2026);
        File.Delete(_wpf.GetPath(2026, "Application.json"));

        // Act
        using var desktop = await StartAsync(2026, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings());
        await Assert.That(GetSettings<GeometrySettings>(desktop).Solid.ScalePercent).IsEqualTo(175);
        await Assert.That(desktop.ReadLog()).Contains($"Settings {_wpf.GetPath(2026, "Application.json")} could not be read").And.Contains("FileNotFoundException");
    }

    [Test]
    public async Task Start_AfterReset_DoesNotRepeatTransfer(CancellationToken cancellationToken)
    {
        // Arrange
        _wpf.AddSample(2026);
        using (var desktop = await StartAsync(2026, cancellationToken))
        {
            desktop.GetService<SettingsFile<GeneralSettings>>().Update(static _ => new GeneralSettings());
            desktop.GetService<GeometryOptions>().Reset();
        }

        // Act
        using var nextDesktop = await StartAsync(2026, cancellationToken);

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
        _wpf.AddSample(2026);
        await WriteAsync(2026, "General.json", text, cancellationToken);

        // Act
        using var desktop = await StartAsync(2026, cancellationToken);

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
            _wpf.AddSample(2026, revitVersion: 2027);
        }

        // Act
        using var desktop = await StartAsync(2027, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop)).IsEqualTo(new GeneralSettings());
        await Assert.That(desktop.ReadLog()).DoesNotContain("Creating the settings");
    }

    [Test]
    public async Task Start_InterruptedTransfer_CompletesIt(CancellationToken cancellationToken)
    {
        // Arrange
        _wpf.AddSample(2026);
        await WriteAsync(2026, "Geometry.json", """{ "solid": { "scalePercent": 300 } }""", cancellationToken);

        // Act
        using var desktop = await StartAsync(2026, cancellationToken);

        // Assert
        await Assert.That(GetSettings<GeneralSettings>(desktop).Theme).IsEqualTo(WindowTheme.Dark);
        await Assert.That(GetSettings<GeometrySettings>(desktop).Solid.ScalePercent).IsEqualTo(300);
    }

    [Test]
    public async Task Start_FolderThatRefusesFiles_OpensWindowWithDefaults(CancellationToken cancellationToken)
    {
        // Arrange
        _wpf.AddSample(2026);
        await File.WriteAllTextAsync(_wpf.Folders.RoamingPath, "", cancellationToken);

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
        _wpf.AddSample(2026);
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

    [Test]
    public async Task Start_WpfSettings_PreservesTheirContentAndTime(CancellationToken cancellationToken)
    {
        // Arrange
        _wpf.AddSample(2023);
        _wpf.AddSample(2026);
        _wpf.Write(2026, "Visualization.json", "{");
        foreach (var path in Directory.GetFileSystemEntries(_wpf.Path, "*", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));
        }

        var previousFiles = _wpf.ReadFiles();

        // Act
        foreach (var version in (int[])[2023, 2026, 2027])
        {
            using var desktop = await StartAsync(version, cancellationToken);
            await desktop.RequestWindowAsync(cancellationToken);
            desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { IsAboveRevit = false });
        }

        // Assert
        await Assert.That(previousFiles.Count(static file => file.Path.EndsWith(".json", StringComparison.Ordinal))).IsEqualTo(6);
        await Assert.That(_wpf.ReadFiles()).IsEquivalentTo(previousFiles);
    }

    private Task<ConnectedDesktop> StartAsync(int revitVersion, CancellationToken cancellationToken)
    {
        return ConnectedDesktop.StartAsync(cancellationToken, revitVersion, folders: _wpf.Folders);
    }

    private static TSettings GetSettings<TSettings>(ConnectedDesktop desktop) where TSettings : class, new()
    {
        return desktop.GetService<SettingsFile<TSettings>>().Current;
    }

    private string GetPath(int revitVersion, string fileName)
    {
        return Path.Combine(_wpf.Folders.RoamingPath, $"{revitVersion}", "Settings", fileName);
    }

    private async Task WriteAsync(int revitVersion, string fileName, string text, CancellationToken cancellationToken)
    {
        var path = GetPath(revitVersion, fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, text, cancellationToken);
    }

    private async Task<JsonObject> ReadAsync(int revitVersion, string fileName, CancellationToken cancellationToken)
    {
        return JsonNode.Parse(await File.ReadAllTextAsync(GetPath(revitVersion, fileName), cancellationToken))!.AsObject();
    }
}
