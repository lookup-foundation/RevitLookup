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
using RevitLookup.Updates.Releases;

namespace RevitLookup.Playground.Emulators;

/// <summary>
///     Contains extension members to add the emulated GitHub and to connect a resource to it.
/// </summary>
internal static class GitHubEmulatorRegistration
{
    private const string ResourceName = "github";
    private const string EndpointName = "http";
    private const string HealthPath = "/health";

    /// <summary>
    ///     Defines extensions for <see cref="IDistributedApplicationBuilder" />.
    /// </summary>
    /// <param name="builder">The <see cref="IDistributedApplicationBuilder" /> to add the resource to.</param>
    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Adds the emulated GitHub to the specified <see cref="IDistributedApplicationBuilder" />.
        /// </summary>
        /// <returns>The <see cref="IResourceBuilder{T}" /> of the emulated GitHub.</returns>
        /// <remarks>The resource starts with the dashboard on a free port.</remarks>
        public IResourceBuilder<DotnetProjectResource> AddGitHubEmulator()
        {
            return builder.AddDotnetProject(ResourceName, Sourcy.DotNet.Projects.RevitLookup_Playground_GitHub.FullName)
                .WithHttpEndpoint(name: EndpointName)
                .WithHttpHealthCheck(HealthPath, endpointName: EndpointName)
                .WithOtlpExporter(OtlpProtocol.HttpProtobuf)
                .WithTags(ResourceTags.Emulators)
                .WithDisplayOrder(int.MaxValue);
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="IResourceBuilder{T}" />.
    /// </summary>
    /// <typeparam name="TResource">The type of the resource.</typeparam>
    /// <param name="builder">The <see cref="IResourceBuilder{T}" /> to connect.</param>
    extension<TResource>(IResourceBuilder<TResource> builder) where TResource : IResourceWithEnvironment, IResourceWithWaitSupport
    {
        /// <summary>
        ///     Replaces the address of GitHub for the resource with the one of the emulated GitHub.
        /// </summary>
        /// <param name="gitHub">The emulated GitHub.</param>
        /// <returns>The <see cref="IResourceBuilder{T}" /> for chaining.</returns>
        /// <remarks>The resource starts after the emulated GitHub answers its first request.</remarks>
        public IResourceBuilder<TResource> WithGitHubEmulator(IResourceBuilder<DotnetProjectResource> gitHub)
        {
            return builder
                .WithEnvironment(GitHubOptions.AddressVariable, gitHub.GetEndpoint(EndpointName))
                .WaitFor(gitHub);
        }
    }
}
