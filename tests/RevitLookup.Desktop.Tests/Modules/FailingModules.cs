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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Desktop.Tests;

/// <summary>
///     Represents the tools of an add-in that can't read anything until <see cref="IsFailing" /> changes.
/// </summary>
/// <param name="tools">The tools of the emulated add-in.</param>
internal sealed class FailingTools(ITools tools) : ITools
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
    public Task<GetModulesResult> GetModulesAsync(CancellationToken cancellationToken)
    {
        return SendAsync(() => tools.GetModulesAsync(cancellationToken));
    }

    /// <inheritdoc />
    public Task<GetIdentifiersResult> GetIdentifiersAsync(CancellationToken cancellationToken)
    {
        return SendAsync(() => tools.GetIdentifiersAsync(cancellationToken));
    }

    /// <inheritdoc />
    public Task<IdentifierClass> ReadIdentifiersAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken)
    {
        return SendAsync(() => tools.ReadIdentifiersAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return SendAsync(() => tools.GetConfigurationAsync(cancellationToken));
    }

    /// <inheritdoc />
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        return SendAsync(() => tools.RunActionAsync(request, cancellationToken));
    }

    private Task<TResult> SendAsync<TResult>(Func<Task<TResult>> send)
    {
        return IsFailing ? Task.FromException<TResult>(new InvalidOperationException(Message)) : send();
    }
}
