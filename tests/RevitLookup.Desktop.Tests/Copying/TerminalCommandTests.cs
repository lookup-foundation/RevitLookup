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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Copying;

namespace RevitLookup.Desktop.Tests.Copying;

internal sealed class TerminalCommandTests
{
    [Test]
    [Arguments("850211", "850211")]
    [Arguments("850211.BoundingBox[\"Active view\"]", "850211.BoundingBox['Active view']")]
    [Arguments("850211.Parameters[\"Owner's mark\"]", "850211.Parameters['Owner\\'s mark']")]
    [Arguments("850211.Parameters[\"Size 1/2\\\"\"]", "850211.Parameters['Size 1/2\\\"\"']")]
    [Arguments("850211.Parameters[\"Cost $total\"]", "850211.Parameters['Cost `$total']")]
    [Arguments("850211.Parameters[\"Folder \\\\ `file`\"]", "850211.Parameters['Folder \\\\ ``file``']")]
    [Arguments("850211.Parameters[\"\u201CMain\u201D wall\"]", "850211.Parameters['\u201C\u201CMain\u201D\u201D wall']")]
    public async Task Create_Path_IsStringOfPowerShellWithSamePath(string path, string expectedText)
    {
        // Act
        var command = TerminalCommand.Create([path]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(command).IsEqualTo($"revitlookup get \"{expectedText}\"");
            await Assert.That(InspectionPath.Normalize(ReadString(expectedText))).IsEqualTo(path).Because("PowerShell 7.3 passes the string to the program without a change");
            await Assert.That(InspectionPath.Normalize(ReadString(expectedText).Replace("\\\"", "\""))).IsEqualTo(path).Because("in Windows PowerShell, the program reads a backslash with a quotation mark as a quotation mark");
        }
    }

    [Test]
    public async Task Create_SeveralPaths_IsOneCommand()
    {
        // Act
        var command = TerminalCommand.Create(["850211.Width", "850211.WallType"]);

        // Assert
        await Assert.That(command).IsEqualTo("revitlookup get \"850211.Width\" \"850211.WallType\"");
    }

    // A doubled quotation mark and a character after a backtick are one character in PowerShell
    private static string ReadString(string text)
    {
        var characters = new List<char>();
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] is '`' or '"' or '\u201C' or '\u201D')
            {
                index++;
            }

            characters.Add(text[index]);
        }

        return string.Concat(characters);
    }
}
