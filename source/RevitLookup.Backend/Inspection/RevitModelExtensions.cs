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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Inspection;

/// <summary>
///     Provides extension methods for <see cref="IRevitModel{TDocument}" />.
/// </summary>
internal static class RevitModelExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="IRevitModel{TDocument}" />.
    /// </summary>
    /// <typeparam name="TDocument">The type of a document.</typeparam>
    /// <param name="model">The model.</param>
    extension<TDocument>(IRevitModel<TDocument> model) where TDocument : class
    {
        /// <summary>
        ///     Checks that Revit contains the object of a request.
        /// </summary>
        /// <param name="source">The object.</param>
        /// <exception cref="ContractException">The document of the object is closed, or Revit deleted the object.</exception>
        /// <remarks>Between two portions, the person can delete the object and close its document.</remarks>
        public void EnsureExists(InspectedSource<TDocument> source)
        {
            if (source.Document is not null)
            {
                model.EnsureOpen(source.Document);
            }

            if (!model.IsValid(source.Value))
            {
                throw new ContractException(new ObjectDeletedError { ObjectIds = [] });
            }
        }

        /// <summary>
        ///     Checks that the document of a request is open.
        /// </summary>
        /// <param name="document">The document.</param>
        /// <exception cref="ContractException">The document is closed.</exception>
        /// <remarks>Between two portions, the person can close the document.</remarks>
        public void EnsureOpen(TDocument document)
        {
            if (!model.IsOpen(document))
            {
                throw new ContractException(new DocumentClosedError());
            }
        }

        /// <summary>
        ///     Checks before each step that the document of a request is open.
        /// </summary>
        /// <typeparam name="TStep">The type of the steps.</typeparam>
        /// <param name="document">The document.</param>
        /// <param name="steps">The steps that read the document.</param>
        /// <returns>The steps of the request.</returns>
        /// <exception cref="ContractException">The document is closed.</exception>
        public IEnumerable<TStep> WhileOpen<TStep>(TDocument document, IEnumerable<TStep> steps)
        {
            foreach (var step in steps)
            {
                yield return step;
                model.EnsureOpen(document);
            }
        }
    }
}
