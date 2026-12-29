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

using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Build.Pipeline.Packaging.NuGet;
using Build.Pipeline.Versioning;
using ModularPipelines.FileSystem;

namespace Build.Tests.Packaging.NuGet;

internal sealed class DescriptorsPackageTests
{
    private static readonly DescriptorsPackage ValidPackage = new()
    {
        Id = "RevitLookup.Descriptors",
        Version = "2027.0.4",
        Files =
        [
            "RevitLookup.Descriptors.nuspec",
            "LICENSE.md",
            "README.md",
            "icon.png",
            "lib/net10.0-windows7.0/RevitLookup.Descriptors.dll",
            "lib/net10.0-windows7.0/RevitLookup.Descriptors.xml"
        ],
        Dependencies = ["LookupEngine"],
        RevitApiVersion = 27,
        SourcePaths = ["/_/source/RevitLookup.Descriptors/RevitDescriptors.cs", "/_1/polyfill/12.2.0/Polyfill.cs"],
        IsSigned = true
    };

    [Test]
    public async Task CreateOptions_CompiledLibrary_PacksWithoutCompilation()
    {
        // Arrange
        var addin = new AddinVersion { Configuration = "Release.R26", RevitVersion = 2026, Version = "2026.1.4" };

        // Act
        var options = PackNuGetPackageModule.CreateOptions(new FilePath("RevitLookup.Descriptors.csproj"), addin, "2026.1.4-preview.1", new FolderPath("packages"));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(options.Configuration).IsEqualTo("Release.R26");
            await Assert.That(options.Properties!).Contains(("NoBuild", "true"));
            await Assert.That(options.Properties!).Contains(("PackageVersion", "2026.1.4-preview.1"));
        }
    }

    [Test]
    public async Task Verify_ExpectedContent_Passes()
    {
        await Assert.That(() => ValidPackage.Verify("2027.0.4", revitVersion: 2027, isSigned: true)).ThrowsNothing();
    }

    [Test]
    [MethodDataSource(nameof(GetInvalidPackages))]
    public async Task Verify_UnexpectedContent_NamesDifference(DescriptorsPackage package, string expectedMessage)
    {
        await Assert.That(() => package.Verify("2027.0.4", revitVersion: 2027, isSigned: true)).Throws<InvalidOperationException>().WithMessageContaining(expectedMessage);
    }

    [Test]
    public async Task Read_CreatedPackage_ReturnsContent()
    {
        // Arrange
        var directory = Directory.CreateTempSubdirectory("Build.Tests");
        var path = Path.Combine(directory.FullName, "RevitLookup.Descriptors.2027.0.4.nupkg");

        // Act
        DescriptorsPackage package;
        try
        {
            WritePackage(path, CreateLibrary("/_/source/RevitDescriptors.cs"));
            package = DescriptorsPackage.Read(path);
        }
        finally
        {
            directory.Delete(recursive: true);
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(package.Id).IsEqualTo("RevitLookup.Descriptors");
            await Assert.That(package.Version).IsEqualTo("2027.0.4");
            await Assert.That(package.Files).IsEquivalentTo(["RevitLookup.Descriptors.nuspec", "lib/net48/RevitLookup.Descriptors.dll"]);
            await Assert.That(package.Dependencies).IsEquivalentTo(["LookupEngine"]);
            await Assert.That(package.RevitApiVersion).IsEqualTo(27);
            await Assert.That(package.SourcePaths).IsEquivalentTo(["/_/source/RevitDescriptors.cs"]);
            await Assert.That(package.IsSigned).IsFalse();
        }
    }

    public static IEnumerable<(DescriptorsPackage Package, string ExpectedMessage)> GetInvalidPackages()
    {
        yield return (ValidPackage with { Version = "2027.0.3" }, "'RevitLookup.Descriptors 2027.0.3'");
        yield return (ValidPackage with { Files = [.. ValidPackage.Files, "lib/net10.0-windows7.0/RevitAPI.xml"] }, "'lib/net10.0-windows7.0/RevitAPI.xml' is unexpected");
        yield return (ValidPackage with { Files = [.. ValidPackage.Files.Where(file => file != "README.md")] }, "'README.md' is missing");
        yield return (ValidPackage with { Dependencies = ["LookupEngine", "Nice3point.Revit.Api.RevitAPI"] }, "'LookupEngine, Nice3point.Revit.Api.RevitAPI'");
        yield return (ValidPackage with { RevitApiVersion = 26 }, "the version '26' of the Revit API");
        yield return (ValidPackage with { SourcePaths = [] }, "contains no symbols");
        yield return (ValidPackage with { SourcePaths = ["/_/source/A.cs", "D:\\a\\RevitLookup\\B.cs"] }, "the local path 'D:\\a\\RevitLookup\\B.cs'");
        yield return (ValidPackage with { IsSigned = false }, "has no signature");
    }

    private static void WritePackage(string path, byte[] library)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        WriteFile("[Content_Types].xml", []);
        WriteFile("lib/net48/RevitLookup.Descriptors.dll", library);
        WriteFile("RevitLookup.Descriptors.nuspec", """
                                                    <package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
                                                      <metadata>
                                                        <id>RevitLookup.Descriptors</id>
                                                        <version>2027.0.4</version>
                                                        <dependencies>
                                                          <group targetFramework=".NETFramework4.8">
                                                            <dependency id="LookupEngine" version="3.0.0" />
                                                          </group>
                                                        </dependencies>
                                                      </metadata>
                                                    </package>
                                                    """u8);

        void WriteFile(string name, ReadOnlySpan<byte> content)
        {
            using var stream = archive.CreateEntry(name).Open();
            stream.Write(content);
        }
    }

    /// <summary>
    ///     Creates a library that references the Revit API 2027 and contains the symbols of one source.
    /// </summary>
    private static byte[] CreateLibrary(string sourcePath)
    {
        var metadata = new MetadataBuilder();
        metadata.AddModule(generation: 0, metadata.GetOrAddString("RevitLookup.Descriptors.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), encId: default, encBaseId: default);
        metadata.AddAssembly(metadata.GetOrAddString("RevitLookup.Descriptors"), new Version(2027, 0, 4, 0), culture: default, publicKey: default, flags: default, AssemblyHashAlgorithm.None);
        metadata.AddAssemblyReference(metadata.GetOrAddString("RevitAPI"), new Version(27, 0, 0, 0), culture: default, publicKeyOrToken: default, flags: default, hashValue: default);

        var symbols = new MetadataBuilder();
        symbols.AddDocument(symbols.GetOrAddDocumentName(sourcePath), hashAlgorithm: default, hash: default, language: default);

        var symbolsContent = new BlobBuilder();
        var symbolsId = new PortablePdbBuilder(symbols, metadata.GetRowCounts(), entryPoint: default).Serialize(symbolsContent);
        var debugDirectory = new DebugDirectoryBuilder();
        debugDirectory.AddCodeViewEntry("RevitLookup.Descriptors.pdb", symbolsId, portablePdbVersion: 0x0100);
        debugDirectory.AddEmbeddedPortablePdbEntry(symbolsContent, portablePdbVersion: 0x0100);

        var library = new BlobBuilder();
        new ManagedPEBuilder(PEHeaderBuilder.CreateLibraryHeader(), new MetadataRootBuilder(metadata), ilStream: new BlobBuilder(), debugDirectoryBuilder: debugDirectory).Serialize(library);

        return library.ToArray();
    }
}
