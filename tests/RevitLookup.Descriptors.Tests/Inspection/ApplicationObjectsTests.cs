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

using Nice3point.Revit.Extensions.UI;
using Nice3point.TUnit.Revit;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Inspection.EntryPoints;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class ApplicationObjectsTests : RevitApiUiTest
{
    [Test]
    public async Task Contains_ObjectsThatTheApiStartsFrom_IsTrue()
    {
        // Arrange
        var entryPoints = new RevitEntryPoints(new RunningRevit(UiApplication.AsControlledApplication()));

        // Act
        var otherTypes = GetEntryPoints(entryPoints.Root)
            .SelectMany(entryPoint => new[] { entryPoint.Value, entryPoints.Find(entryPoint.Path), entryPoint.ChildPath is { } childPath ? entryPoints.Find(childPath) : null })
            .OfType<object>()
            .Where(static value => !ApplicationObjects.Contains(value))
            .Select(static value => value.GetType())
            .Distinct();

        // Assert
        await Assert.That(otherTypes).IsEmpty();
        return;

        static IEnumerable<EntryPoint> GetEntryPoints(EntryPoint entryPoint)
        {
            return [entryPoint, ..(entryPoint.GetChildren?.Invoke() ?? []).SelectMany(GetEntryPoints)];
        }
    }

    [Test]
    public async Task Contains_ObjectsOfDocument_IsFalse()
    {
        // Arrange
        var document = UiApplication.Application.NewProjectDocument(UnitSystem.Metric);

        try
        {
            // Act
            var isApplicationObject = ApplicationObjects.Contains(document) || ApplicationObjects.Contains(document.ProjectInformation) || ApplicationObjects.Contains(document.Settings.Categories);

            // Assert
            await Assert.That(isApplicationObject).IsFalse();
        }
        finally
        {
            document.Close(saveModified: false);
        }
    }
}
