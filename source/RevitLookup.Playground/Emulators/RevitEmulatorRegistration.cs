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

namespace RevitLookup.Playground.Emulators;

/// <summary>
///     Contains extension members for <see cref="IDistributedApplicationBuilder" /> to add the emulated Revit.
/// </summary>
internal static class RevitEmulatorRegistration
{
    private const string ResourceName = "revit";

    /// <summary>
    ///     Defines extensions for <see cref="IDistributedApplicationBuilder" />.
    /// </summary>
    /// <param name="builder">The <see cref="IDistributedApplicationBuilder" /> to add the resource to.</param>
    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Adds the emulated Revit to the specified <see cref="IDistributedApplicationBuilder" />.
        /// </summary>
        /// <returns>The <see cref="IResourceBuilder{T}" /> of the emulated Revit.</returns>
        /// <remarks>The resource starts with the dashboard.</remarks>
        public IResourceBuilder<DotnetProjectResource> AddRevitEmulator()
        {
            return builder.AddDotnetProject(ResourceName, Sourcy.DotNet.Projects.RevitLookup_Playground_Revit.FullName)
                .WithOtlpExporter(OtlpProtocol.HttpProtobuf)
                .WithTags(ResourceTags.Emulators)
                .WithDisplayOrder(int.MaxValue);
        }
    }
}
