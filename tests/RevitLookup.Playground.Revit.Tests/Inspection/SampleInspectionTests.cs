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
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Tests.Inspection;

internal sealed class SampleInspectionTests
{
    private static readonly string[] SessionPaths = ["Revit", "Application", "UIApplication", "UIControlledApplication", "Document", "Ribbon", "Ribbon[\"Architecture\"][\"Build\"][\"Wall\"]", "Commands[\"Undo\"]", "PerformanceAdviser", "Rules[\"Overlapping walls\"]", "Updaters[\"Door Mark Updater\"]", "Services[\"IFCExporterService\"]"];

    [Test]
    [MethodDataSource(nameof(RevitVersions))]
    public async Task Read_EachClassOfSample_HasNoUnexpectedState(int revitVersion, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion);
        var document = connection.Addin.Revit.Session.ActiveDocument!;
        var elementPaths = SampleCategory.All.SelectMany(category => document.GetElements(category.Name).Take(1).Concat(document.GetElementTypes(category.Name).Take(1))).Select(static element => $"{element.Id}");

        using (Assert.Multiple())
        {
            foreach (var path in SessionPaths.Concat(elementPaths))
            {
                // Act
                var openObject = await connection.OpenAsync(path, cancellationToken);
                var members = await connection.ReadAsync(openObject.ObjectId, cancellationToken);

                // Assert
                await Assert.That(members).IsNotEmpty().Because(path);
                await Assert.That(members.Where(static member => member.State is MemberState.Pending)).IsEmpty().Because(path);
                await Assert.That(members.Where(static member => member.State is MemberState.Evaluated && member.Value is null)).IsEmpty().Because(path);
                await Assert.That(members.Where(static member => member.State is MemberState.Failed && member.Exception is null)).IsEmpty().Because(path);
                await Assert.That(members.Where(static member => member is { Value: EnumValue { Text: var name }, Options: { } options } && !options.Contains(name)).Select(static member => $"{member.Name}: {member.Value!.Text}")).IsEmpty().Because(path);
            }
        }
    }

    public static IEnumerable<int> RevitVersions()
    {
        return Enumerable.Range(2021, 7);
    }
}
