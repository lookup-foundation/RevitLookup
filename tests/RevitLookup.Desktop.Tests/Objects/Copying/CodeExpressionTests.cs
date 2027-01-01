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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Objects.Copying;

namespace RevitLookup.Desktop.Tests.Objects.Copying;

internal sealed class CodeExpressionTests
{
    private const string ElementType = "Autodesk.Revit.DB.Element";
    private const string WallType = "Autodesk.Revit.DB.Wall";

    private static readonly InspectedObject Wall = CreateObject("850211", WallType, "Autodesk.Revit.DB.HostObject", ElementType, "System.Object");

    [Test]
    [Arguments("Document", "doc")]
    [Arguments("Application", "app")]
    [Arguments("UIApplication", "uiapp")]
    [Arguments("PerformanceAdviser", "PerformanceAdviser.GetPerformanceAdviser()")]
    [Arguments("Commands[\"ArchitecturalWall\"]", "RevitCommandId.LookupPostableCommandId(PostableCommand.ArchitecturalWall)")]
    [Arguments("Schemas[\"3a5b2c1d-7e8f-4a6b-9c0d-1e2f3a4b5c6d\"]", "Autodesk.Revit.DB.ExtensibleStorage.Schema.Lookup(new System.Guid(\"3a5b2c1d-7e8f-4a6b-9c0d-1e2f3a4b5c6d\"))")]
    [Arguments("850211", "doc.GetElement(new ElementId(850211))")]
    [Arguments("850211.GetLinkDocument()", "((RevitLinkInstance)doc.GetElement(new ElementId(850211))).GetLinkDocument()")]
    [Arguments("850211.GetLinkDocument().198694", "((RevitLinkInstance)doc.GetElement(new ElementId(850211))).GetLinkDocument().GetElement(new ElementId(198694))")]
    [Arguments("850211.Location", null)]
    [Arguments("Commands[\"ArchitecturalWall\"].Name", null)]
    [Arguments("UnitTypeId.Millimeters", null)]
    [Arguments("", null)]
    public async Task CreateStart_Path_ReturnsExpressionOfIndependentObject(string path, string? expectedText)
    {
        // Act
        var expression = CodeExpression.CreateStart(CreateObject(path, "System.Object"), "2027");

        // Assert
        await Assert.That(expression?.Text).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments("2023", "doc.GetElement(new ElementId(850211))")]
    [Arguments("2024", "doc.GetElement(new ElementId(850211L))")]
    [Arguments("2025", "doc.GetElement(new ElementId(850211L))")]
    [Arguments("2026", "doc.GetElement(new ElementId(850211))")]
    public async Task CreateStart_Element_CallsConstructorOfRevitVersion(string revitVersion, string expectedText)
    {
        // Act
        var expression = CodeExpression.CreateStart(Wall, revitVersion);

        // Assert
        await Assert.That(expression?.Text).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments(MemberKind.Property, "Name", ElementType, "doc.GetElement(new ElementId(850211)).Name")]
    [Arguments(MemberKind.Method, "GetTypeId", ElementType, "doc.GetElement(new ElementId(850211)).GetTypeId()")]
    [Arguments(MemberKind.Property, "Width", WallType, "((Wall)doc.GetElement(new ElementId(850211))).Width")]
    [Arguments(MemberKind.Field, "Width", WallType, "((Wall)doc.GetElement(new ElementId(850211))).Width")]
    [Arguments(MemberKind.Event, "Changed", ElementType, null)]
    [Arguments(MemberKind.Extension, "GetFaces", ElementType, null)]
    public async Task CreateMember_Member_CastsOnlyToUnknownType(MemberKind kind, string name, string declaringType, string? expectedText)
    {
        // Act
        var expression = CreateMember(CreateMember(name, "System.Object", declaringType) with { Kind = kind });

        // Assert
        await Assert.That(expression?.Text).IsEqualTo(expectedText);
    }

    [Test]
    public async Task CreateMember_HiddenMember_CastsToDeclaringType()
    {
        // Act
        var expression = CodeExpression.CreateMember(CodeExpression.CreateStart(Wall, "2027"), Wall, CreateMember("Name", "System.String", ElementType), isHidden: true);

        // Assert
        await Assert.That(expression?.Text).IsEqualTo("((Element)doc.GetElement(new ElementId(850211))).Name");
    }

    [Test]
    public async Task CreateMember_StaticMember_RequiresNoOwner()
    {
        // Arrange
        var member = CreateMember("Zero", "Autodesk.Revit.DB.XYZ", "Autodesk.Revit.DB.XYZ");

        // Act
        var expression = CodeExpression.CreateMember(owner: null, Wall, member with { Modifiers = [MemberModifier.Static] }, isHidden: false);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(expression?.Text).IsEqualTo("XYZ.Zero");
            await Assert.That(CodeExpression.CreateMember(owner: null, Wall, member, isHidden: false)).IsNull();
        }
    }

    [Test]
    public async Task CreateMember_UnavailableMember_ReturnsNull()
    {
        // Arrange
        var member = CreateMember("Value", "System.Object", ElementType);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(CreateMember(member with { Modifiers = [MemberModifier.Private] })).IsNull();
            await Assert.That(CreateMember(member with { TypeParameters = ["T"] })).IsNull();
            await Assert.That(CreateMember(member with { ReturnType = "System.Void*" })).IsNull();
            await Assert.That(CreateMember(member with { Parameters = [new MemberParameter { Kind = ArgumentKind.Unsupported, Name = "view", Type = "Autodesk.Revit.DB.View" }] })).IsNull();
        }
    }

    [Test]
    [Arguments("CURVE_ELEM_LENGTH", null, "get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH)")]
    [Arguments(null, "3a5b2c1d-7e8f-4a6b-9c0d-1e2f3a4b5c6d", "get_Parameter(new System.Guid(\"3a5b2c1d-7e8f-4a6b-9c0d-1e2f3a4b5c6d\"))")]
    [Arguments(null, null, "LookupParameter(\"Size \\\"A\\\\B\\\"\\u000A\")")]
    public async Task CreateMember_Parameter_FindsItByMostStableKey(string? builtInParameter, string? guid, string expectedCall)
    {
        // Arrange
        var parameter = CreateMember("Size \"A\\B\"\n", "System.Double", ElementType) with
        {
            Kind = MemberKind.Parameter,
            BuiltInParameter = builtInParameter,
            Guid = guid is null ? null : Guid.Parse(guid)
        };

        // Act
        var expression = CreateMember(parameter);

        // Assert
        await Assert.That(expression?.Text).IsEqualTo($"doc.GetElement(new ElementId(850211)).{expectedCall}");
    }

    [Test]
    [Arguments("Autodesk.Revit.DB.XYZ[]", "doc.GetElement(new ElementId(850211)).Items[2]")]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.Face]", "doc.GetElement(new ElementId(850211)).Items[2]")]
    [Arguments("System.Collections.Generic.ISet`1[Autodesk.Revit.DB.ElementId]", "doc.GetElement(new ElementId(850211)).Items.ElementAt(2)")]
    [Arguments("System.Collections.Generic.IDictionary`2[System.String,System.Int32]", null)]
    [Arguments("Autodesk.Revit.DB.ParameterSet", "doc.GetElement(new ElementId(850211)).Items.Cast<object>().ElementAt(2)")]
    [Arguments("System.Object", null)]
    public async Task CreateItem_DeclaredCollection_ReturnsItemAtIndex(string collectionType, string? expectedText)
    {
        // Arrange
        var collection = CreateMember(CreateMember("Items", collectionType, ElementType))!;

        // Act
        var item = collection.CreateItem(2, collection: null);

        // Assert
        await Assert.That(item?.Text).IsEqualTo(expectedText);
    }

    [Test]
    public async Task CreateItem_CollectionOfUnknownType_CastsToItsType()
    {
        // Arrange
        var collection = CreateMember(CreateMember("Items", "System.Object", ElementType))!;

        // Act
        var item = collection.CreateItem(2, CreateObject("850211.Items", "Autodesk.Revit.DB.ParameterSet"));

        // Assert
        await Assert.That(item?.Text).IsEqualTo("((ParameterSet)doc.GetElement(new ElementId(850211)).Items).Cast<object>().ElementAt(2)");
    }

    [Test]
    public async Task CreateItem_Enumerator_ReturnsItemOfItsCollection()
    {
        // Arrange
        var enumerator = CreateMember(CreateMember("GetEnumerator", "System.Collections.IEnumerator", ElementType) with { Kind = MemberKind.Method })!;

        // Act
        var item = enumerator.CreateItem(2, collection: null);

        // Assert
        await Assert.That(item?.Text).IsEqualTo("doc.GetElement(new ElementId(850211)).Cast<object>().ElementAt(2)");
    }

    [Test]
    [Arguments(WallType, WallType, "{0}")]
    [Arguments(ElementType, WallType, "((Wall){0})")]
    [Arguments("System.Object", WallType, "((Wall){0})")]
    [Arguments("Autodesk.Revit.DB.IExternalServer", WallType, "((Wall){0})")]
    [Arguments("System.Nullable`1[System.Double]", "System.Double", "((double){0})")]
    [Arguments("System.Type", "System.RuntimeType", "{0}")]
    [Arguments("Autodesk.Revit.DB.ElementId", "Autodesk.Revit.DB.Category", "Category.GetCategory(doc, {0})")]
    [Arguments("Autodesk.Revit.DB.ElementId", WallType, null)]
    [Arguments("Autodesk.Revit.DB.Face", WallType, null)]
    public async Task CreateObject_DeclaredType_CastsOnlyToCompatibleType(string declaredType, string objectType, string? expectedFormat)
    {
        // Arrange
        var expression = CreateMember(CreateMember("Value", declaredType, ElementType))!;
        IReadOnlyList<string> baseTypes = objectType is WallType ? Wall.BaseTypes : ["System.Object"];

        // Act
        var result = expression.CreateObject(CreateObject("850211.Value", objectType, [..baseTypes]));

        // Assert
        await Assert.That(result?.Text).IsEqualTo(expectedFormat?.Replace("{0}", "doc.GetElement(new ElementId(850211)).Value"));
    }

    private static CodeExpression? CreateMember(InspectedMember member)
    {
        return CodeExpression.CreateMember(CodeExpression.CreateStart(Wall, "2027"), Wall, member, isHidden: false);
    }

    private static InspectedMember CreateMember(string name, string returnType, string declaringType)
    {
        return new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = name,
            DeclaringType = declaringType,
            ReturnType = returnType,
            CanWrite = false,
            State = MemberState.Evaluated
        };
    }

    private static InspectedObject CreateObject(string path, string type, params IReadOnlyList<string> baseTypes)
    {
        return new InspectedObject
        {
            ObjectId = "o:1",
            Path = path,
            Name = path,
            Type = type,
            BaseTypes = baseTypes,
            Actions = []
        };
    }
}
