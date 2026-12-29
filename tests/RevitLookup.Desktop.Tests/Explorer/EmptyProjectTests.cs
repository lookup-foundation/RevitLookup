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

using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Explorer;

/// <summary>
///     Checks the window with a project that contains only the content of a template.
/// </summary>
[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class EmptyProjectTests
{
    [Test]
    public async Task Open_EmptyProject_ShowsLevelsViewsAndMaterialsInTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, modelSize: ModelSize.Empty);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var names = window.FindRows().Select(static row => row.Name).ToArray();

        // Assert
        await Assert.That(names).Contains("Levels").And.Contains("Views").And.Contains("Materials");
        await Assert.That(names).DoesNotContain("Walls");
    }

    [Test]
    [Arguments(true, "Autodesk.Revit.DB.ViewPlan")]
    [Arguments(false, "Autodesk.Revit.DB.Document")]
    public async Task Open_ActiveViewOrDocument_ShowsMembers(bool isView, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, modelSize: ModelSize.Empty);
        var document = desktop.Addin.Revit.Session.Document!;
        SampleObject item = isView ? document.ActiveView : document;

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, item);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.OpenedObject!.Type).IsEqualTo(expectedType);
        await Assert.That(window.Members).IsNotEmpty();
    }

    [Test]
    [Arguments("Level 2", false)]
    [Arguments("Door", true)]
    public async Task Search_EmptyProject_FindsOnlyExistingObjects(string text, bool hasNoMatches, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, modelSize: ModelSize.Empty);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        await window.SearchAsync(text, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.HasNoMatches).IsEqualTo(hasNoMatches);
        await Assert.That(window.FindRows().Any(row => row.Name == text)).IsEqualTo(!hasNoMatches);
    }
}
