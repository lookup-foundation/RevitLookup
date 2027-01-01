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

using RevitLookup.Contracts.Modules;

namespace RevitLookup.Desktop.Tests.Sections.Modules;

/// <summary>
///     Represents an add-in that can't read its modules until <see cref="IsFailing" /> changes.
/// </summary>
/// <param name="modules">The modules of the emulated add-in.</param>
internal sealed class FailingModules(IModules modules) : IModules
{
    /// <summary>
    ///     The message of each failed request.
    /// </summary>
    public const string Message = "The add-in could not read the data";

    /// <summary>
    ///     Gets or sets a value indicating whether each request fails.
    /// </summary>
    public bool IsFailing { get; set; } = true;

    /// <inheritdoc />
    public Task<GetModulesResult> GetAsync(CancellationToken cancellationToken)
    {
        return IsFailing ? Task.FromException<GetModulesResult>(new InvalidOperationException(Message)) : modules.GetAsync(cancellationToken);
    }
}
