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

using RevitLookup.Backend.Inspection.Actions;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents a Revit that runs its commands and checks its rules.
/// </summary>
internal sealed class FakeRevitActions : IRevitActions<SampleDocument>
{
    /// <summary>
    ///     Gets the objects whose commands ran, with their documents.
    /// </summary>
    public List<(object Value, SampleDocument? Document)> Runs { get; } = [];

    /// <summary>
    ///     Gets or sets the objects that each command returns.
    /// </summary>
    public IReadOnlyList<object> Results { get; set; } = [];

    /// <inheritdoc />
    public RevitActionKind? GetKind(object value)
    {
        return value switch
        {
            SampleCommand => RevitActionKind.RunInRevit,
            SampleRule => RevitActionKind.CheckModel,
            _ => null
        };
    }

    /// <inheritdoc />
    public bool CanRun(object value, SampleDocument? document)
    {
        return value is not SampleRule { IsEnabled: false };
    }

    /// <inheritdoc />
    public IReadOnlyList<object> Run(object value, SampleDocument? document)
    {
        Runs.Add((value, document));

        return Results;
    }
}
