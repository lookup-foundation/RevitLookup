using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

namespace Build.Pipeline.Packaging.NuGet;

/// <summary>
///     Represents the content of a NuGet package with the library of the descriptors.
/// </summary>
internal sealed record DescriptorsPackage
{
    private const string PackageId = "RevitLookup.Descriptors";
    private const string RevitApiName = "RevitAPI";

    /// <summary>
    ///     The start of each source path in the symbols of a continuous integration build.
    /// </summary>
    /// <remarks>The compiler replaces the repository root with <c>/_/</c> and the root of the NuGet packages with <c>/_1/</c>.</remarks>
    private const string MappedPathPrefix = "/_";

    /// <summary>
    ///     Gets or initializes the identifier of the package.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     Gets or initializes the version of the package.
    /// </summary>
    public required string Version { get; init; }

    /// <summary>
    ///     Gets or initializes the paths of the files in the package.
    /// </summary>
    /// <value>The paths without the files that describe the package format.</value>
    public required string[] Files { get; init; }

    /// <summary>
    ///     Gets or initializes the identifiers of the packages that NuGet installs with this package.
    /// </summary>
    public required string[] Dependencies { get; init; }

    /// <summary>
    ///     Gets or initializes the major version of the Revit API that the library uses.
    /// </summary>
    /// <value>The version, or <see langword="null" /> if the library doesn't use the Revit API.</value>
    /// <example><c>27</c>.</example>
    public required int? RevitApiVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the paths of the sources in the symbols of the library.
    /// </summary>
    /// <value>The paths, or an empty array if the library contains no symbols.</value>
    public required string[] SourcePaths { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the library has an Authenticode signature.
    /// </summary>
    public required bool IsSigned { get; init; }

    /// <summary>
    ///     Reads the content of a package.
    /// </summary>
    /// <param name="path">The path to the <c>.nupkg</c> file.</param>
    /// <returns>The content of the package.</returns>
    /// <exception cref="InvalidOperationException">The package doesn't contain exactly one library.</exception>
    public static DescriptorsPackage Read(string path)
    {
        using var archive = ZipFile.OpenRead(path);

        var libraries = archive.Entries.Where(entry => entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (libraries is not [var library])
        {
            throw new InvalidOperationException($"Cannot read the package '{path}'. The package contains {libraries.Length} libraries. Check the items of RevitLookup.Descriptors.csproj.");
        }

        using var libraryContent = new MemoryStream();
        using (var stream = library.Open())
        {
            stream.CopyTo(libraryContent);
        }

        libraryContent.Position = 0;
        using var assembly = new PEReader(libraryContent);

        using var manifestStream = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).Open();
        var metadata = XDocument.Load(manifestStream).Root!.Elements().Single(element => element.Name.LocalName == "metadata");

        return new DescriptorsPackage
        {
            Id = metadata.Elements().Single(element => element.Name.LocalName == "id").Value,
            Version = metadata.Elements().Single(element => element.Name.LocalName == "version").Value,
            Files = [.. archive.Entries.Select(entry => entry.FullName).Where(name => !IsFormatFile(name))],
            Dependencies = [.. metadata.Descendants().Where(element => element.Name.LocalName == "dependency").Select(element => element.Attribute("id")!.Value)],
            RevitApiVersion = ReadRevitApiVersion(assembly.GetMetadataReader()),
            SourcePaths = ReadSourcePaths(assembly),
            IsSigned = assembly.PEHeaders.PEHeader!.CertificateTableDirectory.Size > 0
        };
    }

    /// <summary>
    ///     Verifies that the package contains only the library for one version of Revit and its documents.
    /// </summary>
    /// <param name="version">The version of the package.</param>
    /// <param name="revitVersion">The version of Revit.</param>
    /// <param name="isSigned"><see langword="true" /> if the pipeline signs the library; otherwise, <see langword="false" />.</param>
    /// <exception cref="InvalidOperationException">The content differs from the expected content.</exception>
    public void Verify(string version, int revitVersion, bool isSigned)
    {
        var defects = FindDefects(version, revitVersion, isSigned).ToArray();
        if (defects.Length > 0)
        {
            throw new InvalidOperationException($"Cannot pack the descriptors for Revit {revitVersion}. {string.Join(' ', defects)} Check RevitLookup.Descriptors.csproj and the compiled library.");
        }
    }

    /// <summary>
    ///     Finds the differences between the package and its expected content.
    /// </summary>
    /// <returns>One sentence for each difference.</returns>
    private IEnumerable<string> FindDefects(string version, int revitVersion, bool isSigned)
    {
        if (Id != PackageId || Version != version)
        {
            yield return $"The package is '{Id} {Version}', and the expected package is '{PackageId} {version}'.";
        }

        var libraryFolder = Files.Single(file => file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).Replace($"/{PackageId}.dll", string.Empty);
        string[] expectedFiles = [$"{PackageId}.nuspec", "LICENSE.md", "README.md", "icon.png", $"{libraryFolder}/{PackageId}.dll", $"{libraryFolder}/{PackageId}.xml"];
        foreach (var file in expectedFiles.Except(Files))
        {
            yield return $"The file '{file}' is missing.";
        }

        foreach (var file in Files.Except(expectedFiles))
        {
            yield return $"The file '{file}' is unexpected.";
        }

        if (Dependencies is not ["LookupEngine"])
        {
            yield return $"The dependencies are '{string.Join(", ", Dependencies)}', and the expected dependency is 'LookupEngine'.";
        }

        if (RevitApiVersion != revitVersion % 100)
        {
            yield return $"The library uses the version '{RevitApiVersion}' of the Revit API.";
        }

        if (SourcePaths.Length == 0)
        {
            yield return "The library contains no symbols.";
        }

        if (SourcePaths.FirstOrDefault(path => !path.StartsWith(MappedPathPrefix, StringComparison.Ordinal)) is { } localPath)
        {
            yield return $"The symbols contain the local path '{localPath}'.";
        }

        if (IsSigned != isSigned)
        {
            yield return isSigned ? "The library has no signature." : "The library has an unexpected signature.";
        }
    }

    /// <summary>
    ///     Determines whether the file belongs to the format of the package.
    /// </summary>
    private static bool IsFormatFile(string name)
    {
        return name is "[Content_Types].xml" || name.StartsWith("_rels/", StringComparison.Ordinal) || name.StartsWith("package/", StringComparison.Ordinal);
    }

    private static int? ReadRevitApiVersion(MetadataReader metadata)
    {
        return metadata.AssemblyReferences
            .Select(metadata.GetAssemblyReference)
            .Where(reference => metadata.GetString(reference.Name) == RevitApiName)
            .Select(reference => (int?)reference.Version.Major)
            .SingleOrDefault();
    }

    private static string[] ReadSourcePaths(PEReader assembly)
    {
        var symbols = assembly.ReadDebugDirectory().Where(entry => entry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb).ToArray();
        if (symbols is not [var embeddedSymbols])
        {
            return [];
        }

        using var provider = assembly.ReadEmbeddedPortablePdbDebugDirectoryData(embeddedSymbols);
        var reader = provider.GetMetadataReader();

        return [.. reader.Documents.Select(handle => reader.GetString(reader.GetDocument(handle).Name))];
    }
}
