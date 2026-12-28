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

using LookupEngine.Abstractions.Enums;

namespace RevitLookup.Descriptors.Tests.Documents;

internal sealed class RevitLinkTypeDescriptorTests : DocumentTest
{
    private readonly string _linkPath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.rvt");

    [Before(Test)]
    public void SaveLinkedDocument()
    {
        var linkedDocument = Application.NewProjectDocument(UnitSystem.Metric);
        linkedDocument.SaveAs(_linkPath);
        linkedDocument.Close(saveModified: false);
    }

    [After(Test)]
    public void DeleteLinkedDocument()
    {
        File.Delete(_linkPath);
    }

    [Test]
    public async Task Decompose_LinkType_DisablesRevertOfLocalUnload()
    {
        // Arrange
        var linkPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(_linkPath);
        var linkTypeId = Change(() => RevitLinkType.Create(Document, linkPath, new RevitLinkOptions(relative: false)).ElementId);

        // Act
        var decomposition = Decompose(Document.GetElement(linkTypeId));

        // Assert
        await Assert.That(decomposition.GetMember(nameof(RevitLinkType.RevertLocalUnloadStatus)).State).IsEqualTo(MemberState.Disabled);
    }
}
