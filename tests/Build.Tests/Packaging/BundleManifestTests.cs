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

using System.Xml.Linq;
using Build.Pipeline.Packaging;
using Build.Pipeline.Versioning;

namespace Build.Tests.Packaging;

internal sealed class BundleManifestTests
{
    [Test]
    public async Task WriteManifest_AddinVersions_ReferencesAddinOfEachVersionOfRevit()
    {
        // Arrange
        var vendor = BuildSettings.Read<BundleOptions>(BundleOptions.ConfigurationSectionName);
        var directory = Directory.CreateTempSubdirectory("Build.Tests");
        var path = Path.Combine(directory.FullName, "PackageContents.xml");
        AddinVersion[] addins =
        [
            new() { Configuration = "Release.R26", RevitVersion = 2026, Version = "2026.1.4" },
            new() { Configuration = "Release.R27", RevitVersion = 2027, Version = "2027.0.4" }
        ];

        // Act
        XElement package;
        try
        {
            CreateBundleModule.WriteManifest(path, "2027.0.4", addins, vendor);
            package = XDocument.Load(path).Root!;
        }
        finally
        {
            directory.Delete(recursive: true);
        }

        // Assert
        var components = package.Elements("Components").Select(component => new
        {
            Revit = component.Element("RuntimeRequirements")!.Attribute("SeriesMin")!.Value,
            Module = component.Element("ComponentEntry")!.Attribute("ModuleName")!.Value
        });

        using (Assert.Multiple())
        {
            await Assert.That(package.Attribute("Name")!.Value).IsEqualTo("RevitLookup");
            await Assert.That(package.Attribute("AppVersion")!.Value).IsEqualTo("2027.0.4");
            await Assert.That(package.Element("CompanyDetails")!.Attribute("Url")!.Value).IsEqualTo("https://github.com/lookup-foundation/RevitLookup");
            await Assert.That(components).IsEquivalentTo(
            [
                new { Revit = "R2026", Module = "./Contents/2026/RevitLookup.addin" },
                new { Revit = "R2027", Module = "./Contents/2027/RevitLookup.addin" }
            ]);
        }
    }
}
