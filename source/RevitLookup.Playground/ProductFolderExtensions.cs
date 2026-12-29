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

using RevitLookup.Contracts.Folders;

namespace RevitLookup.Playground;

/// <summary>
///     Contains extension members for <see cref="IResourceBuilder{T}" /> to select the folder of the settings and the logs.
/// </summary>
internal static class ProductFolderExtensions
{
    private const string ProductFolderName = "RevitLookup.Playground";

    /// <summary>
    ///     Defines extensions for <see cref="IResourceBuilder{T}" />.
    /// </summary>
    /// <typeparam name="TResource">The type of the resource.</typeparam>
    /// <param name="builder">The <see cref="IResourceBuilder{T}" /> to add the variable to.</param>
    extension<TResource>(IResourceBuilder<TResource> builder) where TResource : IResourceWithEnvironment
    {
        /// <summary>
        ///     Sets the folder of the playground for the settings and the logs of the resource.
        /// </summary>
        /// <returns>The <see cref="IResourceBuilder{T}" /> for chaining.</returns>
        /// <remarks>
        ///     The window and the background process of the resource inherit the variable.
        ///     The settings of an installed RevitLookup don't change.
        /// </remarks>
        public IResourceBuilder<TResource> WithPlaygroundFolder()
        {
            return builder.WithEnvironment(ProductFolderOptions.NameVariable, ProductFolderName);
        }
    }
}
