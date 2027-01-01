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
using RevitLookup.Contracts.Identifiers;

namespace RevitLookup.Backend.Inspection.Identifiers;

/// <summary>
///     Represents the identifiers of the API of this Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="identifiers">The identifiers of the API.</param>
/// <remarks>The thread that receives a request reads the names of the identifiers. An open dialog of Revit delays only the labels.</remarks>
internal sealed class IdentifierService<TDocument>(OpenObjects<TDocument> objects, IRevitIdentifiers<TDocument> identifiers) : IIdentifiers where TDocument : class
{
    /// <inheritdoc />
    public Task<GetIdentifierClassesResult> GetClassesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetIdentifierClassesResult { Classes = identifiers.Classes });
    }

    /// <inheritdoc />
    /// <exception cref="ContractException">The API has no such class of identifiers.</exception>
    public Task<IdentifierClass> ReadAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken)
    {
        var identifierClass = identifiers.Classes.FirstOrDefault(identifierClass => identifierClass.Name == request.Class) ?? throw new ContractException(new NotFoundError { MissingPart = request.Class });

        return objects.RunAsync(_ => Read(identifierClass), cancellationToken);
    }

    private IEnumerable<IdentifierClass?> Read(IdentifierClass identifierClass)
    {
        var readIdentifiers = new List<ApiIdentifier>(identifierClass.Identifiers.Count);

        foreach (var identifier in identifierClass.Identifiers)
        {
            readIdentifiers.Add(identifiers.Read(identifierClass.Name, identifier));

            yield return null;
        }

        yield return identifierClass with { Identifiers = readIdentifiers };
    }
}
