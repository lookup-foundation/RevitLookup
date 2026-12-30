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
    private static readonly MemberParameter DocumentParameter = new() { Kind = ArgumentKind.Document, Name = "document", Type = "Autodesk.Revit.DB.Document" };

    [Test]
    [Arguments(ArgumentKind.UnknownFutureValue, false, "System.TimeSpan", "TimeSpan")]
    [Arguments(ArgumentKind.Text, false, "System.String", "string")]
    [Arguments(ArgumentKind.Text, true, "System.Collections.Generic.IList`1[System.String]", "text, text")]
    [Arguments(ArgumentKind.Boolean, false, "System.Boolean", "bool")]
    [Arguments(ArgumentKind.Boolean, true, "System.Collections.Generic.IList`1[System.Boolean]", "true, false")]
    [Arguments(ArgumentKind.Number, false, "System.Double", "double")]
    [Arguments(ArgumentKind.Number, true, "System.Collections.Generic.IList`1[System.Double]", "1, 2")]
    [Arguments(ArgumentKind.Date, false, "System.DateTime", "DateTime")]
    [Arguments(ArgumentKind.Date, true, "System.Collections.Generic.IList`1[System.DateTime]", "2027-01-31, 2027-02-28")]
    [Arguments(ArgumentKind.Guid, false, "System.Guid", "Guid")]
    [Arguments(ArgumentKind.Guid, true, "System.Collections.Generic.IList`1[System.Guid]", "GUID, GUID")]
    [Arguments(ArgumentKind.Enum, false, "Autodesk.Revit.DB.AttachmentLocation", "AttachmentLocation")]
    [Arguments(ArgumentKind.Enum, true, "Autodesk.Revit.DB.AttachmentLocation[]", "Top, Base")]
    [Arguments(ArgumentKind.ElementId, false, "Autodesk.Revit.DB.ElementId", "Element ID")]
    [Arguments(ArgumentKind.ElementId, true, "System.Collections.Generic.ISet`1[Autodesk.Revit.DB.ElementId]", "1001, 1002")]
    [Arguments(ArgumentKind.CategoryId, false, "Autodesk.Revit.DB.Category", "Category ID")]
    [Arguments(ArgumentKind.CategoryId, true, "System.Collections.Generic.IList`1[Autodesk.Revit.DB.Category]", "-2000011, -2000014")]
    [Arguments(ArgumentKind.Document, false, "Autodesk.Revit.DB.Document", "Document")]
    [Arguments(ArgumentKind.ForgeTypeId, false, "Autodesk.Revit.DB.ForgeTypeId", "ForgeTypeId")]
    [Arguments(ArgumentKind.ForgeTypeId, true, "System.Collections.Generic.IList`1[Autodesk.Revit.DB.ForgeTypeId]", "ForgeTypeId, ForgeTypeId")]
    [Arguments(ArgumentKind.Vector, false, "Autodesk.Revit.DB.XYZ", "0, 0, 1")]
    [Arguments(ArgumentKind.Vector, true, "System.Collections.Generic.IList`1[Autodesk.Revit.DB.XYZ]", "(0, 0, 1), (1, 0, 0)")]
    [Arguments(ArgumentKind.Uv, false, "Autodesk.Revit.DB.UV", "0.5, 0.5")]
    [Arguments(ArgumentKind.Uv, true, "System.Collections.Generic.IList`1[Autodesk.Revit.DB.UV]", "(0, 0), (0.5, 0.5)")]
    public async Task Create_Kind_ShowsNotation(ArgumentKind kind, bool isCollection, string type, string expectedPlaceholder)
    {
        // Arrange
        string[]? options = kind switch
        {
            ArgumentKind.Boolean => ["true", "false"],
            ArgumentKind.Enum => ["Top", "Base"],
            _ => null
        };

        // Act
        var input = ArgumentInput.Create(new MemberParameter { Kind = kind, IsCollection = isCollection, Name = "value", Type = type, Options = options });

        // Assert
        await Assert.That(input.Placeholder).IsEqualTo(expectedPlaceholder);
        await Assert.That(input.IsSupported).IsTrue();
        await Assert.That(input.Options).IsEqualTo(isCollection ? null : options);
    }

    [Test]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.Curve]", "Only a C# script can pass an argument of the type IList<Curve>.")]
    [Arguments("Autodesk.Revit.DB.XYZ&", "Only a C# script can pass an argument by reference.")]
    public async Task Create_TypeWithoutNotation_StatesReason(string type, string expectedLimitation)
    {
        // Act
        var input = ArgumentInput.Create(new MemberParameter { Kind = ArgumentKind.Unsupported, Name = "value", Type = type });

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
    public async Task Create_ParameterOfGenericMethod_StatesReasonOfMethod()
    {
        // Act
        var input = ArgumentInput.Create(new MemberParameter { Kind = ArgumentKind.Unsupported, Name = "value", Type = "System.String" }, "Only a C# script can call a generic method.");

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
        var input = ArgumentInput.Create(DocumentParameter with { DefaultValue = defaultValue });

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
        var input = ArgumentInput.Create(DocumentParameter);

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
    public async Task ShowDocuments_OtherDocumentActive_PreservesOptions()
    {
        // Arrange
        OpenDocument[] documents = [CreateDocument("d:1", "Tower.rvt"), CreateDocument("d:2", "House.rvt")];
        var input = ArgumentInput.Create(DocumentParameter);
        input.ShowDocuments(documents, "d:1");
        var options = input.Options;

        // Act
        input.ShowDocuments([documents[0], documents[1] with { IsActive = true }], "d:1");

        // Assert
        await Assert.That(input.Options).IsSameReferenceAs(options);
    }

    [Test]
    [Arguments("d:3", "Tower.rvt (2)", null)]
    [Arguments("d:2", null, "Revit closed the document. Select another one.")]
    public async Task ShowDocuments_ClosedDocument_PreservesSelectionOfOpenDocument(string selectedId, string? expectedText, string? expectedError)
    {
        // Arrange
        OpenDocument[] documents = [CreateDocument("d:1", "Tower.rvt"), CreateDocument("d:2", "Tower.rvt"), CreateDocument("d:3", "Tower.rvt")];
        var input = ArgumentInput.Create(DocumentParameter);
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
    public async Task ChangeText_WrongText_RemovesReason()
    {
        // Arrange
        var input = ArgumentInput.Create(new MemberParameter { Kind = ArgumentKind.Number, Name = "index", Type = "System.Int32" });
        input.Text = "first";
        input.Reject("Enter a whole number from -2147483648 to 2147483647.");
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
        var input = ArgumentInput.Create(new MemberParameter { Kind = ArgumentKind.Enum, Name = "attachmentLocation", Type = "Autodesk.Revit.DB.AttachmentLocation", Options = ["Top", "Base"] });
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
    [Arguments(ArgumentKind.Text, "System.String", null, "null", new string[0])]
    [Arguments(ArgumentKind.Boolean, "System.Boolean", new[] { "true", "false" }, "false", new[] { "true", "false" })]
    [Arguments(ArgumentKind.Enum, "Autodesk.Revit.DB.ViewDetailLevel", new[] { "Coarse", "Fine" }, "Fine", new[] { "Coarse", "Fine" })]
    [Arguments(ArgumentKind.Enum, "Autodesk.Revit.DB.DocumentTypes", new[] { "Project", "Family" }, "Project, Family", new[] { "Project, Family", "Project", "Family" })]
    public async Task Create_OptionalParameter_ContainsDefaultValue(ArgumentKind kind, string type, string[]? options, string defaultValue, string[] expectedOptions)
    {
        // Act
        var input = ArgumentInput.Create(new MemberParameter { Kind = kind, Name = "value", Type = type, Options = options, DefaultValue = defaultValue });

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
        return new OpenDocument { Id = id, Name = name, IsActive = false };
    }
}
