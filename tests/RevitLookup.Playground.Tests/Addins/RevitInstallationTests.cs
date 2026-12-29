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

using RevitLookup.Playground.Addins;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.Addins;

internal sealed class RevitInstallationTests
{
    private readonly DirectoryInfo _programs = Directory.CreateTempSubdirectory("RevitLookup.Playground.Tests.");

    [After(Test)]
    public void DeletePrograms()
    {
        _programs.Delete(recursive: true);
    }

    [Test]
    public async Task FindAll_InstalledVersions_AreInAscendingOrder()
    {
        // Arrange
        InstallRevit("Revit 2027");
        InstallRevit("Revit 2021");
        InstallRevit("Revit 2024");

        // Act
        var installations = RevitInstallation.FindAll(_programs.FullName);

        // Assert
        await Assert.That(installations).IsEquivalentTo(
        [
            new RevitInstallation { Version = 2021, Configuration = "Debug.R21" },
            new RevitInstallation { Version = 2024, Configuration = "Debug.R24" },
            new RevitInstallation { Version = 2027, Configuration = "Debug.R27" }
        ], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("Revit 2020")]
    [Arguments("Revit 2028")]
    [Arguments("Revit Content Libraries 2027")]
    [Arguments("Revit 2027 Preview")]
    [Arguments("AutoCAD 2027")]
    public async Task FindAll_UnsupportedProgram_IsNotInList(string folderName)
    {
        // Arrange
        InstallRevit(folderName);

        // Act
        var installations = RevitInstallation.FindAll(_programs.FullName);

        // Assert
        await Assert.That(installations).IsEmpty();
    }

    [Test]
    public async Task FindAll_FolderWithoutExecutable_IsNotInList()
    {
        // Arrange
        _programs.CreateSubdirectory(Path.Combine("Autodesk", "Revit 2027"));

        // Act
        var installations = RevitInstallation.FindAll(_programs.FullName);

        // Assert
        await Assert.That(installations).IsEmpty();
    }

    [Test]
    public async Task FindAll_ComputerWithoutAutodeskFolder_IsEmpty()
    {
        await Assert.That(RevitInstallation.FindAll(_programs.FullName)).IsEmpty();
    }

    private void InstallRevit(string folderName)
    {
        var folder = _programs.CreateSubdirectory(Path.Combine("Autodesk", folderName));
        File.WriteAllBytes(Path.Combine(folder.FullName, "Revit.exe"), []);
    }
}
