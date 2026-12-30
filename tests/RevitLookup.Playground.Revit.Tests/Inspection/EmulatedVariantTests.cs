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

using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Inspection;

/// <summary>
///     Checks that the emulator names the variants as the add-in does in Revit.
/// </summary>
internal sealed class EmulatedVariantTests
{
    private const string Wall = "875211";
    private const string Room = "675211";

    [Test]
    [Arguments(Wall, "GetMaterialArea", new[] { "Gypsum Wall Board: 288.1069378354034", "Metal Stud Layer: 388.2828399156798" })]
    [Arguments(Wall, "Geometry", new[] { "Active view", "Active view, including non-visible objects", "Model, Undefined detail level", "Model, Coarse detail level", "Model, Medium detail level" })]
    [Arguments(Wall, "GetSideFaces", new[] { "Interior", "Exterior" })]
    [Arguments($"{Wall}.WallType.GetCompoundStructure()", "IsCoreLayer", new[] { "Layer 0: false", "Layer 1: true", "Layer 2: false" })]
    [Arguments($"{Wall}.Location.Curve", "GetEndParameter", new[] { "Start: 0", "End: 26.90288713910761" })]
    [Arguments(Room, "GetBoundarySegments", new[] { "Finish, store free boundary faces", "Center, store free boundary faces", "CoreBoundary, store free boundary faces", "CoreCenter, store free boundary faces", "Finish" })]
    [Arguments("Document.GetUnits()", "GetFormatOptions", new[] { "Length", "Area", "Volume", "Angle" })]
    public async Task Read_MemberWithVariants_NamesThemInWordsOfRevit(string path, string member, string[] expectedItems, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var items = await ReadItemsAsync(connection, path, member, cancellationToken);

        // Assert
        await Assert.That(items).IsEquivalentTo(expectedItems, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_CanBeVisibleInView_NamesVariantsByTitlesOfViews(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var visibility = await connection.OpenAsync($"{Wall}.LevelId.CanBeVisibleInView()[\"Floor Plan: Level 1\"]", cancellationToken);

        // Assert
        await Assert.That(visibility.Name).IsEqualTo("true");
    }

    private static async Task<IReadOnlyList<string>> ReadItemsAsync(EmulatedConnection connection, string path, string member, CancellationToken cancellationToken)
    {
        var target = await connection.OpenAsync(path, cancellationToken);
        var members = await connection.ReadAsync(target.ObjectId, cancellationToken, member);

        return ((CollectionValue)members[0].Value!).FirstItems;
    }
}
