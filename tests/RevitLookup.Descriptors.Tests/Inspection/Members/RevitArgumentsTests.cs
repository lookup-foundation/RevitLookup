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

using RevitLookup.Inspection.Members;

namespace RevitLookup.Descriptors.Tests.Inspection.Members;

internal sealed class RevitArgumentsTests : DocumentTest
{
    private readonly RevitArguments _arguments = new();

    [Test]
    public async Task ParseArgument_IdOfWall_ReturnsTheElementOfTheRequestedType()
    {
        // Arrange
        var wall = CreateWall();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_arguments.ParseArgument(wall.Id.ToString(), typeof(ElementId), Document)).IsEqualTo(wall.Id);
            await Assert.That(((Wall)_arguments.ParseArgument(wall.Id.ToString(), typeof(Wall), Document)!).Id).IsEqualTo(wall.Id);
            await Assert.That(((Element)_arguments.ParseArgument(wall.UniqueId, typeof(Element), Document)!).Id).IsEqualTo(wall.Id);
            await Assert.That(_arguments.ParseArgument(wall.Id.ToString(), typeof(Level), Document)).IsNull();
        }
    }

    [Test]
    public async Task ParseArgument_Coordinates_RequiresTheirNumber()
    {
        // Act
        var point = (XYZ)_arguments.ParseArgument("1, -2.5, 3", typeof(XYZ), Document)!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(point.IsAlmostEqualTo(new XYZ(1, -2.5, 3))).IsTrue();
            await Assert.That(_arguments.ParseArgument("1, 2", typeof(XYZ), Document)).IsNull();
            await Assert.That(_arguments.ParseArgument("1, 2", typeof(UV), Document)).IsTypeOf<UV>();
        }
    }
}
