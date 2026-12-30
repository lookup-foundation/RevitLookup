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

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using RevitLookup.Playground.Gallery;

namespace RevitLookup.Playground.Tests.Gallery;

internal sealed class GalleryRegistrationTests
{
    [Test]
    public async Task AddGallery_Resource_WaitsForStartFromDashboard()
    {
        // Act
        await using var playground = new TestPlayground(static builder => builder.AddGallery());

        // Assert
        var gallery = playground.GetResources<DotnetProjectResource>().Single();

        using (Assert.Multiple())
        {
            await Assert.That(gallery.Name).IsEqualTo("gallery");
            await Assert.That(Path.GetFileName(gallery.Annotations.OfType<IProjectMetadata>().Single().ProjectPath)).IsEqualTo("RevitLookup.Playground.Gallery.csproj");
            await Assert.That(gallery.HasAnnotationOfType<ExplicitStartupAnnotation>()).IsTrue();
        }
    }
}
