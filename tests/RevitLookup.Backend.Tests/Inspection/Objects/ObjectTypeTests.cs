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

using System.Runtime.CompilerServices;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tests.Inspection.Model;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Objects;

internal sealed class ObjectTypeTests
{
    [Test]
    [MethodDataSource(nameof(GetGeneratedObjects))]
    public async Task VisibleType_GeneratedType_ReturnsDeclaredTypeOrPublicInterface(object value, Type? declaredType, Type expectedType)
    {
        // Act
        var type = ObjectType.FromValue(value, declaredType);

        // Assert
        await Assert.That(type.VisibleType).IsEqualTo(expectedType);
    }

    [Test]
    public async Task VisibleType_OtherType_ReturnsRuntimeType()
    {
        // Arrange
        object[] values = [new List<int>(), new int[1], Enumerable.Range(0, 5).Select(static number => number + 1), new DesignerSettings()];

        // Act
        var types = values.Select(static value => ObjectType.FromValue(value, typeof(IEnumerable<int>)).VisibleType);

        // Assert
        await Assert.That(types).IsEquivalentTo(values.Select(static value => value.GetType()), CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetObjectName_GeneratedType_ReplacesOnlyNameOfType()
    {
        // Arrange
        var type = ObjectType.FromValue(EnumerateNumbers());

        // Act
        string[] names = [type.GetObjectName("<EnumerateNumbers>d__5", "<EnumerateNumbers>d__5"), type.GetObjectName("Numbers", "<EnumerateNumbers>d__5")];

        // Assert
        await Assert.That(names).IsEquivalentTo(["IEnumerable<Int32>", "Numbers"]);
    }

    public static IEnumerable<(object Value, Type? DeclaredType, Type ExpectedType)> GetGeneratedObjects()
    {
        IReadOnlyList<int> list = [1, 2];

        yield return (list, typeof(IReadOnlyList<int>), typeof(IReadOnlyList<int>));
        yield return (list, null, typeof(IList<int>));
        yield return (list, typeof(object), typeof(IList<int>));
        yield return (EnumerateNumbers(), null, typeof(IEnumerable<int>));
        yield return (new { Name = "Wall" }, typeof(ICloneable), typeof(ICloneable));
        yield return (Variants.Values<SampleLayer>(1), null, typeof(SampleLayer));
        yield return (Variants.Values<IList<int>>(1), typeof(object), typeof(IList<int>));
    }

    private static IEnumerable<int> EnumerateNumbers()
    {
        yield return 1;
    }

    /// <summary>
    ///     Represents a class that the designer of Visual Studio writes.
    /// </summary>
    [CompilerGenerated]
    private sealed class DesignerSettings;
}
