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
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents the commands of the objects.
/// </summary>
/// <remarks>Each element has one command. A test defines the results of the commands for every object.</remarks>
internal sealed class FakeRevitActions : IRevitActions<SampleDocument>
{
    /// <summary>
    ///     Gets the commands by their identifiers.
    /// </summary>
    public Dictionary<string, Func<object, SampleDocument?, IReadOnlyList<object>>> Commands { get; } = [];

    /// <summary>
    ///     Gets the elements whose commands were checked.
    /// </summary>
    public List<SampleElement> CheckedElements { get; } = [];

    /// <inheritdoc />
    public IReadOnlyList<ObjectAction> GetActions(object value, SampleDocument? document)
    {
        if (value is not SampleElement element)
        {
            return [];
        }

        CheckedElements.Add(element);

        return [new ObjectAction { Id = "delete", Name = "Delete", CanExecute = document is { IsOpen: true }, ChangesModel = true }];
    }

    /// <inheritdoc />
    public IReadOnlyList<object>? RunAction(string actionId, object value, SampleDocument? document)
    {
        return Commands.GetValueOrDefault(actionId)?.Invoke(value, document);
    }
}
