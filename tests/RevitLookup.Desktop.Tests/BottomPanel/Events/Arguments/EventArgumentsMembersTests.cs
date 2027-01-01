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
using RevitLookup.Desktop.BottomPanel.Events.Arguments;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.BottomPanel.Events.Arguments;

internal sealed class EventArgumentsMembersTests
{
    [Test]
    public async Task Create_BaseClassesFirst_ReturnsMembersOfOtherClasses()
    {
        // Arrange
        InspectedMember[] declarations =
        [
            CreateMember("System.EventArgs", "Empty"),
            CreateMember("Autodesk.Revit.DB.Events.RevitAPIEventArgs", "Cancellable"),
            CreateMember("Autodesk.Revit.DB.Events.RevitAPIPreEventArgs", "IsCancelled"),
            CreateMember("Autodesk.Revit.DB.Events.DocumentClosingEventArgs", "Document")
        ];

        // Act
        var members = EventArgumentsMembers.Create(declarations);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.ClassName).IsEqualTo("Autodesk.Revit.DB.Events.DocumentClosingEventArgs");
            await Assert.That(members.Members.Select(static member => member.Name)).IsEquivalentTo(["IsCancelled", "Document"], CollectionOrdering.Matching);
        }
    }

    private static InspectedMember CreateMember(string declaringType, string name)
    {
        return new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = name,
            DeclaringType = declaringType,
            ReturnType = "System.Object",
            CanWrite = false,
            State = MemberState.Pending
        };
    }
}
