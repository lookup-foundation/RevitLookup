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

using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Tests.Model.Elements;

internal sealed class SampleProjectTests
{
    [Test]
    [Arguments(ModelSize.Empty, 1, "Project1")]
    [Arguments(ModelSize.Empty, 12, "Project12")]
    [Arguments(ModelSize.Medium, 1, "Snowdon Towers Sample Architectural.rvt")]
    [Arguments(ModelSize.Medium, 2, "Riverside Office Tower.rvt")]
    [Arguments(ModelSize.Large, 3, "Parkside Sports Hall.rvt")]
    public async Task Create_SizeAndNumber_ReturnsSameNameInEachRun(ModelSize size, int number, string expectedName)
    {
        // Act
        var project = SampleProject.Create(size, number);

        // Assert
        await Assert.That(project).IsEqualTo(new SampleProject(expectedName, size, number));
    }

    [Test]
    public async Task Create_ManyFiles_HaveDifferentNames()
    {
        // Act
        var names = Enumerable.Range(1, 1_000).Select(static number => SampleProject.Create(ModelSize.Medium, number).Name);

        // Assert
        await Assert.That(names).HasDistinctItems();
    }
}
