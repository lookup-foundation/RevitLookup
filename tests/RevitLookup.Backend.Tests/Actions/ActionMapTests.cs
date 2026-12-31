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

using RevitLookup.Descriptors.Actions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Actions;

internal sealed class ActionMapTests
{
    [Test]
    public async Task GetActions_DerivedType_ReturnsActionsFromNearestType()
    {
        // Arrange
        var map = new ActionMapBuilder<Drawing>()
            .Add(new SampleAction<IColored>("paint"))
            .Add(new SampleAction<Shape>("move"))
            .Add(new SampleAction<Shape>("delete"))
            .Add(new SampleAction<Circle>("resize"))
            .Add(new SampleAction<Square>("rotate"))
            .Build();

        // Act
        var circleActions = map.GetActions(new Circle());
        var shapeActions = map.GetActions(new Shape());
        var textActions = map.GetActions("Text");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetIds(circleActions)).IsEquivalentTo(["resize", "move", "delete", "paint"], CollectionOrdering.Matching);
            await Assert.That(GetIds(shapeActions)).IsEquivalentTo(["move", "delete"], CollectionOrdering.Matching);
            await Assert.That(textActions).IsEmpty();
        }
    }

    [Test]
    public async Task GetActions_BaseTypeWithSameIdentifier_ReturnsActionOfNearestType()
    {
        // Arrange
        var circleAction = new SampleAction<Circle>("delete");
        var map = new ActionMapBuilder<Drawing>()
            .Add(new SampleAction<Shape>("delete"))
            .Add(circleAction)
            .Build();

        // Act
        var actions = map.GetActions(new Circle());

        // Assert
        await Assert.That(actions.Single()).IsSameReferenceAs(circleAction);
    }

    [Test]
    public async Task Combine_SetsWithOneType_ReturnsActionsInOrderOfSets()
    {
        // Arrange
        var windowActions = new ActionMapBuilder<Drawing>().Add(new SampleAction<Shape>("select")).Build();
        var libraryActions = new ActionMapBuilder<Drawing>().Add(new SampleAction<Shape>("delete")).Build();
        var customActions = new ActionMapBuilder<Drawing>().Add(new SampleAction<Circle>("resize")).Build();

        // Act
        var actions = ActionMap<Drawing>.Combine(windowActions, libraryActions, customActions).GetActions(new Circle());

        // Assert
        await Assert.That(GetIds(actions)).IsEquivalentTo(["resize", "select", "delete"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Combine_SameTypeAndIdentifier_ReplacesActionInItsPlace()
    {
        // Arrange
        var replacement = new SampleAction<Shape>("select");
        var map = new ActionMapBuilder<Drawing>().Add(new SampleAction<Shape>("select")).Add(new SampleAction<Shape>("delete")).Build();
        var customMap = new ActionMapBuilder<Drawing>().Add(replacement).Build();

        // Act
        var actions = ActionMap<Drawing>.Combine(map, customMap).GetActions(new Shape());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetIds(actions)).IsEquivalentTo(["select", "delete"], CollectionOrdering.Matching);
            await Assert.That(actions[0]).IsSameReferenceAs(replacement);
            await Assert.That(map.GetActions(new Shape())[0]).IsNotSameReferenceAs(replacement).Because("a set is immutable");
        }
    }

    [Test]
    public async Task Add_SameTypeAndIdentifier_ThrowsArgumentException()
    {
        // Arrange
        var builder = new ActionMapBuilder<Drawing>().Add(new SampleAction<Shape>("delete"));

        // Act & Assert
        await Assert.That(() => builder.Add(new SampleAction<Shape>("delete"))).Throws<ArgumentException>();
    }

    private static IEnumerable<string> GetIds(IEnumerable<DescriptorAction<Drawing>> actions)
    {
        return actions.Select(static action => action.Id);
    }

    private sealed class SampleAction<T>(string id) : DescriptorAction<T, Drawing> where T : notnull
    {
        public override string Id => id;

        public override string Name => id;

        protected override bool CanExecute(T value, Drawing? drawing)
        {
            return true;
        }

        protected override IReadOnlyList<object> Execute(T value, Drawing? drawing)
        {
            return [];
        }
    }

    private interface IColored;

    private sealed class Drawing;

    private class Shape;

    private sealed class Circle : Shape, IColored;

    private sealed class Square : Shape;
}
