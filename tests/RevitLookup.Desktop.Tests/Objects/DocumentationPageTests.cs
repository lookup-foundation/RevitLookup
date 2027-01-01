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

using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Objects;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Objects;

internal sealed class DocumentationPageTests
{
    private const int LastRevitVersion = 2027;
    private const string SampleNamespace = "Autodesk.Revit.Samples.";

    [Test]
    [Arguments(2021)]
    [Arguments(2022)]
    [Arguments(2023)]
    [Arguments(2024)]
    [Arguments(2025)]
    [Arguments(2026)]
    [Arguments(LastRevitVersion)]
    [TestExecutor<SeparateThreadTestExecutor>]
    public async Task Find_MembersOfEmulatedModel_ReturnsPagesOfDocumentedMembers(int revitVersion, CancellationToken cancellationToken)
    {
        // Arrange
        using var walker = await ModelWalker.StartAsync(cancellationToken, revitVersion);
        var members = new HashSet<InspectedMember>();
        await walker.VisitAsync(rows =>
        {
            members.UnionWith(rows.OfType<MemberRow>().Select(member => member.Declaration));

            return Task.CompletedTask;
        }, cancellationToken);

        var reference = new RevitApiReference(revitVersion);
        var documentedPages = reference.DocumentationPaths
            .SelectMany(path => XDocument.Load(path).Descendants("member"))
            .Select(member => new Guid(MD5.HashData(Encoding.UTF8.GetBytes(member.Attribute("name")!.Value))).ToString())
            .ToHashSet();

        // Act
        // The reference also has pages for these two methods, but the file with the comments doesn't contain them
        var pages = members
            .Where(member => member.Name is not (nameof(IDisposable.Dispose) or nameof(GetHashCode)))
            .Where(member => !member.DeclaringType.StartsWith(SampleNamespace, StringComparison.Ordinal))
            .Where(member => revitVersion is LastRevitVersion || reference.HasMember(member.DeclaringType, member.Name)) // The sample classes have the members of the last version, and the previous ones lack some of them
            .Select(member => (Member: member, Address: DocumentationPage.Find(member, $"{revitVersion}")))
            .Where(page => page.Address?.Host is "www.revitapidocs.com")
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pages).IsNotEmpty();
            await Assert.That(pages.Where(page => !documentedPages.Contains(Path.GetFileNameWithoutExtension(page.Address!.AbsolutePath))).Select(page => $"{page.Member.DeclaringType}.{page.Member.Title}")).IsEmpty();
        }
    }

    // The numbers are the names of the pages of Autodesk, for example https://help.autodesk.com/cloudhelp/2027/ENU/Revit-API-MainReference/files/html/b8ebbd5d-b4ec-e98d-f16c-edcca14f921d.htm
    [Test]
    [Arguments("Autodesk.Revit.DB.Wall", "Width", MemberKind.Property, null, "https://www.revitapidocs.com/2027/b8ebbd5d-b4ec-e98d-f16c-edcca14f921d.htm")]
    [Arguments("Autodesk.Revit.DB.Element", "BoundingBox", MemberKind.Property, "Autodesk.Revit.DB.View", "https://www.revitapidocs.com/2027/def2f9f2-b23a-bcea-43a3-e6de41b014c8.htm")]
    [Arguments("Autodesk.Revit.DB.Element", "GetMaterialIds", MemberKind.Method, "System.Boolean", "https://www.revitapidocs.com/2027/6011352e-151b-b8ac-14cc-45970f2fe5ad.htm")]
    [Arguments("Autodesk.Revit.DB.Document", "Delete", MemberKind.Method, "System.Collections.Generic.ICollection`1[Autodesk.Revit.DB.ElementId]", "https://www.revitapidocs.com/2027/f4ce9113-b164-954e-5025-7b4edbdcc07d.htm")]
    [Arguments("System.String", "Length", MemberKind.Property, null, "https://learn.microsoft.com/dotnet/api/system.string.length")]
    [Arguments("System.Collections.Generic.List`1[Autodesk.Revit.DB.ElementId]", "Count", MemberKind.Property, null, "https://learn.microsoft.com/dotnet/api/system.collections.generic.list-1.count")]
    [Arguments("Autodesk.Windows.RibbonButton", "Size", MemberKind.Property, null, null)]
    [Arguments("Autodesk.Revit.DB.Element", "Mark", MemberKind.Parameter, null, null)]
    [Arguments("Autodesk.Revit.DB.Element", "GetFaces", MemberKind.Extension, null, null)]
    public async Task Find_Member_ReturnsAddressOfPage(string declaringType, string name, MemberKind kind, string? parameterType, string? expectedAddress)
    {
        // Arrange
        var member = new InspectedMember
        {
            Kind = kind,
            Name = name,
            DeclaringType = declaringType,
            ReturnType = "System.Object",
            CanWrite = false,
            Parameters = parameterType is null ? null : [new MemberParameter { Kind = ArgumentKind.Unsupported, Name = "value", Type = parameterType }],
            State = MemberState.Evaluated
        };

        // Act
        var address = DocumentationPage.Find(member, "2027");

        // Assert
        await Assert.That(address?.AbsoluteUri).IsEqualTo(expectedAddress);
    }

    [Test]
    public async Task Find_GenericMethod_ReturnsNull()
    {
        // Arrange
        var member = new InspectedMember { Kind = MemberKind.Method, Name = "GetNames", DeclaringType = "System.Enum", ReturnType = "System.String[]", CanWrite = false, TypeParameters = ["TEnum"], State = MemberState.ArgumentsRequired };

        // Act
        var address = DocumentationPage.Find(member, "2027");

        // Assert
        await Assert.That(address).IsNull();
    }

    [Test]
    [Arguments("Autodesk.Revit.DB.Wall", "https://www.revitapidocs.com/2021.1/b5891733-c602-12df-beab-da414b58d608.htm")]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.Element]", "https://learn.microsoft.com/dotnet/api/system.collections.generic.ilist-1")]
    [Arguments("UIFramework.RevitRibbonControl", null)]
    public async Task Find_Type_ReturnsAddressOfPage(string typeName, string? expectedAddress)
    {
        // Act
        var address = DocumentationPage.Find(typeName, "2021");

        // Assert
        await Assert.That(address?.AbsoluteUri).IsEqualTo(expectedAddress);
    }
}
