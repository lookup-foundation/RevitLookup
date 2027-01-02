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

using Aspire.Hosting.Dotnet;
using RevitLookup.Playground.Emulators;

namespace RevitLookup.Playground.Addins;

/// <summary>
///     Contains extension members for <see cref="IDistributedApplicationBuilder" /> to add the installed Revit with the add-in.
/// </summary>
internal static class RevitAddinRegistration
{
    private const string ResourceNamePrefix = "revit-addin-";
    private const string DotnetCommand = "dotnet";

    /// <summary>
    ///     Defines extensions for <see cref="IDistributedApplicationBuilder" />.
    /// </summary>
    /// <param name="builder">The <see cref="IDistributedApplicationBuilder" /> to add the resources to.</param>
    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Adds a resource for each installed version of Revit to the specified <see cref="IDistributedApplicationBuilder" />.
        /// </summary>
        /// <param name="installations">The installed versions of Revit.</param>
        /// <param name="gitHub">The emulated GitHub that receives the requests of the add-in.</param>
        /// <returns>The <see cref="IDistributedApplicationBuilder" /> for chaining.</returns>
        /// <remarks>
        ///     A resource starts only from the dashboard.
        ///     It builds the add-in for its version of Revit, copies the add-in to the add-ins of the user, and starts Revit.
        /// </remarks>
        public IDistributedApplicationBuilder AddRevitAddins(IEnumerable<RevitInstallation> installations, IResourceBuilder<DotnetProjectResource> gitHub)
        {
            var project = Sourcy.DotNet.Projects.RevitLookup;

            foreach (var installation in installations)
            {
                builder.AddExecutable($"{ResourceNamePrefix}{installation.Version}", DotnetCommand, project.DirectoryName!, "run", "--project", project.FullName, "--configuration", installation.Configuration)
                    .WithOtlpExporter(OtlpProtocol.HttpProtobuf)
                    .WithGitHubEmulator(gitHub)
                    .WithTags(ResourceTags.Revit)
                    .WithDisplayOrder(installation.Version)
                    .WithExplicitStart();
            }

            return builder;
        }
    }
}
