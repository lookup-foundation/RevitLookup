using Build.Pipeline.Versioning;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Represents a created MSI package.
/// </summary>
/// <param name="Addin">The version of the add-in that the package installs.</param>
/// <param name="File">The file of the package.</param>
public sealed record InstallerPackage(AddinVersion Addin, FilePath File);
