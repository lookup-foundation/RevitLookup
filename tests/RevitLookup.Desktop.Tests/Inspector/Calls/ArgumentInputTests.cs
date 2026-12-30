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
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Inspector.Calls;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector.Calls;

internal sealed class ArgumentInputTests
{
    private const string DocumentType = "Autodesk.Revit.DB.Document";

    [Test]
    [Arguments("System.String", null, true)]
    [Arguments("System.Int32", "1", true)]
    [Arguments("System.Int32", "1.5", false)]
    [Arguments("System.Int32", null, false)]
    [Arguments("System.Byte", "256", false)]
    [Arguments("System.Double", "3.28", true)]
    [Arguments("System.Double", "3,28", false)]
    [Arguments("System.Double", "10'", false)]
    [Arguments("System.UInt32", "4294967295", true)]
    [Arguments("System.UInt32", "-1", false)]
    [Arguments("System.Int64", "9223372036854775808", false)]
    [Arguments("System.Char", "ab", false)]
    [Arguments("System.DateTime", "2027-01-31", true)]
    [Arguments("System.DateTime", "asd", false)]
    [Arguments("System.Nullable`1[System.Int32]", "null", true)]
    [Arguments("System.Nullable`1[System.Int32]", "asd", false)]
    [Arguments("System.Guid", "4f1b", false)]
    [Arguments("Autodesk.Revit.DB.ElementId", "-1", true)]
    [Arguments("Autodesk.Revit.DB.ElementId", "Level 1", false)]
    [Arguments("Autodesk.Revit.DB.ElementId", "null", true)]
    [Arguments("Autodesk.Revit.DB.XYZ", "0, 0.5, 1", true)]
    [Arguments("Autodesk.Revit.DB.XYZ", "0, 1", false)]
    [Arguments("Autodesk.Revit.DB.UV", "0, 1", true)]
    [Arguments("Autodesk.Revit.DB.View", "311", true)]
    [Arguments("Autodesk.Revit.DB.View", "", false)]
    [Arguments("Autodesk.Revit.DB.Category", "-2000011", true)]
    [Arguments("Autodesk.Revit.DB.Category", "Walls", false)]
    [Arguments("System.Collections.Generic.ISet`1[Autodesk.Revit.DB.ElementId]", "1001, 1002", true)]
    [Arguments("System.Collections.Generic.ISet`1[Autodesk.Revit.DB.ElementId]", "", true)]
    [Arguments("System.Collections.Generic.ISet`1[Autodesk.Revit.DB.ElementId]", "null", true)]
    [Arguments("System.Collections.Generic.ISet`1[Autodesk.Revit.DB.ElementId]", "1001, Level 1", false)]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.XYZ]", "(0, 0, 1), (1, 0, 0)", true)]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.XYZ]", "(0, 0, 1), (1, 0)", false)]
    [Arguments("System.Collections.Generic.IList`1[System.Boolean]", "true, no", false)]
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
    [Arguments("Autodesk.Revit.DB.ElementId", "Element ID")]
    [Arguments("Autodesk.Revit.DB.Category", "Category ID")]
    [Arguments("Autodesk.Revit.DB.XYZ", "0, 0, 1")]
    [Arguments("System.Collections.Generic.ISet`1[Autodesk.Revit.DB.ElementId]", "1001, 1002")]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.XYZ]", "(0, 0, 1), (1, 0, 0)")]
    [Arguments("System.Collections.Generic.IList`1[System.Double]", "double, double")]
    public async Task Create_Type_ShowsNotation(string type, string expectedPlaceholder)
    {
        // Act
        var input = ArgumentInput.Create(new MemberParameter { Name = "value", Type = type });

        // Assert
        await Assert.That(input.Placeholder).IsEqualTo(expectedPlaceholder);
        await Assert.That(input.IsSupported).IsTrue();
    }

    [Test]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.Curve]", "Only a C# script can pass an argument of the type IList<Curve>.")]
    [Arguments("Autodesk.Revit.DB.XYZ&", "Only a C# script can pass an argument by reference.")]
    public async Task Create_TypeWithoutNotation_StatesReason(string type, string expectedLimitation)
    {
        // Act
        var input = ArgumentInput.Create(new MemberParameter { Name = "value", Type = type, Options = [] });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(input.IsSupported).IsFalse();
            await Assert.That(input.Limitation).IsEqualTo(expectedLimitation);
            await Assert.That(input.Placeholder).IsEqualTo("Not supported");
            await Assert.That(input.Options).IsNull();
        }
    }

    [Test]
    [Arguments("Top, Base", null)]
    [Arguments("Top, Middle", "Enter the names of the values of AttachmentLocation with commas between them.")]
    public async Task Validate_CollectionOfEnumeration_RequiresNames(string text, string? expectedError)
    {
        // Arrange
        var input = ArgumentInput.Create(new MemberParameter { Name = "locations", Type = "Autodesk.Revit.DB.AttachmentLocation[]", Options = ["Top", "Base"] });
        input.Text = text;

        // Act
        input.Validate();

        // Assert
        await Assert.That(input.Error).IsEqualTo(expectedError);
    }

    [Test]
    public async Task Create_ParameterOfGenericMethod_StatesReasonOfMethod()
    {
        // Act
        var input = ArgumentInput.Create(new MemberParameter { Name = "value", Type = "System.String", Options = [] }, "Only a C# script can call a generic method.");

        // Assert
        await Assert.That((input.IsSupported, input.Limitation)).IsEqualTo((false, "Only a C# script can call a generic method."));
    }

    [Test]
    [Arguments("d:2", null, new[] { "Tower.rvt", "House.rvt", "Tower.rvt (2)" }, "d:2")]
    [Arguments("d:3", null, new[] { "Tower.rvt (2)", "House.rvt", "Tower.rvt" }, "d:3")]
    [Arguments("d:1/42", null, new[] { "Document of the object", "House.rvt", "Tower.rvt", "Tower.rvt (2)" }, "")]
    [Arguments(null, null, new[] { "Document of the object", "House.rvt", "Tower.rvt", "Tower.rvt (2)" }, "")]
    [Arguments("d:1", "null", new[] { "null", "House.rvt", "Tower.rvt", "Tower.rvt (2)" }, "null")]
    public async Task ShowDocuments_SameNames_SelectsFirstOption(string? documentId, string? defaultValue, string[] expectedOptions, string expectedArgument)
    {
        // Arrange
        var input = ArgumentInput.Create(new MemberParameter { Name = "document", Type = DocumentType, DefaultValue = defaultValue });

        // Act
        input.ShowDocuments([CreateDocument("d:1", "House.rvt"), CreateDocument("d:2", "Tower.rvt"), CreateDocument("d:3", "Tower.rvt")], documentId);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(input.Options!).IsEquivalentTo(expectedOptions, CollectionOrdering.Matching);
            await Assert.That(input.Text).IsEqualTo(expectedOptions[0]);
            await Assert.That(input.Argument).IsEqualTo(expectedArgument);
            await Assert.That(input.Validate()).IsTrue();
        }
    }

    [Test]
    [Arguments(new[] { "Tower.rvt", "Tower.rvt", "Tower.rvt (2)" }, new[] { "Tower.rvt", "Tower.rvt (3)", "Tower.rvt (2)" })]
    [Arguments(new[] { "Tower.rvt (2)", "Tower.rvt", "Tower.rvt" }, new[] { "Tower.rvt (2)", "Tower.rvt", "Tower.rvt (3)" })]
    [Arguments(new[] { "Tower.rvt", "Tower.rvt", "Tower.rvt" }, new[] { "Tower.rvt", "Tower.rvt (2)", "Tower.rvt (3)" })]
    public async Task ShowDocuments_NameWithNumber_SendsSelectedDocument(string[] names, string[] expectedOptions)
    {
        // Arrange
        var input = ArgumentInput.Create(new MemberParameter { Name = "document", Type = DocumentType });

        // Act
        input.ShowDocuments([..names.Select(static (name, index) => CreateDocument($"d:{index}", name))], "d:0");
        var selectedIds = expectedOptions.Select(option =>
        {
            input.Text = option;

            return input.Argument;
        }).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(input.Options!).IsEquivalentTo(expectedOptions, CollectionOrdering.Matching);
            await Assert.That(selectedIds).IsEquivalentTo(["d:0", "d:1", "d:2"], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("d:3", "Tower.rvt (2)", null)]
    [Arguments("d:2", null, "Revit closed the document. Select another one.")]
    public async Task ShowDocuments_ClosedDocument_PreservesSelectionOfOpenDocument(string selectedId, string? expectedText, string? expectedError)
    {
        // Arrange
        OpenDocument[] documents = [CreateDocument("d:1", "Tower.rvt"), CreateDocument("d:2", "Tower.rvt"), CreateDocument("d:3", "Tower.rvt")];
        var input = ArgumentInput.Create(new MemberParameter { Name = "document", Type = DocumentType });
        input.ShowDocuments(documents, "d:1");
        input.Text = input.Options![Array.FindIndex(documents, document => document.Id == selectedId)];

        // Act
        input.ShowDocuments([documents[0], documents[2]], "d:1");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(input.Options).IsEquivalentTo(["Tower.rvt", "Tower.rvt (2)"], CollectionOrdering.Matching);
            await Assert.That(input.Text).IsEqualTo(expectedText);
            await Assert.That(input.Error).IsEqualTo(expectedError);
            await Assert.That(input.Validate()).IsEqualTo(expectedText is not null);
        }
    }

    [Test]
    [Arguments("Autodesk.Revit.DB.View", "311", "The document doesn't contain an object of the class View with the ID 311.")]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.View]", "311", "The document doesn't contain an object of the class View with the ID 311.")]
    [Arguments("Autodesk.Revit.DB.View", "312", null)]
    [Arguments("System.String", "311", null)]
    public async Task TryReject_MissingObject_StatesReason(string type, string text, string? expectedError)
    {
        // Arrange
        var input = ArgumentInput.Create(new MemberParameter { Name = "value", Type = type });
        input.Text = text;

        // Act
        var isRejected = input.TryReject("311");

        // Assert
        await Assert.That(isRejected).IsEqualTo(expectedError is not null);
        await Assert.That(input.Error).IsEqualTo(expectedError);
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

    private static OpenDocument CreateDocument(string id, string name)
    {
        return new OpenDocument { Id = id, Name = name };
    }
}
