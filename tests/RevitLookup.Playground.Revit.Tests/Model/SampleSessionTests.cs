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
using RevitLookup.Playground.Revit.Model.Session;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Model;

internal sealed class SampleSessionTests
{
    private const string FirstFile = "Snowdon Towers Sample Architectural.rvt";
    private const string SecondFile = "Riverside Office Tower.rvt";

    private readonly SampleSession _session = new(2027);

    [Test]
    public async Task OpenDocument_EachSize_HasNextNameAndIsActive()
    {
        // Act
        ModelSize[] sizes = [ModelSize.Medium, ModelSize.Empty, ModelSize.Empty, ModelSize.Medium];
        var documents = sizes.Select(size => (Document: _session.OpenDocument(size), _session.ActiveDocument)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_session.Documents.Select(static document => document.Name)).IsEquivalentTo([FirstFile, "Project1", "Project2", SecondFile], CollectionOrdering.Matching);
            await Assert.That(_session.Documents.Select(static document => document.Id).Distinct()).Count().IsEqualTo(4);
            await Assert.That(documents).All(static item => item.Document == item.ActiveDocument);
        }
    }

    [Test]
    public async Task OpenDocument_NameOfClosedProject_IsUsedAgain()
    {
        // Arrange
        var firstProject = _session.OpenDocument(ModelSize.Empty);
        _session.OpenDocument(ModelSize.Empty);

        // Act
        _session.CloseDocument(firstProject);
        var project = _session.OpenDocument(ModelSize.Empty);

        // Assert
        await Assert.That(project.Name).IsEqualTo("Project1");
        await Assert.That(project.Id).IsNotEqualTo(firstProject.Id);
    }

    [Test]
    public async Task CloseDocument_ActiveProject_ActivatesLastOpened()
    {
        // Arrange
        var projects = Enumerable.Range(0, 3).Select(_ => _session.OpenDocument(ModelSize.Empty)).ToArray();
        _session.ActiveDocument = projects[1];

        // Act
        _session.CloseDocument(projects[0]);
        var activeAfterOtherClosed = _session.ActiveDocument;
        _session.CloseDocument(projects[1]);
        var activeAfterActiveClosed = _session.ActiveDocument;
        _session.CloseDocument(projects[2]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(activeAfterOtherClosed).IsSameReferenceAs(projects[1]);
            await Assert.That(activeAfterActiveClosed).IsSameReferenceAs(projects[2]);
            await Assert.That(_session.ActiveDocument).IsNull();
            await Assert.That(_session.Documents).IsEmpty();
        }
    }
}
