using Build.Pipeline.Versioning;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Compilation.Revit;

/// <summary>
///     Represents the files that an installer copies to the add-ins folder of one version of Revit.
/// </summary>
/// <param name="Addin">The version of the add-in.</param>
/// <param name="Directory">The directory with <c>RevitLookup.addin</c> and the <c>RevitLookup</c> folder.</param>
public sealed record PublishedAddin(AddinVersion Addin, FolderPath Directory);
