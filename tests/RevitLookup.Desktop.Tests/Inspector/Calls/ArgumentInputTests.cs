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
using RevitLookup.Desktop.Inspector.Calls;

namespace RevitLookup.Desktop.Tests.Inspector.Calls;

internal sealed class ArgumentInputTests
{
    [Test]
    [Arguments("System.String", null, true)]
    [Arguments("System.Int32", "1", true)]
    [Arguments("System.Int32", "1.5", false)]
    [Arguments("System.Int32", null, false)]
    [Arguments("System.Byte", "256", false)]
    [Arguments("System.Double", "3.28", true)]
    [Arguments("System.Double", "3,28", false)]
    [Arguments("System.Double", "10'", false)]
    [Arguments("System.Guid", "4f1b", false)]
    [Arguments("Autodesk.Revit.DB.Document", null, true)]
    [Arguments("Autodesk.Revit.DB.ElementId", "-1", true)]
    [Arguments("Autodesk.Revit.DB.ElementId", "Level 1", false)]
    [Arguments("Autodesk.Revit.DB.ElementId", "null", true)]
    [Arguments("Autodesk.Revit.DB.XYZ", "0, 0.5, 1", true)]
    [Arguments("Autodesk.Revit.DB.XYZ", "0, 1", false)]
    [Arguments("Autodesk.Revit.DB.UV", "0, 1", true)]
    [Arguments("Autodesk.Revit.DB.View", "311", true)]
    [Arguments("Autodesk.Revit.DB.View", "", false)]
    public async Task Validate_Text_RequiresNotationOfType(string type, string? text, bool expectedResult)
    {
        // Arrange
        var input = ArgumentInput.Create(new MemberParameter { Name = "value", Type = type });
        input.Text = text;

        // Act
        var isValid = input.Validate();

        // Assert
        await Assert.That(isValid).IsEqualTo(expectedResult);
        await Assert.That(input.HasErrors).IsEqualTo(!expectedResult);
    }

    [Test]
    public async Task ChangeText_WrongText_RemovesReason()
    {
        // Arrange
        var input = ArgumentInput.Create(new MemberParameter { Name = "index", Type = "System.Int32" });
        input.Text = "first";
        input.Validate();
        var error = input.Error;

        // Act
        input.Text = "1";

        // Assert
        await Assert.That(error).IsEqualTo("Enter a whole number from -2147483648 to 2147483647.");
        await Assert.That(input.HasErrors).IsFalse();
    }

    [Test]
    public async Task Create_Enumeration_RequiresOneOfNames()
    {
        // Arrange
        var input = ArgumentInput.Create(new MemberParameter { Name = "attachmentLocation", Type = "Autodesk.Revit.DB.AttachmentLocation", Options = ["Top", "Base"] });
        var isEmptyValid = input.Validate();

        // Act
        input.Text = "Base";
        var isNameValid = input.Validate();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(input.Options!).IsEquivalentTo(["Top", "Base"]);
            await Assert.That(isEmptyValid).IsFalse();
            await Assert.That(isNameValid).IsTrue();
        }
    }

    [Test]
    [Arguments("System.String", null, "null", new string[0])]
    [Arguments("System.Boolean", null, "false", new[] { "true", "false" })]
    [Arguments("Autodesk.Revit.DB.ViewDetailLevel", new[] { "Coarse", "Fine" }, "Fine", new[] { "Coarse", "Fine" })]
    [Arguments("Autodesk.Revit.DB.DocumentTypes", new[] { "Project", "Family" }, "Project, Family", new[] { "Project, Family", "Project", "Family" })]
    public async Task Create_OptionalParameter_ContainsDefaultValue(string type, string[]? options, string defaultValue, string[] expectedOptions)
    {
        // Act
        var input = ArgumentInput.Create(new MemberParameter { Name = "value", Type = type, Options = options, DefaultValue = defaultValue });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(input.Argument).IsEqualTo(defaultValue);
            await Assert.That(input.Options ?? []).IsEquivalentTo(expectedOptions);
            await Assert.That(input.Validate()).IsTrue();
        }
    }
}
