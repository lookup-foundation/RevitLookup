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

using RevitLookup.Inspection.Objects;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class LinkedDocumentTests : ContractsTest
{
    private readonly string _linkPath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.rvt");

    [Before(Test)]
    public void SaveLinkedDocument()
    {
        var linkedDocument = UiApplication.Application.NewProjectDocument(UnitSystem.Metric);
        linkedDocument.SaveAs(_linkPath);
        linkedDocument.Close(saveModified: false);
    }

    [After(Test)]
    public void DeleteLinkedDocument()
    {
        File.Delete(_linkPath);
    }

    [Test]
    public async Task Open_LinkedElement_HasThePathThroughItsLink(CancellationToken cancellationToken)
    {
        // Arrange
        var link = CreateLink();
        var informationId = link.GetLinkDocument().ProjectInformation.Id.ToInt64();
        var linkPath = $"{link.Id.ToInt64()}.GetLinkDocument()";

        // Act
        var document = await OpenAsync(linkPath, cancellationToken);
        var information = await OpenAsync($"{linkPath}.ProjectInformation", cancellationToken);
        var openInformation = await OpenAsync(information.Path, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(document.Path).IsEqualTo(linkPath);
            await Assert.That(information.Path).IsEqualTo($"{linkPath}.{informationId}");
            await Assert.That(openInformation.Element).IsEqualTo(information.Element);
        }
    }

    private RevitLinkInstance CreateLink()
    {
        using var transaction = new Transaction(Document, "Link the document");
        transaction.Start();
        var linkPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(_linkPath);
        var linkType = RevitLinkType.Create(Document, linkPath, new RevitLinkOptions(relative: false));
        var link = RevitLinkInstance.Create(Document, linkType.ElementId);
        transaction.Commit();

        return link;
    }
}
