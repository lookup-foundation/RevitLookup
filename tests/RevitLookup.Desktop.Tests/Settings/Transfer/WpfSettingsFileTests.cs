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
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Settings.Transfer;

namespace RevitLookup.Desktop.Tests.Settings.Transfer;

internal sealed class WpfSettingsFileTests : IDisposable
{
    private static readonly byte[][] DamagedParts = [[0xFF], [0x00], "\""u8.ToArray(), "}"u8.ToArray(), "\\ud800"u8.ToArray()];

    private readonly WpfFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Test]
    public async Task Read_FileThatEndsAtEachPosition_ReturnsValuesBeforeEnd()
    {
        // Arrange
        var text = WpfFolder.ReadSample(2026, "Visualization.json");
        var transparencyEnd = text.IndexOf("\"Transparency\": 30,", StringComparison.Ordinal) + "\"Transparency\": 30,".Length;

        // Act
        var unexpectedNumbers = new List<(int Length, double? Number)>();
        for (var length = 0; length < text.Length; length++)
        {
            var number = Read(text[..length]).FindNumber("BoundingBoxSettings.Transparency");
            if (number != (length < transparencyEnd ? null : 30))
            {
                unexpectedNumbers.Add((length, number));
            }
        }

        // Assert
        await Assert.That(unexpectedNumbers).IsEmpty();
    }

    [Test]
    public async Task Read_DamageAtEachPosition_ConvertsRemainingValues()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(WpfFolder.ReadSample(2026, "Application.json"));
        var path = _folder.GetPath(2026, "Application.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Act and Assert
        foreach (var damagedPart in DamagedParts)
        {
            for (var position = 0; position < content.Length; position++)
            {
                await File.WriteAllBytesAsync(path, [..content[..position], ..damagedPart, ..content[position..]]);
                var file = WpfSettingsFile.Read(path, NullLogger.Instance);

                await Assert.That(() => WpfSettingsConverter.ConvertGeneral(file)).ThrowsNothing();
                await Assert.That(() => WpfSettingsConverter.ConvertPlacement(file)).ThrowsNothing();
            }
        }
    }

    [Test]
    [Arguments("utf-8")]
    [Arguments("utf-16")]
    public async Task Read_FileWithByteOrderMark_ReturnsValues(string encodingName)
    {
        // Arrange
        var path = _folder.GetPath(2026, "Application.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, WpfFolder.ReadSample(2026, "Application.json"), Encoding.GetEncoding(encodingName));

        // Act
        var file = WpfSettingsFile.Read(path, NullLogger.Instance);

        // Assert
        await Assert.That(file.FindNumber("WindowWidth")).IsEqualTo(1310.4);
    }

    [Test]
    [Arguments("null")]
    [Arguments("[]")]
    [Arguments("5")]
    [Arguments("{}")]
    [Arguments("""{ "BoundingBoxSettings": null, "FaceSettings": 5, "MeshSettings": [], "SolidSettings": { "Transparency": null, "Scale": [175], "ShowFace": {} } }""")]
    public async Task Read_OtherStructure_ConvertsToDefaults(string text)
    {
        // Act
        var settings = WpfSettingsConverter.ConvertGeometry(Read(text));

        // Assert
        await Assert.That(settings).IsEqualTo(new GeometrySettings());
    }

    [Test]
    [Arguments("NaN")]
    [Arguments("Infinity")]
    [Arguments("30 %")]
    public async Task FindNumber_TextWithoutNumber_ReturnsNull(string text)
    {
        // Act
        var number = Read($$"""{ "Scale": "{{text}}" }""").FindNumber("Scale");

        // Assert
        await Assert.That(number).IsNull();
    }

    [Test]
    public async Task Read_FileOpenInAnotherProgram_ReturnsValues()
    {
        // Arrange
        var path = _folder.Write(2026, "Application.json", """{ "UseModifyTab": true }""");
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);

        // Act
        var file = WpfSettingsFile.Read(path, NullLogger.Instance);

        // Assert
        await Assert.That(file.FindSwitch("UseModifyTab")).IsTrue();
    }

    private WpfSettingsFile Read(string text)
    {
        return WpfSettingsFile.Read(_folder.Write(2027, "Test.json", text), NullLogger.Instance);
    }
}
