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

using RevitLookup.Contracts.Identifiers;

namespace RevitLookup.Desktop.Tests.Sections.Reference.Identifiers;

/// <summary>
///     Represents an add-in that can't read the identifiers until <see cref="IsFailing" /> changes.
/// </summary>
/// <param name="identifiers">The identifiers of the emulated add-in.</param>
internal sealed class FailingIdentifiers(IIdentifiers identifiers) : IIdentifiers
{
    /// <summary>
    ///     The message of each failed request.
    /// </summary>
    public const string Message = "The add-in could not read the identifiers";

    /// <summary>
    ///     Gets or sets a value indicating whether each request fails.
    /// </summary>
    public bool IsFailing { get; set; } = true;

    /// <inheritdoc />
    public Task<GetIdentifierClassesResult> GetClassesAsync(CancellationToken cancellationToken)
    {
        return IsFailing ? Task.FromException<GetIdentifierClassesResult>(new InvalidOperationException(Message)) : identifiers.GetClassesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<IdentifierClass> ReadAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken)
    {
        return IsFailing ? Task.FromException<IdentifierClass>(new InvalidOperationException(Message)) : identifiers.ReadAsync(request, cancellationToken);
    }
}
