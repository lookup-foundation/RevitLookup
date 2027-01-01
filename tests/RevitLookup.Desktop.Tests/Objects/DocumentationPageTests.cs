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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Tests.Objects;

internal sealed class DocumentationPageTests
{
    // The numbers are the names of the pages of Autodesk, for example https://help.autodesk.com/cloudhelp/2027/ENU/Revit-API-MainReference/files/html/b8ebbd5d-b4ec-e98d-f16c-edcca14f921d.htm
    [Test]
    [Arguments("Autodesk.Revit.DB.Wall", "Width", MemberKind.Property, null, "https://www.revitapidocs.com/2027/b8ebbd5d-b4ec-e98d-f16c-edcca14f921d.htm")]
    [Arguments("Autodesk.Revit.DB.Element", "BoundingBox", MemberKind.Property, "Autodesk.Revit.DB.View", "https://www.revitapidocs.com/2027/def2f9f2-b23a-bcea-43a3-e6de41b014c8.htm")]
    [Arguments("Autodesk.Revit.DB.Element", "GetMaterialIds", MemberKind.Method, "System.Boolean", "https://www.revitapidocs.com/2027/6011352e-151b-b8ac-14cc-45970f2fe5ad.htm")]
    [Arguments("Autodesk.Revit.DB.Document", "Delete", MemberKind.Method, "System.Collections.Generic.ICollection`1[Autodesk.Revit.DB.ElementId]", "https://www.revitapidocs.com/2027/f4ce9113-b164-954e-5025-7b4edbdcc07d.htm")]
    [Arguments("Autodesk.Revit.DB.Parameter", "SetMultiple", MemberKind.Method, "System.Collections.Generic.IList`1[System.Tuple`2[Autodesk.Revit.DB.Parameter,Autodesk.Revit.DB.ParameterValue]]", "https://www.revitapidocs.com/2027/504f16ac-3842-d16f-3557-22fd787474c1.htm")]
    [Arguments("Autodesk.Revit.DB.DirectContext3D.DrawContext", "GetOverrideTransparency", MemberKind.Method, "System.Double&", "https://www.revitapidocs.com/2027/bded077c-4190-fddb-ec44-558a55baec01.htm")]
    [Arguments("Autodesk.Revit.ApplicationServices.Application", "CreateInstanceWithInternalExtendedApiServices", MemberKind.Method, "System.Object[]", "https://www.revitapidocs.com/2027/50cccedc-bf43-67bd-408e-fb465344fed9.htm")]
    [Arguments("Autodesk.Revit.DB.Document", "ViewPrinted", MemberKind.Event, null, "https://www.revitapidocs.com/2027/ace39293-a976-d22b-4798-42bb8e82b307.htm")]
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
