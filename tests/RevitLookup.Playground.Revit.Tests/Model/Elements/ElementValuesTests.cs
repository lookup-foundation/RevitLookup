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

using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Autodesk.Revit.DB;
using Nice3point.Revit.Toolkit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.Tests.Model.Elements;

internal sealed class ElementValuesTests
{
    private readonly SampleDocument _document = new SampleSession(2027, ModelSize.Medium).Document!;

    [Test]
    public async Task Read_AnotherOrderOnSeveralThreads_ReturnsSameValues()
    {
        // Arrange
        const int elementsInCategory = 3;

        // Act
        var values = new ConcurrentDictionary<string, string>();
        foreach (var (path, readValue) in CreateReaders())
        {
            values[path] = readValue();
        }

        var valuesOfOtherSession = new ConcurrentDictionary<string, string>();
        Parallel.ForEach(CreateReaders().Reverse(), reader => valuesOfOtherSession[reader.Path] = reader.ReadValue());

        // Assert
        await Assert.That(values).IsNotEmpty();
        await Assert.That(values.Where(value => valuesOfOtherSession[value.Key] != value.Value)).IsEmpty();

        static IEnumerable<(string Path, Func<string> ReadValue)> CreateReaders()
        {
            var session = new SampleSession(2027, ModelSize.Medium) { HasSlowMembers = false };

            return SampleCategory.All
                .SelectMany(category => session.Document!.GetElements(category.Name).Take(elementsInCategory).Concat(session.Document.GetElementTypes(category.Name).Take(elementsInCategory)))
                .SelectMany(element => element.Object.GetType().GetProperties()
                    .Where(static property => property.GetIndexParameters().Length == 0)
                    .Select(property => ($"{element.Id}.{property.Name}", (Func<string>)(() => ReadText(session, element.Object, property)))));
        }

        static string ReadText(SampleSession session, Element element, PropertyInfo property)
        {
            RevitContext.Session = session;

            try
            {
                return Describe(property.GetValue(element));
            }
            catch (TargetInvocationException exception)
            {
                return exception.InnerException!.Message;
            }
            finally
            {
                RevitContext.Session = null;
            }
        }
    }

    [Test]
    [Arguments("Walls", "CurtainGrid")]
    [Arguments("Walls", "SketchId")]
    [Arguments("Walls", "DesignOption")]
    [Arguments("Walls", "DemolishedPhaseId")]
    [Arguments("Walls", "GetJoinedElements")]
    [Arguments("Walls", "GetEntitySchemaGuids")]
    [Arguments("Doors", "Room")]
    [Arguments("Doors", "FromRoom")]
    [Arguments("Furniture", "GroupId")]
    [Arguments("Furniture", "DesignOption")]
    [Arguments("Structural Framing", "AssemblyInstanceId")]
    [Arguments("Materials", "StructuralAssetId")]
    [Arguments("Views", "ViewTemplateId")]
    [Arguments("Sheets", "GetAllRevisionIds")]
    public async Task Read_OptionalMember_HasValueForSomeElements(string category, string memberName)
    {
        // Act
        var values = _document.GetElements(category).Select(element => ReadMember(element.Object, memberName)).ToArray();
        var emptyCount = values.Count(static value => value is null or ICollection { Count: 0 } || ElementId.InvalidElementId.Equals(value));

        // Assert
        await Assert.That(emptyCount).IsBetween(1, values.Length - 1);
    }

    [Test]
    [Arguments("Walls", BuiltInParameter.ALL_MODEL_MARK)]
    [Arguments("Walls", BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)]
    [Arguments("Furniture", BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)]
    public async Task Parameters_OptionalText_HasValueForSomeElements(string category, BuiltInParameter identifier)
    {
        // Act
        var texts = _document.GetElements(category).Select(element => element.Object.get_Parameter(identifier)!.AsString()).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts.Count(static text => text is null)).IsGreaterThan(texts.Length / 2);
            await Assert.That(texts.OfType<string>().Distinct().Count()).IsGreaterThan(5);
        }
    }

    [Test]
    public async Task Parameters_EachQuantity_HasDataTypeOfItsKind()
    {
        // Act
        var types = SampleCategory.All
            .SelectMany(category => _document.GetElements(category.Name).Concat(_document.GetElementTypes(category.Name)))
            .SelectMany(static element => element.Parameters)
            .Where(static parameter => parameter.Value is SampleQuantity)
            .Select(static parameter => (((SampleQuantity)parameter.Value!).Kind, DataType: parameter.Object.Definition.GetDataType()))
            .Distinct()
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(types.Select(static type => type.Kind)).IsEquivalentTo(Enum.GetValues<QuantityKind>());
            await Assert.That(types.Where(static type => type.DataType != ProjectUnits.GetSpec(type.Kind))).IsEmpty();
        }
    }

    [Test]
    public async Task Definition_EachParameterOfWall_HasIdentifierOfParameter()
    {
        // Act
        var parameters = _document.GetElements("Walls")[0].Object.GetOrderedParameters();

        // Assert
        await Assert.That(parameters.Select(static parameter => ((InternalDefinition)parameter.Definition).Id)).IsEquivalentTo(parameters.Select(static parameter => parameter.Id));
    }

    [Test]
    public async Task IsHidden_ElementWithoutGeometry_ReturnsFalse()
    {
        // Act
        var elements = _document.Elements.Concat(SampleCategory.All.SelectMany(category => _document.GetElementTypes(category.Name))).Select(static element => element.Object).ToArray();
        var hiddenElements = elements.Where(element => element.IsHidden(_document.Object.ActiveView)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(hiddenElements).IsNotEmpty();
            await Assert.That(hiddenElements.Where(element => !element.CanBeHidden(_document.Object.ActiveView))).IsEmpty();
            await Assert.That(elements.OfType<ElementType>().Where(element => element.CanBeHidden(_document.Object.ActiveView))).IsEmpty();
        }
    }

    [Test]
    public async Task DemolishedPhaseId_EachElement_FollowsCreatedPhase()
    {
        // Act
        var phases = _document.Elements
            .Where(static element => element.Category.HasLevel)
            .Select(element => (element.Title, Created: _document.FindElement(element.Object.CreatedPhaseId.Value), Demolished: _document.FindElement(element.Object.DemolishedPhaseId.Value)))
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(phases.Where(static phase => phase.Created is null)).IsEmpty();
            await Assert.That(phases.Where(static phase => phase.Demolished is not null && phase.Created!.Name != ProjectElement.PhaseNames[0])).IsEmpty();
        }
    }

    [Test]
    public async Task GetJoinedElements_EachWall_IsMutual()
    {
        // Act
        var pairs = GetPairs("Walls");
        var reversedPairs = GetPairs("Floors").Select(static pair => (pair.Other, pair.Element));

        // Assert
        await Assert.That(pairs).IsNotEmpty();
        await Assert.That(pairs.ToHashSet().SetEquals(reversedPairs)).IsTrue();

        (ElementId Element, ElementId Other)[] GetPairs(string category)
        {
            return [.. _document.GetElements(category).SelectMany(element => JoinGeometryUtils.GetJoinedElements(_document.Object, element.Object).Select(other => (element.Object.Id, other)))];
        }
    }

    [Test]
    public async Task GetAllPlacedViews_EachSheet_ContainsViewsOfNoOtherSheet()
    {
        // Act
        var viewsOfSheets = _document.GetElements("Sheets").Select(static sheet => ((ViewSheet)sheet.Object).GetAllPlacedViews()).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(viewsOfSheets.Where(static views => views.Count == 0)).IsEmpty();
            await Assert.That(viewsOfSheets.SelectMany(static views => views)).HasDistinctItems();
        }
    }

    private static object? ReadMember(Element element, string memberName)
    {
        return element.GetType().GetMember(memberName) switch
        {
            [PropertyInfo property] => property.GetValue(element),
            [MethodInfo method] => method.Invoke(element, parameters: null),
            _ => JoinGeometryUtils.GetJoinedElements(element.Document, element)
        };
    }

    private static string Describe(object? value)
    {
        return value switch
        {
            Element element => element.UniqueId,
            string text => text,
            IEnumerable items => string.Join(';', items.Cast<object?>().Take(3).Select(Describe)),
            _ => $"{value}"
        };
    }
}
