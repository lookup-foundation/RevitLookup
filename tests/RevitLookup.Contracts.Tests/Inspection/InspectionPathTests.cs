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

namespace RevitLookup.Contracts.Tests.Inspection;

internal sealed class InspectionPathTests
{
    [Test]
    [Arguments("850211.Parameters['Mark']", """850211.Parameters["Mark"]""")]
    [Arguments("""850211.Parameters["Mark"]""", """850211.Parameters["Mark"]""")]
    [Arguments("""850211.Parameters['Studs at 16"'].Definition""", """850211.Parameters["Studs at 16\""].Definition""")]
    [Arguments("""850211.Parameters['Owner\'s mark']""", """850211.Parameters["Owner's mark"]""")]
    [Arguments("""850211.Parameters['A\\B']""", """850211.Parameters["A\\B"]""")]
    [Arguments("850211.WallType", "850211.WallType")]
    public async Task Normalize_Path_HasDoubleQuotesAroundKeys(string path, string expectedPath)
    {
        await Assert.That(InspectionPath.Normalize(path)).IsEqualTo(expectedPath);
    }

    [Test]
    [Arguments("\"Room 001\"", "Room 001")]
    [Arguments(""" "Studs at 16\"" """, "Studs at 16\"")]
    [Arguments(""" "A\\B" """, @"A\B")]
    [Arguments(""" "A\\\"" """, "A\\\"")]
    [Arguments("\"\"", "")]
    public async Task ParseKey_KeyInQuotationMarks_ReturnsText(string key, string expectedText)
    {
        await Assert.That(InspectionPath.ParseKey(key.Trim())).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments(MemberKind.Parameter, "Length", "CURVE_ELEM_LENGTH", null, """Parameters["CURVE_ELEM_LENGTH"]""")]
    [Arguments(MemberKind.Parameter, "Fire Rating", null, null, """Parameters["Fire Rating"]""")]
    [Arguments(MemberKind.Parameter, "Fire Rating", null, "8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94", """Parameters["8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94"]""")]
    [Arguments(MemberKind.Parameter, "Studs at 16\"", null, null, """Parameters["Studs at 16\""]""")]
    [Arguments(MemberKind.Parameter, "A\\B", null, null, """Parameters["A\\B"]""")]
    [Arguments(MemberKind.Property, "Width", null, null, "Width")]
    public async Task CreateMemberPath_Member_ReturnsNameOrIdentifier(MemberKind kind, string name, string? builtInParameter, string? guid, string expectedPath)
    {
        // Arrange
        var member = new InspectedMember
        {
            Kind = kind,
            Name = name,
            BuiltInParameter = builtInParameter,
            Guid = guid is null ? null : Guid.Parse(guid),
            DeclaringType = "Autodesk.Revit.DB.Wall",
            ReturnType = "System.Double",
            CanWrite = false,
            State = MemberState.Pending
        };

        // Act
        var path = InspectionPath.CreateMemberPath(member);

        // Assert
        await Assert.That(path).IsEqualTo(expectedPath);
    }
}
