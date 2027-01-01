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

using Autodesk.Windows;
using Nice3point.TUnit.Revit;
using RevitLookup.Inspection.EntryPoints;

namespace RevitLookup.Descriptors.Tests.Inspection.EntryPoints;

internal sealed class RevitRegistriesTests : RevitApiUiTest
{
    private readonly RevitRegistries _registries = new(new RunningRevit(UiApplication.AsControlledApplication()));

    [Test]
    public async Task IsApplicationObject_RegisteredObjects_IsTrue()
    {
        // Arrange
        object[] objects =
        [
            _registries.Revit, _registries.Application, _registries.UIApplication, _registries.UIControlledApplication, _registries.Ribbon, _registries.PerformanceAdviser,
            _registries.Commands, _registries.Rules, _registries.Updaters, _registries.Schemas, _registries.ExternalServices
        ];

        object[] items =
        [
            .._registries.Commands.Cast<object>(), .._registries.Rules.Cast<object>(), .._registries.Updaters.Cast<object>(), .._registries.Schemas.Cast<object>(), .._registries.ExternalServices.Cast<object>(),
            ..ComponentManager.Ribbon.Tabs, ..ComponentManager.Ribbon.Tabs.SelectMany(static tab => tab.Panels), ..ComponentManager.Ribbon.Tabs.SelectMany(static tab => tab.Panels).SelectMany(RibbonContent.GetButtons)
        ];

        // Act
        var otherTypes = objects.Concat(items).Where(value => !_registries.IsApplicationObject(value)).Select(static value => value.GetType()).Distinct();

        // Assert
        await Assert.That(otherTypes).IsEmpty();
    }

    [Test]
    public async Task IsApplicationObject_ObjectsOfDocument_IsFalse()
    {
        // Arrange
        var document = UiApplication.Application.NewProjectDocument(UnitSystem.Metric);

        try
        {
            // Act
            var isApplicationObject = _registries.IsApplicationObject(document) || _registries.IsApplicationObject(document.ProjectInformation) || _registries.IsApplicationObject(document.Settings.Categories);

            // Assert
            await Assert.That(isApplicationObject).IsFalse();
        }
        finally
        {
            document.Close(saveModified: false);
        }
    }
}
