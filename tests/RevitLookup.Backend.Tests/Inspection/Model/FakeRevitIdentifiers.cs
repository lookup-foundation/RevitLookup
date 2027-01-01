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

using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Identifiers;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents a class of parameters and a class of units whose labels a test specifies.
/// </summary>
/// <param name="timeProvider">The clock that a read of a label advances.</param>
internal sealed class FakeRevitIdentifiers(FakeTimeProvider timeProvider) : IRevitIdentifiers<SampleDocument>
{
    /// <summary>
    ///     Gets or sets the time that Revit needs for one label.
    /// </summary>
    public TimeSpan ReadTime { get; set; }

    /// <summary>
    ///     Gets the labels by the names of the identifiers. Revit refuses the other labels.
    /// </summary>
    public Dictionary<string, string> Labels { get; } = [];

    /// <summary>
    ///     Gets the objects by the paths of the identifiers.
    /// </summary>
    public Dictionary<string, object> Objects { get; } = [];

    /// <inheritdoc />
    public IReadOnlyList<IdentifierClass> Classes { get; } =
    [
        new() { Name = "BuiltInParameter", Identifiers = [new ApiIdentifier { Name = "INVALID", Value = "-1" }, new ApiIdentifier { Name = "ALL_MODEL_MARK", Value = "-1001203" }, new ApiIdentifier { Name = "DOOR_NUMBER", Value = "-1001203" }] },
        new() { Name = "UnitTypeId", Identifiers = [new ApiIdentifier { Name = "Millimeters" }] }
    ];

    /// <inheritdoc />
    public ApiIdentifier Read(string className, ApiIdentifier identifier)
    {
        timeProvider.Advance(ReadTime);

        return identifier with
        {
            Value = className == "UnitTypeId" ? $"autodesk.unit.unit:{identifier.Name}" : identifier.Value,
            Label = Labels.GetValueOrDefault(identifier.Name)
        };
    }

    /// <inheritdoc />
    public object? FindObject(string path, SampleDocument? document)
    {
        return document is null && path.StartsWith("BuiltIn", StringComparison.Ordinal) ? throw new ContractException(new DocumentClosedError()) : Objects.GetValueOrDefault(path);
    }
}
