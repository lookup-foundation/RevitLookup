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

using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;

namespace RevitLookup.Backend.Tests.Tools;

/// <summary>
///     Represents the commands that a test defines for every object.
/// </summary>
internal sealed class FakeRevitActions : IRevitActions<SampleDocument>
{
    /// <summary>
    ///     Gets the commands by their identifiers.
    /// </summary>
    public Dictionary<string, Func<object, SampleDocument?, IReadOnlyList<object>>> Commands { get; } = [];

    /// <inheritdoc />
    public IReadOnlyList<object>? RunAction(string actionId, object value, SampleDocument? document)
    {
        return Commands.GetValueOrDefault(actionId)?.Invoke(value, document);
    }
}
