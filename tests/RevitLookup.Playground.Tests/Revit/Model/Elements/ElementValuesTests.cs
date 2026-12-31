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
using System.Reflection;
using Autodesk.Revit.DB;
using Nice3point.Revit.Toolkit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;

namespace RevitLookup.Playground.Tests.Revit.Model.Elements;

internal sealed class ElementValuesTests
{
    [Test]
    public async Task Read_AnotherOrder_ReturnsSameValues()
    {
        // Arrange
        const int elementsInCategory = 3;

        // Act
        var values = CreateReaders().ToDictionary(static reader => reader.Path, static reader => reader.ReadValue());
        var valuesOfOtherSession = CreateReaders().Reverse().ToDictionary(static reader => reader.Path, static reader => reader.ReadValue());

        // Assert
        await Assert.That(values).IsNotEmpty();
        await Assert.That(values.Where(value => valuesOfOtherSession[value.Key] != value.Value)).IsEmpty();

        static IEnumerable<(string Path, Func<string> ReadValue)> CreateReaders()
        {
            var session = new SampleSession(2027);
            var document = session.OpenDocument(ModelSize.Medium);

            return SampleCategory.All
                .SelectMany(category => document.GetElements(category.Name).Take(elementsInCategory).Concat(document.GetElementTypes(category.Name).Take(elementsInCategory)))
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
